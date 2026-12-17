using AgendamentosAPI.Domain.Entities;
using AgendamentosAPI.Domain.Ports.ServicePorts;
using AgendamentosAPI.Dtos.Appointments;
using AgendamentosAPI.Dtos.Appointments.Filters;

namespace AgendamentosAPI.Domain.Ports.RepositoryPorts;

public interface IAppointmentRepository
{
    Task AddAppointmentAsync(Appointment appointment);
    Task UpdateAppointmentAsync(Appointment appointment);
    Task<Appointment?> GetAppointmentByIdAsync(Guid id);
    Task<List<Appointment>> ListAppointmentsByProviderIdAsync(Guid id, int limit);
    Task<PagedResult<Appointment>> SearchAppointmentsAsync(AppointmentFilter filter);
    Task<bool> HasConflictAsync(Guid providerId, Guid customerId, DateTimeOffset start, DateTimeOffset end);
    Task<IReadOnlyCollection<TimePeriod>> GetScheduledPeriodsAsync(Guid providerId, DateTimeOffset startUtc, DateTimeOffset endUtc);
    Task<PagedResult<AppointmentSummaryDto>> GetPendingScheduledByCustomerAsync(Guid customerId, int limit);
    Task<PagedResult<AppointmentSummaryDto>> GetPendingScheduledByProviderAsync(Guid providerId, int limit);
    
    // Apenas para testes
    Task DeleteAppointmentAsync(Appointment appointment);
}