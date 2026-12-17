using AgendamentosAPI.Dtos.Common;

namespace AgendamentosAPI.Dtos.Customer.Filters;

public record CustomerFilter : PagedFilter
{
    public string? Name { get; init; }
    public string? Cpf { get; init; }
    public string? PhoneNumber { get; init; }
    public bool? IsActive { get; init; }
}