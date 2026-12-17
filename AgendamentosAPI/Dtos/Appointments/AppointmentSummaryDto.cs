using AgendamentosAPI.Domain.Entities.Enums;

namespace AgendamentosAPI.Dtos.Appointments;

public record AppointmentSummaryDto(
    Guid Id,
    string AppointmentTitle,
    DateTimeOffset Start,
    DateTimeOffset End,
    AppointmentStatus Status
);