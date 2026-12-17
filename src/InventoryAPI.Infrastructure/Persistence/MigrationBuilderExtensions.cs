using Microsoft.EntityFrameworkCore.Migrations;
using System.Reflection;
using System.Text;

namespace InventoryAPI.Infrastructure.Persistence
{
    /// <summary>
    /// Applies the stored procedures and functions kept under <c>Persistence/Sql</c> as embedded
    /// resources. See <c>Persistence/Sql/README.md</c> for the rules those files must follow.
    /// </summary>
    public static class MigrationBuilderExtensions
    {
        private const string FunctionsPrefix = "InventoryAPI.Infrastructure.Persistence.Sql.Functions.";
        private const string ProceduresPrefix = "InventoryAPI.Infrastructure.Persistence.Sql.Procedures.";
        private const string SeedPrefix = "InventoryAPI.Infrastructure.Persistence.Sql.Seed.";

        private static readonly Assembly Assembly = typeof(MigrationBuilderExtensions).Assembly;

        /// <summary>Runs a single embedded script, e.g. <c>SqlFromResource("sp_AddSales.sql")</c>.</summary>
        public static void SqlFromResource(this MigrationBuilder migrationBuilder, string fileName)
            => migrationBuilder.Sql(ReadResource(ResolveResourceName(fileName)));

        /// <summary>
        /// Runs every embedded function, then every embedded procedure. Functions go first
        /// because the posting procedures read <c>fn_GetBatchAvailability</c>; procedure-to-procedure
        /// references resolve lazily, so their order does not matter.
        /// </summary>
        public static void ApplyAllProgrammableObjects(this MigrationBuilder migrationBuilder)
        {
            foreach (var name in ResourceNames(FunctionsPrefix).Concat(ResourceNames(ProceduresPrefix)))
                migrationBuilder.Sql(ReadResource(name));
        }

        /// <summary>Drops every object this migration created.</summary>
        public static void DropAllProgrammableObjects(this MigrationBuilder migrationBuilder)
        {
            foreach (var name in ResourceNames(ProceduresPrefix))
                migrationBuilder.Sql($"DROP PROCEDURE IF EXISTS [dbo].[{ObjectName(name, ProceduresPrefix)}];");

            foreach (var name in ResourceNames(FunctionsPrefix))
                migrationBuilder.Sql($"DROP FUNCTION IF EXISTS [dbo].[{ObjectName(name, FunctionsPrefix)}];");
        }

        private static IEnumerable<string> ResourceNames(string prefix)
            => Assembly.GetManifestResourceNames()
                       .Where(n => n.StartsWith(prefix, StringComparison.Ordinal)
                                && n.EndsWith(".sql", StringComparison.OrdinalIgnoreCase))
                       .OrderBy(n => n, StringComparer.Ordinal);

        private static string ObjectName(string resourceName, string prefix)
            => resourceName[prefix.Length..^".sql".Length];

        private static string ResolveResourceName(string fileName)
        {
            var candidates = new[] { ProceduresPrefix + fileName, FunctionsPrefix + fileName, SeedPrefix + fileName };
            var match = candidates.FirstOrDefault(c => Assembly.GetManifestResourceInfo(c) is not null);

            return match ?? throw new InvalidOperationException(
                $"No embedded SQL resource named '{fileName}'. Make sure the file lives under " +
                "Persistence/Sql/Functions, /Procedures or /Seed and is built as an EmbeddedResource.");
        }

        private static string ReadResource(string resourceName)
        {
            using var stream = Assembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException($"Embedded SQL resource '{resourceName}' could not be opened.");

            // detectEncodingFromByteOrderMarks strips a BOM, which would otherwise sit in front
            // of CREATE OR ALTER and make it no longer the first statement in the batch.
            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            return reader.ReadToEnd();
        }
    }
}
