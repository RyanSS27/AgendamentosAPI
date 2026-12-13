using AgendamentosAPI.Domain.Entities;
using AgendamentosAPI.Dtos;
using AgendamentosAPI.Dtos.ServiceProvider;

namespace AgendamentosAPI.Domain.Ports;

public interface IProviderRepository
{
    Task AddProviderAsync(Provider provider);
    Task<Provider?> GetProviderByIdAsync(Guid id);
    Task UpdateProviderAsync(Provider provider);
    Task<List<ProviderSummaryOutDto>> ListProvidersAsync(int limit);
    
    // Apenas para testes:
    Task DeleteProviderAsync(Provider provider);
}