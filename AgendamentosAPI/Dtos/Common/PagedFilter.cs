using AgendamentosAPI.Domain.Helpers;

namespace AgendamentosAPI.Dtos.Common;

public abstract record PagedFilter
{
    public int Page { get; init; } = PaginationDefaults.DefaultPage;
    public int PageSize { get; init; } = PaginationDefaults.DefaultPageSize;
}