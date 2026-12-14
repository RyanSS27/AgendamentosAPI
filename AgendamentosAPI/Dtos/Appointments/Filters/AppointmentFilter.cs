using AgendamentosAPI.Domain.Entities.Enums;
using AgendamentosAPI.Domain.Helpers;

namespace AgendamentosAPI.Dtos.Appointments.Filters;

public record AppointmentFilter(
    Guid? ProviderId = null,
    Guid? CustomerId = null,
    AppointmentStatus? Status = null,
    DateTimeOffset? PeriodStart = null,
    DateTimeOffset? PeriodEnd = null,
    int Page = PaginationDefaults.DefaultPage,
    int PageSize = PaginationDefaults.DefaultPageSize
);