using AgendamentosAPI.Domain.Entities;
using AgendamentosAPI.Dtos.Appointments;
using AgendamentosAPI.Dtos.Appointments.Filters;

namespace AgendamentosAPI.Domain.Ports.ServicePorts;

public interface IAppointmentService
{
    Task<IReadOnlyCollection<TimePeriod>> GetBusyPeriodsSlotsAsync(Guid providerId, DateOnly start, DateOnly end);
    Task<FreeSlotsResponse> GetFreePeriodsSlotsAsync(Guid providerId, DateOnly start, DateOnly end, TimeSpan duration);
    Task<AppointmentOutDto> GetAppointmentByIdAsync(Guid appointmentId);
    Task<AppointmentOutDto> AddAppointmentAsync(AppointmentInputDto appointmentInput);
    Task<AppointmentOutDto> UpdateAppointmentAsync(Guid appointmentId, AppointmentUpdateDto appointmentUpdate);
    Task<AppointmentOutDto> CancelAppointmentAsync(Guid appointmentId);
    Task<PagedResult<AppointmentOutDto>> SearchAppointmentAsync(AppointmentFilter filter);

    // Apenas para testes
    Task DeleteAppointmentAsync(Guid appointmentId);
}

public record TimePeriod(DateTimeOffset Start, DateTimeOffset End);