using System.Text.RegularExpressions;
using AgendamentosAPI.Domain.Entities.ValueObjects;
using AgendamentosAPI.Domain.Exceptions;
using AgendamentosAPI.Domain.Helpers;

namespace AgendamentosAPI.Domain.Entities;

public class Provider : Person
{
    public Email Email { get; private set; } = null!;
    public string? CalendarId { get; private set; }
    public bool HasExternalCalendar => !string.IsNullOrWhiteSpace(CalendarId);
    
    public TimeOnly WorkStartTime { get; private set; }
    public TimeOnly WorkEndTime { get; private set; }
    public string TimeZoneId { get; private set; } = "America/Sao_Paulo";

    public bool IsOvernightShift => WorkEndTime < WorkStartTime;

    public Provider(
        string name,
        Cpf cpf,
        Email email,
        TimeOnly workStartTime,
        TimeOnly workEndTime,
        string? calendarId = null,
        string? timeZoneId = null)
        : base(name, cpf)
    {
        if (email is null)
            throw new DomainException("O e-mail do prestador é obrigatório.");

        ValidateWorkSchedule(workStartTime, workEndTime);

        var resolvedTimeZone = string.IsNullOrWhiteSpace(timeZoneId)
            ? "America/Sao_Paulo"
            : timeZoneId.Trim();
        ValidateTimeZone(resolvedTimeZone);

        Email = email;
        WorkStartTime = workStartTime;
        WorkEndTime = workEndTime;
        CalendarId = NormalizeCalendarId(calendarId);
        TimeZoneId = resolvedTimeZone;
    }

    protected Provider() { }

    public void UpdateDetails(
        string name,
        Cpf cpf,
        Email email,
        string? calendarId,
        TimeOnly newStart,
        TimeOnly newEnd,
        string? timeZoneId = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O novo nome não pode ser vazio.");

        if (cpf is null)
            throw new DomainException("O CPF é obrigatório.");

        if (email is null)
            throw new DomainException("O e-mail do prestador é obrigatório.");

        ValidateWorkSchedule(newStart, newEnd);

        string? resolvedTimeZone = null;
        if (!string.IsNullOrWhiteSpace(timeZoneId))
        {
            resolvedTimeZone = timeZoneId.Trim();
            ValidateTimeZone(resolvedTimeZone);
        }

        Name = name.Trim();
        Cpf = cpf;
        Email = email;
        CalendarId = NormalizeCalendarId(calendarId);
        WorkStartTime = newStart;
        WorkEndTime = newEnd;

        if (resolvedTimeZone is not null)
            TimeZoneId = resolvedTimeZone;
    }

    public void ChangeEmail(Email newEmail)
    {
        Email = newEmail ?? throw new DomainException("O e-mail do prestador é obrigatório.");
    }

    public void ChangeCalendarId(string calendarId)
    {
        if (string.IsNullOrWhiteSpace(calendarId))
            throw new DomainException("O novo Id da agenda não pode ser vazio.");

        CalendarId = calendarId;
    }

    public void ChangeTimeZone(string timeZoneId)
    {
        var trimmedTimeZone = timeZoneId?.Trim() ?? string.Empty;
        ValidateTimeZone(trimmedTimeZone);
        TimeZoneId = trimmedTimeZone;
    }

    public TimeZoneInfo GetTimeZone() => TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);

    // Retorna o expediente que o funcionário vai cumprar em UTC com base na data
    public (DateTimeOffset StartUtc, DateTimeOffset EndUtc) GetShiftBoundsUtc(DateOnly date)
    {
        var timeZone = GetTimeZone();
        var localStart = date.ToDateTime(WorkStartTime);
        var endDate = IsOvernightShift ? date.AddDays(1) : date;
        var localEnd = endDate.ToDateTime(WorkEndTime);

        // o GetUtcOffset converta a string "America/Sao_Paulo" em fuso/número '-3'
        var startUtc = new DateTimeOffset(localStart, timeZone.GetUtcOffset(localStart)).ToUniversalTime();
        var endUtc = new DateTimeOffset(localEnd, timeZone.GetUtcOffset(localEnd)).ToUniversalTime();

        return (startUtc, endUtc);
    }

    public bool IsWithinWorkingHours(DateTimeOffset appointmentStartUtc, DateTimeOffset appointmentEndUtc)
    {
        var timeZone = GetTimeZone();
        var localApptStart = TimeZoneInfo.ConvertTime(appointmentStartUtc, timeZone);
        var localStartDate = DateOnly.FromDateTime(localApptStart.DateTime);

        var shiftDate = IsOvernightShift && TimeOnly.FromDateTime(localApptStart.DateTime) < WorkEndTime
            ? localStartDate.AddDays(-1)
            : localStartDate;

        var (shiftStartUtc, shiftEndUtc) = GetShiftBoundsUtc(shiftDate);

        return appointmentStartUtc >= shiftStartUtc && appointmentEndUtc <= shiftEndUtc;
    }

    private static void ValidateWorkSchedule(TimeOnly workStartTime, TimeOnly workEndTime)
    {
        if (workStartTime == workEndTime)
            throw new DomainException("O horário de inicio e termino de expediente não podem ser iguais.");
    }

    private static void ValidateTimeZone(string timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId) || !TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out _))
            throw new DomainException($"O fuso horário '{timeZoneId}' é inválido.");
    }
    
    private static string? NormalizeCalendarId(string? calendarId)
    {
        return string.IsNullOrWhiteSpace(calendarId) ? null : calendarId.Trim();
    }
}