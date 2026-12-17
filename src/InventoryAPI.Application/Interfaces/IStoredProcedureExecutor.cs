using System.Collections.Generic;
using System.Threading.Tasks;

namespace InventoryAPI.Application.Interfaces
{
    /// <summary>
    /// Runs a stored procedure and materialises its result set as <typeparamref name="T"/>.
    /// <para>
    /// Parameters are always supplied as an explicit object — normally an anonymous type whose
    /// property names and order mirror the procedure's signature. Do not pass an entity: the
    /// two execution paths bind differently and neither fails loudly on a mismatch.
    /// <see cref="ExecuteScalarAsync"/> and <see cref="ExecuteNonQueryAsync"/> bind
    /// <em>by name</em> (an unmatched parameter silently becomes <c>NULL</c>), while
    /// <see cref="GetAllAsync"/> and <see cref="GetByIdAsync"/> bind <em>positionally</em>.
    /// </para>
    /// </summary>
    public interface IStoredProcedureExecutor<T> where T : class
    {
        Task<List<T>> GetAllAsync(string spName, object? param = null);

        Task<T?> GetByIdAsync(string spName, object? param = null);

        /// <summary>Runs the procedure and returns its <c>RETURN</c> value (typically a new id).</summary>
        Task<int> ExecuteScalarAsync(string spName, object? param = null);

        Task ExecuteNonQueryAsync(string spName, object? param = null);
    }
}
