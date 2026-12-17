namespace AgendamentosAPI.Dtos.Appointments;

public record BusySlotsResponse(
    IReadOnlyCollection<DailyBusyTime> BusyDays
);