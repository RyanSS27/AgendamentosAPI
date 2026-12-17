using AgendamentosAPI.Domain.Entities;
using AgendamentosAPI.Dtos.Appointments;
using AgendamentosAPI.Dtos.ServiceProvider;
using AgendamentosAPI.Dtos.ServiceProvider.Filters;

namespace AgendamentosAPI.Domain.Ports;

public interface IProviderRepository
{
    Task AddProviderAsync(Provider provider);
    Task<Provider?> GetProviderByIdAsync(Guid id);
    Task UpdateProviderAsync(Provider provider);
    Task<List<ProviderSummaryOutDto>> ListProvidersAsync(int limit);
    Task<PagedResult<ProviderSummaryOutDto>> SearchProvidersAsync(ProviderFilter filter);
    
    // Apenas para testes:
    Task DeleteProviderAsync(Provider provider);
}