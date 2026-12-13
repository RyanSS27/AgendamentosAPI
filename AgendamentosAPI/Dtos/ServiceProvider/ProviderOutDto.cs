namespace AgendamentosAPI.Dtos.ServiceProvider;

public record ProviderOutDto(
    Guid Id,
    string Name,
    string Cpf,
    string? Email,
    string? CalendarId,
    TimeOnly WorkStartTime,
    TimeOnly WorkEndTime,
    bool IsOvernightShift,
    bool IsActive
)
{
    public static ProviderOutDto FromEntity(Domain.Entities.ServiceProvider provider)
    {
        return new ProviderOutDto(
            provider.Id,
            provider.Name,
            provider.Cpf,
            provider.Email,
            provider.CalendarId,
            provider.WorkStartTime,
            provider.WorkEndTime,
            provider.IsOvernightShift,
            provider.IsActive
        );
    }
}