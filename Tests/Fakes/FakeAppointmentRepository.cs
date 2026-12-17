using AgendamentosAPI.Domain.Entities;
using AgendamentosAPI.Domain.Entities.Enums;
using AgendamentosAPI.Domain.Helpers;
using AgendamentosAPI.Domain.Ports;
using AgendamentosAPI.Domain.Ports.RepositoryPorts;
using AgendamentosAPI.Domain.Ports.ServicePorts;
using AgendamentosAPI.Dtos.Appointments;
using AgendamentosAPI.Dtos.Appointments.Filters;
using AgendamentosAPI.Dtos.Customer;
using AgendamentosAPI.Dtos.Customer.Filters;
using AgendamentosAPI.Dtos.ServiceProvider;
using AgendamentosAPI.Dtos.ServiceProvider.Filters;

namespace Tests.Fakes;

internal sealed class FakeAppointmentRepository : IAppointmentRepository
{
    public List<Appointment> Items { get; } = new List<Appointment>();
    public List<string> CallLog { get; }
    public bool NextHasConflict { get; set; }
    public Exception? ThrowOnAdd { get; set; }
    public Exception? ThrowOnUpdate { get; set; }
    public AppointmentFilter? LastSearchFilter { get; private set; }
    public int LastPendingLimit { get; private set; }

    public FakeAppointmentRepository(List<string>? callLog = null)
    {
        if (callLog is null)
        {
            CallLog = new List<string>();
        }
        else
        {
            CallLog = callLog;
        }
    }

    public Task AddAppointmentAsync(Appointment appointment)
    {
        CallLog.Add("appointmentRepo:add");

        if (ThrowOnAdd is not null)
        {
            throw ThrowOnAdd;
        }

        Items.Add(appointment);
        return Task.CompletedTask;
    }

    public Task UpdateAppointmentAsync(Appointment appointment)
    {
        CallLog.Add("appointmentRepo:update");

        if (ThrowOnUpdate is not null)
        {
            throw ThrowOnUpdate;
        }

        return Task.CompletedTask;
    }

    public Task<Appointment?> GetAppointmentByIdAsync(Guid id)
    {
        foreach (Appointment item in Items)
        {
            if (item.Id == id)
            {
                return Task.FromResult<Appointment?>(item);
            }
        }

        return Task.FromResult<Appointment?>(null);
    }

    public Task<List<Appointment>> ListAppointmentsByProviderIdAsync(Guid id, int limit)
    {
        var result = new List<Appointment>();
        foreach (Appointment item in Items)
        {
            if (item.ProviderId == id && result.Count < limit)
            {
                result.Add(item);
            }
        }

        return Task.FromResult(result);
    }

    public Task<PagedResult<Appointment>> SearchAppointmentsAsync(AppointmentFilter filter)
    {
        LastSearchFilter = filter;
        return Task.FromResult(new PagedResult<Appointment>(
            Items,
            Items.Count,
            filter.Page,
            filter.PageSize
        ));
    }

    public Task<bool> HasConflictAsync(
        Guid providerId,
        Guid customerId,
        DateTimeOffset start,
        DateTimeOffset end)
    {
        if (NextHasConflict)
        {
            return Task.FromResult(true);
        }

        DateTimeOffset utcStart = start.ToUniversalTime();
        DateTimeOffset utcEnd = end.ToUniversalTime();

        foreach (Appointment item in Items)
        {
            bool sameParticipant = item.ProviderId == providerId || item.CustomerId == customerId;
            bool overlaps = item.Start.ToUniversalTime() < utcEnd && item.End.ToUniversalTime() > utcStart;

            if (item.Status == AppointmentStatus.Scheduled && sameParticipant && overlaps)
            {
                return Task.FromResult(true);
            }
        }

        return Task.FromResult(false);
    }

    public Task<IReadOnlyCollection<TimePeriod>> GetScheduledPeriodsAsync(
        Guid providerId,
        DateTimeOffset startUtc,
        DateTimeOffset endUtc)
    {
        CallLog.Add("appointmentRepo:getScheduled");

        DateTimeOffset utcStart = startUtc.ToUniversalTime();
        DateTimeOffset utcEnd = endUtc.ToUniversalTime();
        var periods = new List<TimePeriod>();

        foreach (Appointment item in Items)
        {
            bool overlaps = item.Start.ToUniversalTime() < utcEnd && item.End.ToUniversalTime() > utcStart;
            if (item.ProviderId == providerId && item.Status == AppointmentStatus.Scheduled && overlaps)
            {
                periods.Add(new TimePeriod(item.Start.ToUniversalTime(), item.End.ToUniversalTime()));
            }
        }

        return Task.FromResult<IReadOnlyCollection<TimePeriod>>(periods);
    }

    public Task<PagedResult<AppointmentSummaryDto>> GetPendingScheduledByCustomerAsync(Guid customerId, int limit)
    {
        LastPendingLimit = limit;
        return Task.FromResult(BuildPendingResult(customerId, null, limit));
    }

    public Task<PagedResult<AppointmentSummaryDto>> GetPendingScheduledByProviderAsync(Guid providerId, int limit)
    {
        LastPendingLimit = limit;
        return Task.FromResult(BuildPendingResult(null, providerId, limit));
    }

    public Task DeleteAppointmentAsync(Appointment appointment)
    {
        Items.Remove(appointment);
        return Task.CompletedTask;
    }

