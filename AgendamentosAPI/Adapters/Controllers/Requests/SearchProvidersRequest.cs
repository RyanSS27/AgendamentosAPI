namespace AgendamentosAPI.Adapters.Controllers.Requests;

public record SearchProvidersRequest : PagedRequest
{
    public string? Name { get; init; }
    public string? Cpf { get; init; }
    public string? Email { get; init; }
    public bool? IsActive { get; init; }
    public bool? HasExternalCalendar { get; init; }
}