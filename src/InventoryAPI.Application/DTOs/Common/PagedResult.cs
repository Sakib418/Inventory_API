using System;
using System.Collections.Generic;

namespace InventoryAPI.Application.DTOs.Common
{
    /// <summary>
    /// Query string of a paged list endpoint: <c>?page=1&amp;pageSize=25&amp;search=…</c>.
    /// Out-of-range values are clamped rather than rejected; services read the clamped values
    /// through <see cref="Normalize"/>.
    /// </summary>
    public sealed class PageRequest
    {
        public const int DefaultPageSize = 25;
        public const int MaxPageSize = 100;

        /// <summary>1-based; values below 1 are treated as 1.</summary>
        public int Page { get; set; } = 1;

        /// <summary>Clamped to 1..<see cref="MaxPageSize"/>.</summary>
        public int PageSize { get; set; } = DefaultPageSize;

        /// <summary>Case-insensitive "contains" filter, trimmed; empty means no filter.</summary>
        public string? Search { get; set; }

        /// <summary>The same request with page, size and search brought into range.</summary>
        public PageRequest Normalize()
        {
            var size = Math.Clamp(PageSize, 1, MaxPageSize);
            // Keep (page - 1) * size inside an int for Skip.
            var page = Math.Clamp(Page, 1, int.MaxValue / size);
            var search = string.IsNullOrWhiteSpace(Search) ? null : Search.Trim();
            return new PageRequest { Page = page, PageSize = size, Search = search };
        }

        /// <summary>Rows before this page (meaningful on a normalised request).</summary>
        public int Skip => (Page - 1) * PageSize;
    }

    /// <summary>One page of a list, plus what the client needs to page through the rest.</summary>
    public sealed class PagedResult<T>
    {
        public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();

        public int Page { get; init; }

        public int PageSize { get; init; }

        /// <summary>Rows matching the search across all pages.</summary>
        public int TotalCount { get; init; }

        public bool HasMore { get; init; }

        public static PagedResult<T> Create(IReadOnlyList<T> items, PageRequest request, int totalCount) => new()
        {
            Items = items,
            Page = request.Page,
            PageSize = request.PageSize,
            TotalCount = totalCount,
            HasMore = (long)request.Page * request.PageSize < totalCount,
        };
    }
}
