namespace AgendamentosAPI.Adapters.Controllers.Requests;

public record SearchCustomersRequest : PagedRequest
{
    public string? Name { get; init; }
    public string? Cpf { get; init; }
    public string? PhoneNumber { get; init; }
    public bool? IsActive { get; init; }
}