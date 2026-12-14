using System.ComponentModel.DataAnnotations;
using AgendamentosAPI.Domain.Entities.Enums;
using AgendamentosAPI.Domain.Helpers;

namespace AgendamentosAPI.Adapters.Controllers.Requests;

public record SearchAppointmentsRequest
{
    public Guid? ProviderId { get; init; }
    public Guid? CustomerId { get; init; }
    public AppointmentStatus? Status { get; init; }

    public DateTimeOffset? PeriodStart { get; init; }
    public DateTimeOffset? PeriodEnd { get; init; }

    public int Page { get; init; } = PaginationDefaults.DefaultPage;
    public int PageSize { get; init; } = PaginationDefaults.DefaultPageSize;
}