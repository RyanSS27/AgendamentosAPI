using AgendamentosAPI.Dtos.ServiceProvider;

namespace AgendamentosAPI.Domain.Ports.ServicePorts;

public interface IProviderService
{
    // CRUD
    Task <ProviderOutDto>  AddProviderAsync(ProviderInpDto providerInp);
    Task<ProviderOutDto> GetProviderByIdAsync(Guid id);
    Task<ProviderOutDto> UpdateProviderAsync(Guid id, ProviderInpDto providerInp);
    Task<List<ProviderSummaryOutDto>> ListProvidersAsync(int? limit);
    Task<ProviderOutDto> ActivateProviderAsync(Guid id);
    Task<ProviderOutDto> InactivateProviderAsync(Guid id);
    
    // Apenas para testes:
    Task DeleteProviderAsync(Guid id);
}