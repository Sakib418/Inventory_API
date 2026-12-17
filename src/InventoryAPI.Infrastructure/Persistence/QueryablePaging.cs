using InventoryAPI.Application.DTOs.Common;
using Microsoft.EntityFrameworkCore;

namespace InventoryAPI.Infrastructure.Persistence
{
    public static class QueryablePaging
    {
        /// <summary>
        /// Counts the (already filtered and ordered) query and reads one page of it, both in SQL.
        /// <paramref name="request"/> must already be normalised.
        /// </summary>
        public static async Task<PagedResult<T>> ToPagedResultAsync<T>(this IQueryable<T> query, PageRequest request)
        {
            var total = await query.CountAsync();
            var items = total == 0 || request.Skip >= total
                ? new List<T>()
                : await query.Skip(request.Skip).Take(request.PageSize).ToListAsync();
            return PagedResult<T>.Create(items, request, total);
        }
    }
}
