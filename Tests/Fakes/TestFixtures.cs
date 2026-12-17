using AgendamentosAPI.Domain.Entities;
using AgendamentosAPI.Domain.Entities.Enums;
using AgendamentosAPI.Domain.Entities.ValueObjects;
using AgendamentosAPI.Dtos.Appointments;

namespace Tests.Fakes;

internal static class TestFixtures
{
    public const string SaoPauloTimeZoneId = "America/Sao_Paulo";

    public static readonly DateTimeOffset BaseNowUtc =
        new DateTimeOffset(2026, 12, 21, 17, 2, 0, TimeSpan.Zero); // 14:02 em -03:00

    public static Customer CreateCustomer(bool isActive = true)
    {
        var cpf = new Cpf("52998224725");
        var customer = new Customer(
            name: "Cliente Teste",
            cpf: cpf,
            phoneNumbers: new List<string> { "11999998888" }
        );

        if (!isActive)
        {
            customer.InactiveAccount();
        }

        return customer;
    }

    public static Provider CreateProvider(
        string? calendarId = null,
        bool isActive = true,
        TimeOnly? shiftStart = null,
        TimeOnly? shiftEnd = null,
        string timeZoneId = SaoPauloTimeZoneId)
    {
        TimeOnly start = new TimeOnly(8, 0);
        if (shiftStart.HasValue)
        {
            start = shiftStart.Value;
        }

        TimeOnly end = new TimeOnly(18, 0);
        if (shiftEnd.HasValue)
        {
            end = shiftEnd.Value;
        }

        var cpf = new Cpf("11144477735");
        var email = new Email("prestador@teste.com");

        var provider = new Provider(
            name: "Prestador Teste",
            cpf: cpf,
            email: email,
            workStartTime: start,
            workEndTime: end,
            timeZoneId: timeZoneId,
            calendarId: calendarId
        );

        if (!isActive)
        {
            provider.InactiveAccount();
        }

        return provider;
    }

    public static AppointmentInputDto CreateAppointmentInput(
        Guid providerId,
        Guid customerId,
        DateTimeOffset? start,
        DateTimeOffset? end,
        string title = "Consulta Inicial",
        AppointmentStatus status = AppointmentStatus.Scheduled,
        string? observations = "Observação teste")
    {
        return new AppointmentInputDto(
            providerId,
            customerId,
            start,
            end,
            title,
            status,
            observations
        );
    }

    public static Appointment CreateAppointment(
        Guid providerId,
        Guid customerId,
        DateTimeOffset start,
        DateTimeOffset end,
        string title = "Consulta",
        AppointmentStatus status = AppointmentStatus.Scheduled,
        string? observations = null,
        DateTimeOffset? utcNow = null,
        string? externalEventId = null)
    {
        var appointment = new Appointment(
            providerId,
            customerId,
            start,
            end,
            title,
            status,
            observations,
            utcNow
        );

        if (!string.IsNullOrWhiteSpace(externalEventId))
        {
            appointment.LinkExternalEvent(externalEventId);
        }

        return appointment;
    }
}