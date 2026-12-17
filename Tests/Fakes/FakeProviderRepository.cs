using AgendamentosAPI.Domain.Entities;
using AgendamentosAPI.Domain.Ports;

using AgendamentosAPI.Dtos.Appointments;
using AgendamentosAPI.Dtos.ServiceProvider;
using AgendamentosAPI.Dtos.ServiceProvider.Filters;

namespace AgendamentosAPI.Tests.Fakes;

internal sealed class FakeProviderRepository : IProviderRepository
{
    public List<Provider> Items { get; } = new List<Provider>();
    public int UpdateCalls { get; private set; }
    public ProviderFilter? LastSearchFilter { get; private set; }

    public async Task AddProviderAsync(Provider provider)
    {
        throw new NotImplementedException();
    }

    public Task<Provider?> GetProviderByIdAsync(Guid id)
    {
        foreach (Provider item in Items)
        {
            if (item.Id == id)
            {
                return Task.FromResult<Provider?>(item);
            }
        }

        return Task.FromResult<Provider?>(null);
    }

    public Task UpdateProviderAsync(Provider provider)
    {
        UpdateCalls++;
        return Task.CompletedTask;
    }

    public async Task<List<ProviderSummaryOutDto>> ListProvidersAsync(int limit)
    {
        throw new NotImplementedException();
    }

    public Task<PagedResult<ProviderSummaryOutDto>> SearchProvidersAsync(ProviderFilter filter)
    {
        LastSearchFilter = filter;
        return Task.FromResult(new PagedResult<ProviderSummaryOutDto>(
            new List<ProviderSummaryOutDto>(),
            0,
            filter.Page,
            filter.PageSize
        ));
    }

    public async Task DeleteProviderAsync(Provider provider)
    {
        throw new NotImplementedException();
    }

    // Se IProviderRepository exigir outros métodos (Add/Delete/List), use Alt + Enter -> Implement missing members no Rider.
}
