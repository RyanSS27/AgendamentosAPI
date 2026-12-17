using AgendamentosAPI.Dtos.Appointments;
using AgendamentosAPI.Dtos.ServiceProvider;
using AgendamentosAPI.Dtos.ServiceProvider.Filters;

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
    Task<PagedResult<ProviderSummaryOutDto>> SearchProvidersAsync(ProviderFilter filter);

    
    // Apenas para testes:
    Task DeleteProviderAsync(Guid id);
}