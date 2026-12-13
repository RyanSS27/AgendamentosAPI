using AgendamentosAPI.Domain.Entities;
using AgendamentosAPI.Domain.Entities.ValueObjects;
using AgendamentosAPI.Domain.Exceptions;
using AgendamentosAPI.Domain.Ports;
using AgendamentosAPI.Domain.Ports.ServicePorts;
using AgendamentosAPI.Dtos.ServiceProvider;

namespace AgendamentosAPI.Domain.Services;
public class ProviderService(IProviderRepository repository) : IProviderService
{
    private readonly int _limitPerRequest = 25;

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

    public async Task<List<ProviderSummaryOutDto>> ListProvidersAsync(int? limit)
    {
        if (limit is null || limit <= 0)
            return [];

        if (limit > 25)
            limit = _limitPerRequest;

        return await repository.ListProvidersAsync(limit.Value);
    }

    public async Task DeleteProviderAsync(Guid id)
    {
        var provider = await repository.GetProviderByIdAsync(id);
        if (provider is null)
            throw new NotFoundException($"Prestador de serviço de id '{id}' não encontrado.");

        await repository.DeleteProviderAsync(provider);
    }
}