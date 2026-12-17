using AgendamentosAPI.Domain.Entities;

namespace AgendamentosAPI.Dtos.ServiceProvider;

public record ProviderOutDto(
    Guid Id,
    string Name,
    string Cpf,
    string Email,
    string? CalendarId,
    TimeOnly WorkStartTime,
    TimeOnly WorkEndTime,
    string TimeZoneId,
    bool IsOvernightShift,
    bool IsActive
)
{
    public static ProviderOutDto FromEntity(Domain.Entities.Provider provider)
    {
        return new ProviderOutDto(
            provider.Id,
            provider.Name,
            provider.Cpf.Value,
            provider.Email.Value,
            provider.CalendarId,
            provider.WorkStartTime,
            provider.WorkEndTime,
            provider.TimeZoneId,
            provider.IsOvernightShift,
            provider.IsActive
        );
    }
}