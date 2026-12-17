using AgendamentosAPI.Domain.Ports.ServicePorts;

namespace AgendamentosAPI.Dtos.Appointments;

public record DailyBusyTime(
    DateOnly Date,
    IReadOnlyCollection<TimePeriod> TimePeriods
);