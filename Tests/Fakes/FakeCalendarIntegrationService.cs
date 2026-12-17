using AgendamentosAPI.Domain.Entities;
using AgendamentosAPI.Domain.Ports.ServicePorts;

namespace AgendamentosAPI.Tests.Fakes;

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
