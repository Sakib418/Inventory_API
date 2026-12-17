using InventoryAPI.Application.Exceptions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Infrastructure.Persistence
{
    public class StoredProcParameter
    {
        public string Name { get; set; }
        public string TypeName { get; set; }
        public bool IsOutput { get; set; }
    }

    public static class StoredProcParameterCache
    {
        private class CachedProcParams
        {
            public DateTime ModifyDate { get; set; }
            public List<StoredProcParameter> Parameters { get; set; } = new();
        }

        private static readonly ConcurrentDictionary<string, CachedProcParams> _cache = new();

        /// <param name="transaction">The transaction pending on <paramref name="conn"/>, if any; SqlClient
        /// rejects commands on such a connection unless they carry it.</param>
        public static async Task<List<StoredProcParameter>> GetParametersAsync(DbConnection conn, string spName, DbTransaction? transaction = null)
        {
            var currentModifyDate = await GetStoredProcModifyDateAsync(conn, spName, transaction);

            if (_cache.TryGetValue(spName, out var cached))
            {
                if (cached.ModifyDate == currentModifyDate)
                    return cached.Parameters;
            }

            var paramList = new List<StoredProcParameter>();

            var sql = @"
            SELECT p.name, t.name AS TypeName, p.is_output
            FROM sys.parameters p
            JOIN sys.types t ON p.user_type_id = t.user_type_id
            WHERE p.object_id = OBJECT_ID(@procName)";

            await using var cmd = conn.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = sql;
            cmd.CommandType = CommandType.Text;

            var param = cmd.CreateParameter();
            param.ParameterName = "@procName";
            param.Value = spName;
            cmd.Parameters.Add(param);

            if (conn.State != ConnectionState.Open)
                await conn.OpenAsync();

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                paramList.Add(new StoredProcParameter
                {
                    Name = reader.GetString(0).TrimStart('@'),
                    TypeName = reader.GetString(1),
                    IsOutput = reader.GetBoolean(2)
                });
            }

            _cache[spName] = new CachedProcParams
            {
                ModifyDate = currentModifyDate,
                Parameters = paramList
            };

            return paramList;
        }

        private static async Task<DateTime> GetStoredProcModifyDateAsync(DbConnection conn, string spName, DbTransaction? transaction)
        {
            var sql = @"
            SELECT modify_date
            FROM sys.objects
            WHERE object_id = OBJECT_ID(@procName) AND type IN ('P', 'PC')";

            await using var cmd = conn.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = sql;
            cmd.CommandType = CommandType.Text;

            var param = cmd.CreateParameter();
            param.ParameterName = "@procName";
            param.Value = spName;
            cmd.Parameters.Add(param);

            if (conn.State != ConnectionState.Open)
                await conn.OpenAsync();

            var result = await cmd.ExecuteScalarAsync();
            return result != null && result != DBNull.Value
                ? (DateTime)result
                : DateTime.MinValue;
        }

        public static void InvalidateCache(string spName)
        {
            _cache.TryRemove(spName, out _);
        }
    }


    public class SqlHelper
    {
        private readonly InventoryDbContext _context;
        public SqlHelper(InventoryDbContext context)
        {
            _context = context;
        }
        public async Task<List<T>> ExecuteSpSelectAsync<T>(string spName, object parametersObj = null) where T : class
        {
            var sqlParams = BuildSqlParameters(parametersObj);
            var sql = BuildSqlCommand(spName, sqlParams);
            return await _context.Set<T>().FromSqlRaw(sql, sqlParams.ToArray()).ToListAsync();
        }

        /// <summary>
        /// Executes a stored procedure and returns its first result set as a list of
        /// column-name -> value dictionaries. Schema-agnostic: no entity type is required,
        /// which is what the free report export path needs to render arbitrary reports.
        /// Parameters are matched to the SP's declared parameters by name and converted to
        /// the SP's declared type; unknown keys are ignored and missing optional params keep
        /// their SQL defaults.
        /// </summary>
        public async Task<List<Dictionary<string, object?>>> ExecuteSpRowsAsync(
            string spName,
            IDictionary<string, string>? parameters = null)
        {
            var conn = _context.Database.GetDbConnection();
            await using var cmd = conn.CreateCommand();
            cmd.Transaction = CurrentTransaction();
            cmd.CommandText = spName;
            cmd.CommandType = CommandType.StoredProcedure;

            if (conn.State != ConnectionState.Open)
                await conn.OpenAsync();

            var allowedParams = await StoredProcParameterCache.GetParametersAsync(conn, spName, cmd.Transaction);

            foreach (var p in allowedParams)
            {
                if (p.IsOutput) continue;

                string? rawValue = null;
                if (parameters != null)
                {
                    var match = parameters.FirstOrDefault(kv =>
                        kv.Key.TrimStart('@').Equals(p.Name, StringComparison.OrdinalIgnoreCase));
                    rawValue = match.Key != null ? match.Value : null;
                }

                var sqlParam = new SqlParameter("@" + p.Name, ConvertParameterValue(p.TypeName, rawValue));
                cmd.Parameters.Add(sqlParam);
            }

            var rows = new List<Dictionary<string, object?>>();
            DbDataReader reader;
            try
            {
                reader = await cmd.ExecuteReaderAsync();
            }
            catch (SqlException ex) when (AsBusinessRule(ex) is { } rule)
            {
                throw rule;
            }
            await using var _ = reader;

            while (await reader.ReadAsync())
            {
                var row = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    var value = reader.IsDBNull(i) ? null : reader.GetValue(i);
                    row[reader.GetName(i)] = value;
                }
                rows.Add(row);
            }

            return rows;
        }

        private static object ConvertParameterValue(string sqlTypeName, string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return DBNull.Value;

            try
            {
                switch (sqlTypeName?.ToLowerInvariant())
                {
                    case "date":
                    case "datetime":
                    case "datetime2":
                    case "smalldatetime":
                        return DateTime.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
                    case "int":
                    case "smallint":
                    case "tinyint":
                        return int.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
                    case "bigint":
                        return long.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
                    case "decimal":
                    case "numeric":
                    case "money":
                    case "smallmoney":
                    case "float":
                    case "real":
                        return decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
                    case "bit":
                        return value is "1" or "true" or "True" || bool.TryParse(value, out var b) && b;
                    default:
                        return value;
                }
            }
            catch
            {
                // Fall back to the raw string and let SQL Server attempt the conversion.
                return value;
            }
        }

        public async Task<List<T>> ExecuteSpSelectAsyncADO<T>(string spName, object parametersObj = null) where T : class, new()
        {
            var conn = _context.Database.GetDbConnection();
            await using var cmd = conn.CreateCommand();
            cmd.Transaction = CurrentTransaction();
            cmd.CommandText = spName;
            cmd.CommandType = CommandType.StoredProcedure;

            if (conn.State != ConnectionState.Open)
                await conn.OpenAsync();

            foreach (var p in BuildSqlParameters(parametersObj))
                cmd.Parameters.Add(p);

            var result = new List<T>();
            await using var reader = await cmd.ExecuteReaderAsync();

            var props = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);

            while (await reader.ReadAsync())
            {
                var obj = new T();
                foreach (var prop in props)
                {
                    if (!reader.HasColumn(prop.Name) || reader[prop.Name] is DBNull) continue;
                    prop.SetValue(obj, reader[prop.Name]);
                }
                result.Add(obj);
            }

            return result;
        }

       


        public async Task<int> ExecuteScalarAsync(string spName, object parametersObj = null)
        {
            var conn = _context.Database.GetDbConnection();
            await using var cmd = conn.CreateCommand();
            cmd.Transaction = CurrentTransaction();
            cmd.CommandText = spName;
            cmd.CommandType = CommandType.StoredProcedure;

            if (conn.State != ConnectionState.Open)
                await conn.OpenAsync();

            //if (parametersObj != null)
            //{
            //    foreach (var p in BuildSqlParameters(parametersObj))
            //        cmd.Parameters.Add(p);
            //}

            //var outputParam = new SqlParameter("@Id", SqlDbType.Int)
            //{
            //    Direction = ParameterDirection.Output
            //};
            //cmd.Parameters.Add(outputParam);
            // Get allowed params from SQL
            var allowedParams = await StoredProcParameterCache.GetParametersAsync(conn, spName, cmd.Transaction);
            var props = parametersObj?.GetType().GetProperties() ?? Array.Empty<PropertyInfo>();

            foreach (var p in allowedParams)
            {
                // Only bind input params (ignore output ones)
                if (!p.IsOutput)
                {
                    var prop = props.FirstOrDefault(x =>
                        x.Name.Equals(p.Name, StringComparison.OrdinalIgnoreCase));

                    var sqlParam = new SqlParameter("@" + p.Name,
                        prop?.GetValue(parametersObj) ?? DBNull.Value);

                    cmd.Parameters.Add(sqlParam);
                }
            }

            // Add RETURN value param
            var returnParam = new SqlParameter("@ReturnVal", SqlDbType.Int)
            {
                Direction = ParameterDirection.ReturnValue
            };
            cmd.Parameters.Add(returnParam);

            try
            {
                await cmd.ExecuteNonQueryAsync();
            }
            catch (SqlException ex) when (AsBusinessRule(ex) is { } rule)
            {
                throw rule;
            }

            return (int)returnParam.Value;
        }

        public async Task ExecuteNonQueryAsync(string spName, object parametersObj = null)
        {
            try
            {
                var conn = _context.Database.GetDbConnection();
                await using var cmd = conn.CreateCommand();
                cmd.Transaction = CurrentTransaction();
                cmd.CommandText = spName;
                cmd.CommandType = CommandType.StoredProcedure;

                if (conn.State != ConnectionState.Open)
                    await conn.OpenAsync();

                var allowedParams = await StoredProcParameterCache.GetParametersAsync(conn, spName, cmd.Transaction);
                var props = parametersObj?.GetType().GetProperties() ?? Array.Empty<PropertyInfo>();

                foreach (var p in allowedParams)
                {
                    if (!p.IsOutput)
                    {
                        var prop = props.FirstOrDefault(x =>
                            x.Name.Equals(p.Name, StringComparison.OrdinalIgnoreCase));

                        var sqlParam = new SqlParameter("@" + p.Name,
                            prop?.GetValue(parametersObj) ?? DBNull.Value);

                        cmd.Parameters.Add(sqlParam);
                    }
                }

                await cmd.ExecuteNonQueryAsync();
            }
            catch (SqlException ex) when (AsBusinessRule(ex) is { } rule)
            {
                throw rule;
            }
            catch (Exception err)
            {
                // Consider logging instead of wrapping the exception
                throw new Exception("Error in ExecuteNonQueryAsync: " + err.Message, err);
            }
        }


        /// <summary>
        /// The EF transaction open on this context, if any. Raw ADO commands on a connection with
        /// a pending local transaction must carry it explicitly or SqlClient refuses to run them;
        /// setting it is also what lets a service post a header and its lines atomically.
        /// </summary>
        private DbTransaction? CurrentTransaction()
            => _context.Database.CurrentTransaction?.GetDbTransaction();

        /// <summary>
        /// Procedures signal business-rule violations with <c>THROW 50000+</c> (user-defined
        /// error numbers). Surface those as <see cref="BusinessRuleException"/> carrying that
        /// error's own message: when an inner procedure rolls back, SqlClient also appends a
        /// "transaction count mismatch" error to the combined <see cref="Exception.Message"/>.
        /// </summary>
        private static BusinessRuleException? AsBusinessRule(SqlException ex)
        {
            foreach (SqlError error in ex.Errors)
                if (error.Number >= 50000)
                    return new BusinessRuleException(error.Message, ex);
            return null;
        }

        private List<SqlParameter> BuildSqlParameters(object obj)
        {
            var parameters = new List<SqlParameter>();
            if (obj == null) return parameters;

            foreach (var prop in obj.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                var value = prop.GetValue(obj) ?? DBNull.Value;
                parameters.Add(new SqlParameter($"@{prop.Name}", value));
            }
            return parameters;
        }

        private string BuildSqlCommand(string spName, List<SqlParameter> parameters)
        {
            var paramNames = parameters.Select(p => p.ParameterName).ToArray();
            return $"EXEC {spName} {string.Join(", ", paramNames)}";
        }
    }


    public static class DataReaderExtensions
    {
        public static bool HasColumn(this DbDataReader reader, string columnName)
        {
            for (int i = 0; i < reader.FieldCount; i++)
            {
                if (reader.GetName(i).Equals(columnName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
    }
}
