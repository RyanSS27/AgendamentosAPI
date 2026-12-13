using AgendamentosAPI.Domain.Exceptions;
using AgendamentosAPI.Domain.Ports;
using AgendamentosAPI.Domain.Ports.ServicePorts;
using AgendamentosAPI.Dtos.ServiceProvider;
using ServiceProvider = AgendamentosAPI.Domain.Entities.ServiceProvider;

namespace AgendamentosAPI.Domain.Services;

public class ProviderService(IServiceProviderRepository repository) : IProviderService
{
    private readonly int _limitPerRequest = 25;

    public async Task<ProviderOutDto> AddProviderAsync(ProviderInputDto input)
    {
        var provider = new ServiceProvider(
            input.Name,
            input.Cpf,
            input.Email,
            input.WorkStartTime!.Value,
            input.WorkEndTime!.Value,
            input.CalendarId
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

    public async Task<ProviderOutDto> UpdateProviderAsync(Guid id, ProviderInputDto input)
    {
        var provider = await repository.GetProviderByIdAsync(id);
        if (provider is null)
            throw new NotFoundException($"Prestador de serviço de id '{id}' não encontrado.");

        provider.UpdateDetails(
            input.Name,
            input.Cpf,
            input.Email,
            input.CalendarId,
            input.WorkStartTime!.Value,
            input.WorkEndTime!.Value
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