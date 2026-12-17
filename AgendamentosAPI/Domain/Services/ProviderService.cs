using AgendamentosAPI.Domain.Entities;
using AgendamentosAPI.Domain.Entities.ValueObjects;
using AgendamentosAPI.Domain.Exceptions;
using AgendamentosAPI.Domain.Helpers;
using AgendamentosAPI.Domain.Ports;
using AgendamentosAPI.Domain.Ports.RepositoryPorts;
using AgendamentosAPI.Domain.Ports.ServicePorts;
using AgendamentosAPI.Dtos.Appointments;
using AgendamentosAPI.Dtos.ServiceProvider;
using AgendamentosAPI.Dtos.ServiceProvider.Filters;

namespace AgendamentosAPI.Domain.Services;
public class ProviderService(
    IProviderRepository repository,
    IAppointmentRepository appointmentRepository) : IProviderService
{
    public async Task<ProviderOutDto> AddProviderAsync(ProviderInpDto input)
    {
        if (input.WorkStartTime is null || input.WorkEndTime is null)
            throw new DomainException("Os horários de início e término do expediente são obrigatórios.");

        var provider = new Provider(
            input.Name,
            new Cpf(input.Cpf),
            new Email(input.Email),
            input.WorkStartTime.Value,
            input.WorkEndTime.Value,
            input.CalendarId,
            input.TimeZoneId
        );

        await repository.AddProviderAsync(provider);
        return ProviderOutDto.FromEntity(provider);
    }

    public async Task<ProviderOutDto> GetProviderByIdAsync(Guid id)
    {
        var provider = await repository.GetProviderByIdAsync(id);
        if (provider is null)
            throw new NotFoundException($"Prestador de serviço de id '{id}' não encontrado.");

        return ProviderOutDto.FromEntity(provider);
    }

    public async Task<ProviderOutDto> UpdateProviderAsync(Guid id, ProviderInpDto input)
    {
        if (input.WorkStartTime is null || input.WorkEndTime is null)
            throw new DomainException("Os horários de início e término do expediente são obrigatórios.");

        var provider = await repository.GetProviderByIdAsync(id);
        if (provider is null)
            throw new NotFoundException($"Prestador de serviço de id '{id}' não encontrado.");

        provider.UpdateDetails(
            input.Name,
            new Cpf(input.Cpf),
            new Email(input.Email),
            input.CalendarId,
            input.WorkStartTime.Value,
            input.WorkEndTime.Value,
            input.TimeZoneId
        );

        await repository.UpdateProviderAsync(provider);
        return ProviderOutDto.FromEntity(provider);
    }
    
    public async Task<ProviderOutDto> ActivateProviderAsync(Guid id)
    {
        var provider = await repository.GetProviderByIdAsync(id);
        if (provider is null)
        {
            throw new NotFoundException($"Prestador de serviço de id '{id}' não encontrado.");
        }

        provider.ActiveAccount();
        await repository.UpdateProviderAsync(provider);

        return ProviderOutDto.FromEntity(provider);
    }

    public async Task<ProviderOutDto> InactivateProviderAsync(Guid id)
    {
        var provider = await repository.GetProviderByIdAsync(id);
        if (provider is null)
        {
            throw new NotFoundException($"Prestador de serviço de id '{id}' não encontrado.");
        }

        if (!provider.IsActive)
        {
            return ProviderOutDto.FromEntity(provider);
        }

        var pending = await appointmentRepository.GetPendingScheduledByProviderAsync(
            provider.Id,
            PaginationDefaults.MaxPageSize);

        if (pending.TotalCount > 0)
        {
            string message;
            if (pending.TotalCount == 1)
            {
                message = "Não é possível inativar o prestador enquanto houver 1 agendamento pendente (Scheduled). Cancele ou conclua manualmente antes de inativar.";
            }
            else
            {
                message = $"Não é possível inativar o prestador enquanto houver {pending.TotalCount} agendamentos pendentes (Scheduled). Cancele ou conclua cada um manualmente antes de inativar.";
            }

            var details = new Dictionary<string, object?>
            {
                ["totalPending"] = pending.TotalCount,
                ["pendingAppointments"] = pending.Items
            };

            throw new ConflictException(message, details);
        }

        provider.InactiveAccount();
        await repository.UpdateProviderAsync(provider);

        return ProviderOutDto.FromEntity(provider);
    }

    public async Task<List<ProviderSummaryOutDto>> ListProvidersAsync(int? limit)
    {
        var normalizedLimit = PaginationDefaults.NormalizePageSize(limit);
        return await repository.ListProvidersAsync(normalizedLimit);
    }

    public async Task<PagedResult<ProviderSummaryOutDto>> SearchProvidersAsync(ProviderFilter filter)
    {
        var safeFilter = filter with
        {
            Name = DataNormalizer.NormalizeTextForSearch(filter.Name),
            Cpf = DataNormalizer.NormalizeDigitsOrNull(filter.Cpf),
            Email = DataNormalizer.NormalizeEmailOrNull(filter.Email),
            Page = PaginationDefaults.NormalizePage(filter.Page),
            PageSize = PaginationDefaults.NormalizePageSize(filter.PageSize)
        };

        return await repository.SearchProvidersAsync(safeFilter);
    }

    public async Task DeleteProviderAsync(Guid id)
    {
        var provider = await repository.GetProviderByIdAsync(id);
        if (provider is null)
            throw new NotFoundException($"Prestador de serviço de id '{id}' não encontrado.");

        await repository.DeleteProviderAsync(provider);
    }
}
