using AgendamentosAPI.Dtos;
using AgendamentosAPI.Dtos.ServiceProvider;
using ServiceProvider = AgendamentosAPI.Domain.Entities.ServiceProvider;
namespace AgendamentosAPI.Domain.Ports;

public interface IServiceProviderRepository
{
    Task AddProviderAsync(ServiceProvider serviceProvider);
    Task<ServiceProvider?> GetProviderByIdAsync(Guid id);
    Task UpdateProviderAsync(ServiceProvider serviceProvider);
    Task<List<ProviderSummaryOutDto>> ListProvidersAsync(int limit);
    
    // Apenas para testes:
    Task DeleteProviderAsync(ServiceProvider serviceProvider);
}