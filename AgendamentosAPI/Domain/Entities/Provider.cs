using System.Text.RegularExpressions;
using AgendamentosAPI.Domain.Exceptions;
using AgendamentosAPI.Domain.Helpers;

namespace AgendamentosAPI.Domain.Entities;

public class Provider
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; }
    public string Cpf { get; private set; }
    public string? Email { get; private set; }
    public string? CalendarId { get; private set; }

    public TimeOnly WorkStartTime { get; private set; }
    public TimeOnly WorkEndTime { get; private set; }
    public string TimeZoneId { get; private set; } = "America/Sao_Paulo";

    public bool IsOvernightShift => WorkEndTime < WorkStartTime;
    public bool IsActive { get; private set; } = true;

    public Provider(
        string name,
        string cpf,
        string? email,
        TimeOnly workStartTime,
        TimeOnly workEndTime,
        string? calendarId = null,
        string? timeZoneId = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("É necessário informar o nome do prestador.");

        Cpf = ValidateCpf(cpf);
        ValidateWorkSchedule(workStartTime, workEndTime);

        var resolvedTimeZone = string.IsNullOrWhiteSpace(timeZoneId)
            ? "America/Sao_Paulo"
            : timeZoneId.Trim();
        ValidateTimeZone(resolvedTimeZone);

        Name = name.Trim();
        Email = email;
        WorkStartTime = workStartTime;
        WorkEndTime = workEndTime;
        CalendarId = calendarId;
        TimeZoneId = resolvedTimeZone;
    }

    protected Provider() { }

    public TimeZoneInfo GetTimeZone() => TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);

    public (DateTimeOffset StartUtc, DateTimeOffset EndUtc) GetShiftBoundsUtc(DateOnly date)
    {
        var timeZone = GetTimeZone();
        var localStart = date.ToDateTime(WorkStartTime);
        var endDate = IsOvernightShift ? date.AddDays(1) : date;
        var localEnd = endDate.ToDateTime(WorkEndTime);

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

    public void ChangeName(string newName)
    {
        if (string.IsNullOrWhiteSpace(newName))
            throw new DomainException("O novo nome não pode ser vazio.");

        Name = newName.Trim();
    }

    public void ChangeEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("O novo Email não pode ser vazio.");

        Email = email;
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

    public void InactiveAccount()
    {
        IsActive = false;
    }

    public void ActiveAccount()
    {
        IsActive = true;
    }

    public void UpdateDetails(
        string name,
        string cpf,
        string email,
        string? calendarId,
        TimeOnly newStart,
        TimeOnly newEnd,
        string? timeZoneId = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O novo nome não pode ser vazio.");

        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("O novo Email não pode ser vazio.");

        var cleanCpf = ValidateCpf(cpf);
        ValidateWorkSchedule(newStart, newEnd);

        string? resolvedTimeZone = null;
        if (!string.IsNullOrWhiteSpace(timeZoneId))
        {
            resolvedTimeZone = timeZoneId.Trim();
            ValidateTimeZone(resolvedTimeZone);
        }

        Name = name.Trim();
        Cpf = cleanCpf;
        Email = email;
        CalendarId = calendarId;
        WorkStartTime = newStart;
        WorkEndTime = newEnd;

        if (resolvedTimeZone is not null)
            TimeZoneId = resolvedTimeZone;
    }

    public void CorrectCpf(string correctCpf)
    {
        Cpf = ValidateCpf(correctCpf);
    }

    private static string ValidateCpf(string cpf)
    {
        if (string.IsNullOrWhiteSpace(cpf))
            throw new DomainException("O CPF é obrigatório.");

        var cleanCpf = DataNormalizer.NormalizeDigits(cpf);

        if (cleanCpf.Length != 11)
            throw new DomainException("O CPF deve seguir o formato de 11 dígitos numéricos.");

        return cleanCpf;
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
}