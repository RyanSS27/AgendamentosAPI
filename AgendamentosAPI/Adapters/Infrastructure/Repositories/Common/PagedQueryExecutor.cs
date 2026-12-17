using AgendamentosAPI.Domain.Helpers;
using AgendamentosAPI.Dtos.Appointments;
using AgendamentosAPI.Dtos.Common;
using Microsoft.EntityFrameworkCore;

namespace AgendamentosAPI.Adapters.Infrastructure.Repositories.Common;

internal static class PagedQueryExecutor
{
    public static async Task<PagedResult<T>> ExecuteAsync<T>(
        IQueryable<T> orderedQuery,
        PagedFilter filter)
    {
        int page = PaginationDefaults.NormalizePage(filter.Page);
        int pageSize = PaginationDefaults.NormalizePageSize(filter.PageSize);

        int totalCount = await orderedQuery.CountAsync();
        if (totalCount == 0)
        {
            return new PagedResult<T>(
                new List<T>(),
                0,
                page,
                pageSize
            );
        }

        List<T> items = await orderedQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<T>(
            items,
            totalCount,
            page,
            pageSize
        );
    }

    public static string BuildContainsPattern(string value)
    {
        string escaped = value
            .Trim()
            .ToLowerInvariant()
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");

        return "%" + escaped + "%";
    }
}