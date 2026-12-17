using AgendamentosAPI.Domain.Entities;
using AgendamentosAPI.Domain.Entities.Enums;
using AgendamentosAPI.Domain.Exceptions;
using AgendamentosAPI.Domain.Helpers;
using AgendamentosAPI.Domain.Ports;
using AgendamentosAPI.Domain.Ports.RepositoryPorts;
using AgendamentosAPI.Domain.Ports.ServicePorts;
using AgendamentosAPI.Dtos.Appointments;
using AgendamentosAPI.Dtos.Appointments.Filters;

namespace AgendamentosAPI.Domain.Services;

public class AppointmentService(
    IProviderRepository providerRepository,
    ICustomerRepository customerRepository,
    IAppointmentRepository appointmentRepository,
    ICalendarIntegrationService calendarService,
    TimeProvider timeProvider) : IAppointmentService
{
    private const int MaxSearchPeriodDays = 42;
    private const int MaxAppointmentDurationMinutes = 90;

    public async Task<BusySlotsResponse> GetBusyPeriodsSlotsAsync(
        Guid providerId,
        DateOnly startDate,
        DateOnly endDate)
    {
        if (startDate > endDate)
        {
            throw new DomainException("A data de início não pode ser maior que a data de termino para a busca.");
        }

        var provider = await providerRepository.GetProviderByIdAsync(providerId);
        if (provider is null)
        {
            throw new NotFoundException($"Não há um prestador de serviço registrado com Id '{providerId}'.");
        }

        endDate = ClampSearchEndDate(startDate, endDate);

        var mergedBusyPeriods = await LoadMergedBusyPeriodsAsync(provider, startDate, endDate);
        var responseDays = new List<DailyBusyTime>();

        for (var date = startDate; date <= endDate; date = date.AddDays(1))
        {
            var busyPeriodsOfDay = new List<TimePeriod>();
            var (shiftStart, shiftEnd) = provider.GetShiftBoundsUtc(date);

            foreach (var busyPeriod in mergedBusyPeriods)
            {
                if (busyPeriod.Start >= shiftEnd || busyPeriod.End <= shiftStart)
                {
                    continue;
                }

                DateTimeOffset clippedStart = busyPeriod.Start;
                if (clippedStart < shiftStart)
                {
                    clippedStart = shiftStart;
                }

                DateTimeOffset clippedEnd = busyPeriod.End;
                if (clippedEnd > shiftEnd)
                {
                    clippedEnd = shiftEnd;
                }

                if (clippedEnd > clippedStart)
                {
                    busyPeriodsOfDay.Add(new TimePeriod(
                        clippedStart.ToUniversalTime(),
                        clippedEnd.ToUniversalTime()));
                }
            }

            if (busyPeriodsOfDay.Count > 0)
            {
                responseDays.Add(new DailyBusyTime(date, busyPeriodsOfDay.AsReadOnly()));
            }
        }

        return new BusySlotsResponse(responseDays.AsReadOnly());
    }

    public async Task<FreeSlotsResponse> GetFreePeriodsSlotsAsync(
        Guid providerId,
        DateOnly startDate,
        DateOnly endDate,
        TimeSpan duration)
    {
        if (startDate > endDate)
            throw new DomainException("A data de início não pode ser maior que a data de termino para a busca.");

        if (duration.TotalMinutes < 10 || duration.TotalMinutes > MaxAppointmentDurationMinutes)
            throw new DomainException(
                "A duração da consulta deve ser de no mínimo 10 minutos e no máximo 90 minutos (1:30)");

        if (duration.TotalMinutes % 5 != 0)
            throw new DomainException("A duração solicitada deve ser um múltiplo de 5 minutos.");

        var provider = await providerRepository.GetProviderByIdAsync(providerId);
        if (provider is null)
            throw new NotFoundException($"Não há um prestador de serviço registrado com Id '{providerId}'.");

        var nowUtc = timeProvider.GetUtcNow();
        var providerToday = DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTime(nowUtc, provider.GetTimeZone()).DateTime);

        if (startDate < providerToday)
            throw new DomainException("As datas passadas para busca não podem ser datas já ultrapassadas.");

        // Limita o período de busca a no máximo 42 dias inclusivos. 
        endDate = ClampSearchEndDate(startDate, endDate); // ClampSearchEndDate = DataFinalDaBusca

        var mergedBusyPeriods = await LoadMergedBusyPeriodsAsync(provider, startDate, endDate);

        var roundedNowUtc = RoundUpToNextFiveMinutes(nowUtc);

        var responseDays = new List<DailyFreeTime>();

        for (var date = startDate; date <= endDate; date = date.AddDays(1))
        {
            // Lista secundária que vai compor o nó do JSON "TimePeriods" de cada dia
            var freePeriodsOfDay = new List<TimePeriod>();

            var (startPeriod, shiftEnd) = provider.GetShiftBoundsUtc(date);

            // No dia vigente, descarta horários passados arredondando o instante atual para o próximo múltiplo de 5 min
            if (date == providerToday && roundedNowUtc > startPeriod)
            {
                startPeriod = roundedNowUtc;
            }

            if (shiftEnd - startPeriod < duration)
                continue;

            var busyPeriodsOfTheDate = mergedBusyPeriods
                .Where(p => p.Start < shiftEnd && p.End > startPeriod)
                .ToList();

            if (busyPeriodsOfTheDate.Count == 0)
            {
                freePeriodsOfDay.Add(new TimePeriod(startPeriod.ToUniversalTime(), shiftEnd.ToUniversalTime()));
            }
            else
            {
                foreach (var busyPeriod in busyPeriodsOfTheDate)
                {
                    if (busyPeriod.Start >= startPeriod)
                    {
                        TimeSpan time = busyPeriod.Start - startPeriod;

                        if (time.TotalMinutes >= duration.TotalMinutes)
                        {
                            freePeriodsOfDay.Add(new TimePeriod(startPeriod.ToUniversalTime(), busyPeriod.Start.ToUniversalTime()));
                        }
                    }

                    if (busyPeriod.End > startPeriod)
                    {
                        startPeriod = busyPeriod.End;
                    }
                }

                // Essa última verificação deve ocorrer, pois o último período não é analisado no laço
                if (startPeriod < shiftEnd)
                {
                    TimeSpan lastGap = shiftEnd - startPeriod;
                    if (lastGap.TotalMinutes >= duration.TotalMinutes)
                        freePeriodsOfDay.Add(new TimePeriod(startPeriod.ToUniversalTime(), shiftEnd.ToUniversalTime()));
                }
            }

            // Só adiciona o dia à resposta se houver algum horário livre nele
            if (freePeriodsOfDay.Count > 0)
            {
                responseDays.Add(new DailyFreeTime(date, freePeriodsOfDay.AsReadOnly()));
            }
        }

        return new FreeSlotsResponse(responseDays.AsReadOnly());
    }

    public async Task<AppointmentOutDto> AddAppointmentAsync(AppointmentInputDto appointmentInput)
    {
        if (appointmentInput.Start is null || appointmentInput.End is null)
            throw new DomainException("Informe a data e o horário de início e término do agendamento.");

        var customer = await customerRepository.GetCustomerByIdAsync(appointmentInput.CustomerId);
        if (customer is null)
            throw new NotFoundException($"Não há um cliente registrado com Id '{appointmentInput.CustomerId}'.");

        var provider = await providerRepository.GetProviderByIdAsync(appointmentInput.ProviderId);
        if (provider is null)
            throw new NotFoundException($"Não há um prestador de serviço registrado com Id '{appointmentInput.ProviderId}'.");

        var appointment = new Appointment(
            appointmentInput.ProviderId,
            appointmentInput.CustomerId,
            appointmentInput.Start.Value,
            appointmentInput.End.Value,
            appointmentInput.Title,
            appointmentInput.Status,
            observations: appointmentInput.Observations,
            utcNow: timeProvider.GetUtcNow()
        );

        switch (appointment.Status)
        {
            case AppointmentStatus.Scheduled:
                // também tenho que salvar a data de inativação, para não se poder registrar agendamentos
                // passados que aconteceram depois da inativação
                if (!customer.IsActive)
                {
                    throw new DomainException("Não é possível realizar um agendamento para um cliente inativo.");
                }

                if (!provider.IsActive)
                {
                    throw new DomainException("Não é possível realizar um agendamento para um prestador de serviço inativo.");
                }

                if (!provider.IsWithinWorkingHours(appointment.Start, appointment.End))
                    throw new DomainException("O horário informado está fora do expediente de atendimento do prestador.");

                // Melhorar esse fluxo retornando de quem é o compromisso que vem gerando conflito: do cliente ou provider
                var hasDbConflict = await appointmentRepository.HasConflictAsync(provider.Id, customer.Id, appointment.Start, appointment.End);
                if (hasDbConflict)
                    throw new DomainException("O período informado já possui um agendamento no sistema interno. Consulte os horários livres do prestador e se o cliente já não possui agendamento neste horário.");

                if (provider.HasExternalCalendar)
                {
                    var ocupacoes = await calendarService.GetBusyPeriodsAsync(provider.CalendarId!, appointment.Start, appointment.End);
                    if (ocupacoes.Any())
                        throw new DomainException("O período informado está ocupado na agenda externa. Consulte os horários livres.");

                    var externalId = await calendarService.CreateEventAsync(provider.CalendarId!, appointment);
                    appointment.LinkExternalEvent(externalId);
                }
                break;

            case AppointmentStatus.Completed:
                if (provider.HasExternalCalendar)
                {
                    var completedExternalId = await calendarService.CreateEventAsync(provider.CalendarId!, appointment);
                    appointment.LinkExternalEvent(completedExternalId);
                }
                break;

            case AppointmentStatus.Canceled:
                break;
        }

        try
        {
            await appointmentRepository.AddAppointmentAsync(appointment);
        }
        catch (Exception)
        {
            // Caso haja erro no banco, tenta deletar o evento criado na agenda externa
            if (provider.HasExternalCalendar && !string.IsNullOrEmpty(appointment.ExternalEventId))
                await calendarService.CancelEventAsync(provider.CalendarId!, appointment.ExternalEventId);
            throw;
        }

        return AppointmentOutDto.FromEntity(appointment);
    }

    public async Task<AppointmentOutDto> UpdateAppointmentAsync(Guid appointmentId, AppointmentUpdateDto appointmentUpdate)
    {
        var appointment = await appointmentRepository.GetAppointmentByIdAsync(appointmentId);
        if (appointment is null)
            throw new NotFoundException($"Não foi possível encontrar o agendamento de Id '{appointmentId}'.");

        appointment.UpdateDetails(appointmentUpdate.Title, appointmentUpdate.Observations);

        if (!string.IsNullOrWhiteSpace(appointment.ExternalEventId))
        {
            var provider = await providerRepository.GetProviderByIdAsync(appointment.ProviderId);
            if (provider is null)
                throw new NotFoundException($"Não há um prestador de serviço registrado com Id '{appointment.ProviderId}'.");

            if (provider.HasExternalCalendar)
                await calendarService.UpdateEventAsync(provider.CalendarId!, appointment);
        }

        await appointmentRepository.UpdateAppointmentAsync(appointment);

        return AppointmentOutDto.FromEntity(appointment);
    }

    public async Task<AppointmentOutDto> CancelAppointmentAsync(Guid appointmentId)
    {
        var appointment = await appointmentRepository.GetAppointmentByIdAsync(appointmentId);
        if (appointment is null)
            throw new NotFoundException($"Não foi possível encontrar o agendamento de Id '{appointmentId}'.");

        if (appointment.Status == AppointmentStatus.Canceled)
            return AppointmentOutDto.FromEntity(appointment);

        appointment.Cancel();

        if (!string.IsNullOrWhiteSpace(appointment.ExternalEventId))
        {
            var provider = await providerRepository.GetProviderByIdAsync(appointment.ProviderId);
            if (provider is null)
                throw new NotFoundException($"Não há um prestador de serviço registrado com Id '{appointment.ProviderId}'.");

            if (provider.HasExternalCalendar)
                await calendarService.CancelEventAsync(provider.CalendarId!, appointment.ExternalEventId);
        }

        await appointmentRepository.UpdateAppointmentAsync(appointment);

        return AppointmentOutDto.FromEntity(appointment);
    }

    public async Task<AppointmentOutDto> GetAppointmentByIdAsync(Guid appointmentId)
    {
        var appointment = await appointmentRepository.GetAppointmentByIdAsync(appointmentId);
        if (appointment is null)
            throw new NotFoundException($"Não foi possível encontrar o agendamento de Id '{appointmentId}'.");

        return AppointmentOutDto.FromEntity(appointment);
    }

    public async Task<PagedResult<AppointmentOutDto>> SearchAppointmentAsync(AppointmentFilter filter)
    {
        // Cria um novo record higienizado copiando os demais valores (non-destructive mutation)
        var safeFilter = filter with
        {
            Page = PaginationDefaults.NormalizePage(filter.Page),
            PageSize = PaginationDefaults.NormalizePageSize(filter.PageSize)
        };

        var pagedAppointments = await appointmentRepository.SearchAppointmentsAsync(safeFilter);

        // Converte as entidades paginadas para DTOs de saída com instantes em UTC (RNF0011)
        var dtos = pagedAppointments.Items
            .Select(AppointmentOutDto.FromEntity)
            .ToList();

        return new PagedResult<AppointmentOutDto>(
            dtos,
            pagedAppointments.TotalCount,
            pagedAppointments.Page,
            pagedAppointments.PageSize
        );
    }

    private async Task<List<TimePeriod>> LoadMergedBusyPeriodsAsync(
        Provider provider,
        DateOnly startDate,
        DateOnly endDate)
    {
        // Caso o turno seja noturno, GetShiftBoundsUtc já projeta o fim do último turno para o dia seguinte em UTC
        var (searchRangeStartUtc, _) = provider.GetShiftBoundsUtc(startDate);
        var (_, searchRangeEndUtc) = provider.GetShiftBoundsUtc(endDate);

        var allBusyPeriods = new List<TimePeriod>(
            await appointmentRepository.GetScheduledPeriodsAsync(provider.Id, searchRangeStartUtc, searchRangeEndUtc));

        // Se o prestador possuir agenda externa, tenta complementar 
        if (provider.HasExternalCalendar)
        {
            var externalBusyPeriods = await calendarService.GetBusyPeriodsAsync(
                provider.CalendarId!,
                searchRangeStartUtc,
                searchRangeEndUtc);

            allBusyPeriods.AddRange(externalBusyPeriods);
        }

        // Mescla períodos sobrepostos ou adjacentes entre sistema e agenda externa
        return MergeOverlappingPeriods(allBusyPeriods);
    }

    private static List<TimePeriod> MergeOverlappingPeriods(IEnumerable<TimePeriod> periods)
    {
        var ordered = periods
            .Select(p => new TimePeriod(p.Start.ToUniversalTime(), p.End.ToUniversalTime()))
            .Where(p => p.End > p.Start)
            .OrderBy(p => p.Start)
            .ThenBy(p => p.End)
            .ToList();

        if (ordered.Count == 0)
            return [];

        var merged = new List<TimePeriod>(ordered.Count) { ordered[0] };

        for (var i = 1; i < ordered.Count; i++)
        {
            var current = ordered[i];
            var last = merged[^1];

            // Se o período atual sobrepõe ou encosta no anterior, unifica em um único bloco contínuo
            if (current.Start <= last.End)
            {
                var maxEnd = current.End > last.End ? current.End : last.End;
                merged[^1] = last with { End = maxEnd };
            }
            else
            {
                merged.Add(current);
            }
        }

        return merged;
    }

    private static DateOnly ClampSearchEndDate(DateOnly startDate, DateOnly endDate)
    {
        var totalDays = endDate.DayNumber - startDate.DayNumber + 1;
        return totalDays > MaxSearchPeriodDays
            ? startDate.AddDays(MaxSearchPeriodDays - 1)
            : endDate;
    }

    private static DateTimeOffset RoundUpToNextFiveMinutes(DateTimeOffset dateTime)
    {
        var fiveMinutesTicks = TimeSpan.FromMinutes(5).Ticks;
        var remainder = dateTime.Ticks % fiveMinutesTicks;

        return remainder == 0
            ? dateTime
            : new DateTimeOffset(dateTime.Ticks + (fiveMinutesTicks - remainder), dateTime.Offset);
    }

    // apenas para testes:
    public async Task DeleteAppointmentAsync(Guid appointmentId)
    {
        throw new NotImplementedException();
    }
}
