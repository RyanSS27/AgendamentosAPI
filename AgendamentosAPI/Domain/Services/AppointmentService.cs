using AgendamentosAPI.Domain.Entities;
using AgendamentosAPI.Domain.Entities.Enums;
using AgendamentosAPI.Domain.Exceptions;
using AgendamentosAPI.Domain.Ports;
using AgendamentosAPI.Domain.Ports.RepositoryPorts;
using AgendamentosAPI.Domain.Ports.ServicePorts;
using AgendamentosAPI.Dtos.Appointments;
using AgendamentosAPI.Dtos.Appointments.Filters;

namespace AgendamentosAPI.Domain.Services;

public class AppointmentService(
    IServiceProviderRepository providerRepository,
    ICustomerRepository customerRepository,
    IAppointmentRepository appointmentRepository,
    ICalendarIntegrationService calendarService) : IAppointmentService
{
    private const int MaxSearchPeriodDays = 35;
    private const int MaxAppointmentDurationMinutes = 90;
    private const int MaxPageSize = 25;
    private const int DefaultPageSize = 15;
    public Task<IReadOnlyCollection<TimePeriod>> GetBusyPeriodsSlotsAsync(Guid providerId, DateOnly start, DateOnly end)
    {
        throw new NotImplementedException();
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

        if (provider.CalendarId is null)
            throw new DomainException("O Id do Calendário do prestador ainda não foi cadastrado.");

        var providerToday = DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, provider.GetTimeZone()).DateTime);

        if (startDate < providerToday) 
            throw new DomainException("As datas passadas para busca não podem ser datas já ultrapassadas.");
        
        if (endDate.DayNumber - startDate.DayNumber > MaxSearchPeriodDays)
        {
            endDate = startDate.AddDays(MaxSearchPeriodDays);
        }

        // Caso o turno seja noturno, GetShiftBoundsUtc já projeta o fim do último turno para o dia seguinte em UTC
        var (searchRangeStartUtc, _) = provider.GetShiftBoundsUtc(startDate);
        var (_, searchRangeEndUtc) = provider.GetShiftBoundsUtc(endDate);
        
        var busyPeriods = await calendarService.GetBusyPeriodsAsync(
            provider.CalendarId, 
            searchRangeStartUtc, 
            searchRangeEndUtc); 
        
        var responseDays = new List<DailyFreeTime>(); 
        
        for (var date = startDate; date <= endDate; date = date.AddDays(1)) 
        {
            // Lista secundária que vai compor o nó do JSON "TimePeriods" de cada dia
            var freePeriodsOfDay = new List<TimePeriod>();

            var (startPeriod, shiftEnd) = provider.GetShiftBoundsUtc(date);

            var busyPeriodsOfTheDate = busyPeriods
                .Where(p => p.Start < shiftEnd && p.End > startPeriod)
                .OrderBy(p => p.Start)
                .ToList();

            if (busyPeriodsOfTheDate.Count == 0)
            {
                freePeriodsOfDay.Add(new TimePeriod(startPeriod, shiftEnd));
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
                            freePeriodsOfDay.Add(new TimePeriod(startPeriod, busyPeriod.Start));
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
                        freePeriodsOfDay.Add(new TimePeriod(startPeriod, shiftEnd));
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

        if (string.IsNullOrWhiteSpace(provider.CalendarId))
            throw new DomainException($"O prestador de serviço {provider.Name} ainda não contém agenda cadastrada.");
        
        var appointment = new Appointment(
            appointmentInput.ProviderId,
            appointmentInput.CustomerId,
            appointmentInput.Start.Value,
            appointmentInput.End.Value,
            appointmentInput.Title,
            appointmentInput.Status,
            observations: appointmentInput.Observations
        );
        
        switch (appointment.Status)
        {
            case AppointmentStatus.Scheduled:
                if (!provider.IsWithinWorkingHours(appointment.Start, appointment.End))
                    throw new DomainException("O horário informado está fora do expediente de atendimento do prestador.");

                // Melhorar esse fluxo retornando de quem é o compromisso que vem gerando conflito: do cliente ou provider
                var hasDbConflict = await appointmentRepository.HasConflictAsync(provider.Id, customer.Id, appointment.Start, appointment.End);
                if (hasDbConflict)
                    throw new DomainException("O período informado já possui um agendamento no sistema interno. Consulte os horários livres do prestador e se o cliente já não possui agendamento neste horário.");
                
                var ocupacoes = await calendarService.GetBusyPeriodsAsync(provider.CalendarId, appointment.Start, appointment.End);
                if (ocupacoes.Any())
                    throw new DomainException("O período informado está ocupado na agenda externa. Consulte os horários livres.");
                
                var externalId = await calendarService.CreateEventAsync(provider.CalendarId, appointment);
                appointment.LinkExternalEvent(externalId);
                break;

            case AppointmentStatus.Completed:
                var completedExternalId = await calendarService.CreateEventAsync(provider.CalendarId, appointment);
                appointment.LinkExternalEvent(completedExternalId);
                break;

            case AppointmentStatus.Canceled:
                break;
        }

        try
        {
            await appointmentRepository.AddAppointmentAsync(appointment);
        }
        catch (Exception e)
        {
            // caso haja erro no banco, ele tenta deletar o evento criado na agenda externa
            if (!string.IsNullOrEmpty(appointment.ExternalEventId))
                await calendarService.CancelEventAsync(provider.CalendarId, appointment.ExternalEventId);
            throw;
        }
        
        return AppointmentOutDto.FromEntity(appointment);
    }
    

    public async Task<AppointmentOutDto> UpdateAppointmentAsync(Guid appointmentId, AppointmentUpdateDto appointmentUpdate)
    {
        var appointment = await appointmentRepository.GetAppointmentByIdAsync(appointmentId);
        if (appointment is null)
            throw new NotFoundException($"Não foi possível encontrar o agendamento de Id '{appointmentId}'.");

        
        appointment.UpdateDetails(appointmentUpdate.Title, appointmentUpdate.Observations); // não está reconhecendo os atributos


        if (!string.IsNullOrWhiteSpace(appointment.ExternalEventId))
        {
            var provider = await providerRepository.GetProviderByIdAsync(appointment.ProviderId);

            if (provider is null)
                throw new NotFoundException($"Não há um prestador de serviço registrado com Id '{appointment.ProviderId}'.");
            
            if (string.IsNullOrWhiteSpace(provider.CalendarId))
                throw new DomainException("O calendar id do prestador não está consta para o atualizar o evento na agenda externa.");
            
            await calendarService.UpdateEventAsync(provider.CalendarId, appointment);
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

    public async Task<AppointmentOutDto> CancelAppointmentAsync(Guid appointmentId)
    {
        var appointment = await appointmentRepository.GetAppointmentByIdAsync(appointmentId);
        if (appointment is null)
            throw new NotFoundException($"Não foi possível encontrar o agendamento de Id '{appointmentId}'.");
        
        appointment.Cancel();
        
        if (!string.IsNullOrWhiteSpace(appointment.ExternalEventId))
        {
            var provider = await providerRepository.GetProviderByIdAsync(appointment.ProviderId);
            if (provider is null)
                throw new NotFoundException($"Não há um prestador de serviço registrado com Id '{appointment.ProviderId}'.");
            
            if (string.IsNullOrWhiteSpace(provider.CalendarId))
                throw new DomainException("O calendar id do prestador não está consta para o atualizar o evento na agenda externa.");
            
            await calendarService.CancelEventAsync(provider.CalendarId, appointment.ExternalEventId);
        }
        
        await appointmentRepository.UpdateAppointmentAsync(appointment);

        return AppointmentOutDto.FromEntity(appointment);
    }
    
    public async Task<PagedResult<AppointmentOutDto>> SearchAppointmentAsync(AppointmentFilter filter)
    {
        var page = filter.Page < 1 ? 1 : filter.Page;
        int pageSize;
        if (filter.PageSize > MaxPageSize)
        {
            pageSize = MaxPageSize;
        }
        else if (filter.PageSize < 1)
        {
            pageSize = DefaultPageSize;
        }
        else
        {
            pageSize = filter.PageSize;
        }

        // Cria um novo record higienizado copiando os demais valores (non-destructive mutation)
        var safeFilter = filter with { Page = page, PageSize = pageSize };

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

    // apenas para testes:
    public async Task DeleteAppointmentAsync(Guid appointmentId)
    {
        throw new NotImplementedException();
    }
}