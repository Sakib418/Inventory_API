using InventoryAPI.Application.Exceptions;
using InventoryAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Infrastructure.Services
{
    public abstract class BaseService
    {
        protected readonly InventoryDbContext _context;
        protected BaseService(InventoryDbContext context)
        {
            _context = context;
        }
        protected async Task ExecuteInTransactionAsync(Func<Task> action)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                await action.Invoke();
                await transaction.CommitAsync();
            }
            catch
            {
                await TryRollbackAsync(transaction);
                throw;
            }
        }

        /// <summary>
        /// Rolls back without masking the original failure. A posting procedure's own CATCH block
        /// may already have rolled the transaction back on the server (a nested ROLLBACK undoes
        /// the caller's transaction too), in which case a client-side rollback can throw.
        /// </summary>
        private static async Task TryRollbackAsync(IDbContextTransaction transaction)
        {
            try
            {
                await transaction.RollbackAsync();
            }
            catch (Exception)
            {
                // Already rolled back server-side; the exception being propagated is the real cause.
            }
        }

        /// <summary>
        /// Rejects a posting with no lines or with a non-positive quantity before anything is
        /// written. Stock-dependent rules (enough on hand, enough left in the batch, not returning
        /// more than was sold) are enforced by the posting procedures, which see committed data.
        /// </summary>
        protected static void RequireLines<T>(ICollection<T>? lines, string document, Func<T, decimal> quantity)
        {
            if (lines is null || lines.Count == 0)
                throw new BusinessRuleException($"A {document} needs at least one line.");

            if (lines.Any(l => quantity(l) <= 0))
                throw new BusinessRuleException($"Every {document} line needs a quantity greater than zero.");
        }

        /// <summary>
        /// Moves <c>Products.SIH</c> by <paramref name="delta"/>. Stock is otherwise maintained
        /// by the posting stored procedures; this is how the EF-side reversals undo them.
        /// </summary>
        /// <summary>
        /// Takes the Products rows WITH (UPDLOCK, HOLDLOCK) for the rest of the transaction, as the
        /// posting procedures do, so a delete and a concurrent posting of the same product serialise
        /// and the delete's checks (nothing sold from the batch, no returns) stay true until commit.
        /// </summary>
        protected async Task LockProductsAsync(IEnumerable<int> productIds)
        {
            var ids = productIds.Distinct().OrderBy(i => i).ToList();
            if (ids.Count == 0)
                return;
            // Integers only, so inlining them is safe; EF has no IN-list parameter for raw SQL.
            await _context.Database.ExecuteSqlRawAsync(
                $"SELECT COUNT(*) FROM dbo.Products WITH (UPDLOCK, HOLDLOCK) WHERE ProductID IN ({string.Join(",", ids)})");
        }

        protected async Task AdjustStockAsync(int productId, decimal delta)
        {
            var product = await _context.Products.FirstOrDefaultAsync(p => p.ProductID == productId);
            if (product is not null)
                product.SIH += delta;
        }

        protected async Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> action)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var result = await action.Invoke();
                await transaction.CommitAsync();
                return result;
            }
            catch
            {
                await TryRollbackAsync(transaction);
                throw;
            }
        }
    }
}