    private PagedResult<AppointmentSummaryDto> BuildPendingResult(Guid? customerId, Guid? providerId, int limit)
    {
        int normalizedLimit = PaginationDefaults.NormalizePageSize(limit);
        var matching = new List<AppointmentSummaryDto>();

        foreach (Appointment item in Items)
        {
            if (item.Status != AppointmentStatus.Scheduled)
            {
                continue;
            }

            if (customerId.HasValue && item.CustomerId != customerId.Value)
            {
                continue;
            }

            if (providerId.HasValue && item.ProviderId != providerId.Value)
            {
                continue;
            }

            matching.Add(new AppointmentSummaryDto(
                item.Id,
                item.AppointmentTitle,
                item.Start.ToUniversalTime(),
                item.End.ToUniversalTime(),
                item.Status
            ));
        }

        int totalCount = matching.Count;
        var pageItems = new List<AppointmentSummaryDto>();
        for (int i = 0; i < matching.Count && i < normalizedLimit; i++)
        {
            pageItems.Add(matching[i]);
        }

        return new PagedResult<AppointmentSummaryDto>(
            pageItems,
            totalCount,
            PaginationDefaults.DefaultPage,
            normalizedLimit
        );
    }
}

internal sealed class FakeCustomerRepository : ICustomerRepository
{
    public List<Customer> Items { get; } = new List<Customer>();
    public int UpdateCalls { get; private set; }
    public CustomerFilter? LastSearchFilter { get; private set; }

    public async Task AddCustomerAsync(Customer customer)
    {
        throw new NotImplementedException();
    }

    public Task<Customer?> GetCustomerByIdAsync(Guid id)
    {
        foreach (Customer item in Items)
        {
            if (item.Id == id)
            {
                return Task.FromResult<Customer?>(item);
            }
        }

        return Task.FromResult<Customer?>(null);
    }

    public Task UpdateCustomerAsync(Customer customer)
    {
        UpdateCalls++;
        return Task.CompletedTask;
    }

    public async Task<List<CustomerSummaryOutDto>> ListCustomersAsync(int limit)
    {
        throw new NotImplementedException();
    }

    public Task<PagedResult<CustomerSummaryOutDto>> SearchCustomersAsync(CustomerFilter filter)
    {
        LastSearchFilter = filter;
        return Task.FromResult(new PagedResult<CustomerSummaryOutDto>(
            new List<CustomerSummaryOutDto>(),
            0,
            filter.Page,
            filter.PageSize
        ));
    }

    public async Task DeleteCustomerAsync(Customer customer)
    {
        throw new NotImplementedException();
    }

    // Caso ICustomerRepository possua outros métodos (Add/Delete/List), implemente lançando NotImplementedException
}

internal sealed class FakeProviderRepository : IProviderRepository
{
    public List<Provider> Items { get; } = new List<Provider>();
    public int UpdateCalls { get; private set; }
    public ProviderFilter? LastSearchFilter { get; private set; }

    public async Task AddProviderAsync(Provider provider)
    {
        throw new NotImplementedException();
    }

    public Task<Provider?> GetProviderByIdAsync(Guid id)
    {
        foreach (Provider item in Items)
        {
            if (item.Id == id)
            {
                return Task.FromResult<Provider?>(item);
            }
        }

        return Task.FromResult<Provider?>(null);
    }

    public Task UpdateProviderAsync(Provider provider)
    {
        UpdateCalls++;
        return Task.CompletedTask;
    }

    public async Task<List<ProviderSummaryOutDto>> ListProvidersAsync(int limit)
    {
        throw new NotImplementedException();
    }

    public Task<PagedResult<ProviderSummaryOutDto>> SearchProvidersAsync(ProviderFilter filter)
    {
        LastSearchFilter = filter;
        return Task.FromResult(new PagedResult<ProviderSummaryOutDto>(
            new List<ProviderSummaryOutDto>(),
            0,
            filter.Page,
            filter.PageSize
        ));
    }

    public async Task DeleteProviderAsync(Provider provider)
    {
        throw new NotImplementedException();
    }

    // Caso IProviderRepository possua outros métodos (Add/Delete/List), implemente lançando NotImplementedException
}

internal sealed class FakeCalendarIntegrationService : ICalendarIntegrationService
{
    public List<string> CallLog { get; }
    public List<TimePeriod> BusyPeriodsToReturn { get; } = new List<TimePeriod>();
    public string NextExternalEventId { get; set; } = "evt-google-123";
    public int GetBusyCalls { get; private set; }
    public int CreateEventCalls { get; private set; }
    public int UpdateEventCalls { get; private set; }
    public int CancelEventCalls { get; private set; }
    public string? LastCanceledExternalId { get; private set; }
    public string? LastUpdatedTitle { get; private set; }
    public string? LastUpdatedObservations { get; private set; }

    public FakeCalendarIntegrationService(List<string>? callLog = null)
    {
        if (callLog is null)
        {
            CallLog = new List<string>();
        }
        else
        {
            CallLog = callLog;
        }
    }

    public Task<IReadOnlyCollection<TimePeriod>> GetBusyPeriodsAsync(
        string calendarId,
        DateTimeOffset start,
        DateTimeOffset end)
    {
        GetBusyCalls++;
        CallLog.Add("calendar:getBusy");
        return Task.FromResult<IReadOnlyCollection<TimePeriod>>(BusyPeriodsToReturn);
    }

    public Task<string> CreateEventAsync(string calendarId, Appointment appointment)
    {
        CreateEventCalls++;
        CallLog.Add("calendar:create");
        return Task.FromResult(NextExternalEventId);
    }

    public Task UpdateEventAsync(string calendarId, Appointment appointment)
    {
        UpdateEventCalls++;
        LastUpdatedTitle = appointment.AppointmentTitle;
        LastUpdatedObservations = appointment.Observations;
        CallLog.Add("calendar:update");
        return Task.CompletedTask;
    }

    public Task CancelEventAsync(string calendarId, string externalEventId)
    {
        CancelEventCalls++;
        LastCanceledExternalId = externalEventId;
        CallLog.Add("calendar:cancel");
        return Task.CompletedTask;
    }
}