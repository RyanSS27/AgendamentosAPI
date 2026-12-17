namespace AgendamentosAPI.Dtos.ServiceProvider;

public record ProviderSummaryOutDto(
    Guid Id,
    string Name,
    string Cpf,
    string Email,
    bool IsActive
);