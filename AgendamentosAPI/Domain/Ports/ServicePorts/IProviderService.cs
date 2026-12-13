using AgendamentosAPI.Dtos.ServiceProvider;

namespace AgendamentosAPI.Domain.Ports.ServicePorts;

public interface IProviderService
{
    // CRUD
    Task <ProviderOutDto>  AddProviderAsync(ProviderInputDto providerInput);
    Task<ProviderOutDto> GetProviderByIdAsync(Guid id);
    Task<ProviderOutDto> UpdateProviderAsync(Guid id, ProviderInputDto providerInput);
    Task<List<ProviderSummaryOutDto>> ListProvidersAsync(int? limit);
    
    // Apenas para testes:
    Task DeleteProviderAsync(Guid id);
}