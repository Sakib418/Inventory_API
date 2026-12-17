using InventoryAPI.Application.Interfaces;
using InventoryAPI.Infrastructure.Persistence;

namespace InventoryAPI.Infrastructure.Repositories
{
    public class StoredProcedureExecutor<T> : IStoredProcedureExecutor<T> where T : class
    {
        private readonly SqlHelper _sqlHelper;

        public StoredProcedureExecutor(SqlHelper sqlHelper)
        {
            _sqlHelper = sqlHelper;
        }

        public Task<List<T>> GetAllAsync(string spName, object? param = null)
            => _sqlHelper.ExecuteSpSelectAsync<T>(spName, param);

        public async Task<T?> GetByIdAsync(string spName, object? param = null)
        {
            var rows = await _sqlHelper.ExecuteSpSelectAsync<T>(spName, param);
            return rows.FirstOrDefault();
        }

        public Task<int> ExecuteScalarAsync(string spName, object? param = null)
            => _sqlHelper.ExecuteScalarAsync(spName, param);

        public Task ExecuteNonQueryAsync(string spName, object? param = null)
            => _sqlHelper.ExecuteNonQueryAsync(spName, param);
    }
}
