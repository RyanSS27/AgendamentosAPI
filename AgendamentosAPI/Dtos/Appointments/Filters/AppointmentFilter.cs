using AgendamentosAPI.Domain.Entities.Enums;
using AgendamentosAPI.Domain.Helpers;
using AgendamentosAPI.Dtos.Common;

namespace AgendamentosAPI.Dtos.Appointments.Filters;

public record AppointmentFilter : PagedFilter
{
    public Guid? ProviderId { get; init; }
    public Guid? CustomerId { get; init; }
    public AppointmentStatus? Status { get; init; }
    public DateTimeOffset? PeriodStart { get; init; }
    public DateTimeOffset? PeriodEnd { get; init; }
}