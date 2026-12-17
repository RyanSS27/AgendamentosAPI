using AgendamentosAPI.Domain.Helpers;

namespace AgendamentosAPI.Adapters.Controllers.Requests;

public abstract record PagedRequest
{
    public int Page { get; init; } = PaginationDefaults.DefaultPage;
    public int PageSize { get; init; } = PaginationDefaults.DefaultPageSize;
}