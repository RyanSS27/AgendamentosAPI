using AgendamentosAPI.Dtos.Common;

namespace AgendamentosAPI.Dtos.ServiceProvider.Filters;

public record ProviderFilter : PagedFilter
{
    public string? Name { get; init; }
    public string? Cpf { get; init; }
    public string? Email { get; init; }
    public bool? IsActive { get; init; }
    public bool? HasExternalCalendar { get; init; }
}