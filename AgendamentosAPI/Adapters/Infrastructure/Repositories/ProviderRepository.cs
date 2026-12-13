using AgendamentosAPI.Domain.Entities;
using AgendamentosAPI.Domain.Ports;
using AgendamentosAPI.Dtos.ServiceProvider;
using Microsoft.EntityFrameworkCore;

namespace AgendamentosAPI.Adapters.Infrastructure.Repositories;

public class ProviderRepository(ApplicationDbContext context) : IProviderRepository
{
    public async Task AddProviderAsync(Provider provider)
    {
        await context.ServiceProviders.AddAsync(provider);
        await context.SaveChangesAsync();
    }

    public async Task<Provider?> GetProviderByIdAsync(Guid id)
    {
        return  await context.ServiceProviders.FindAsync(id);
    }

    public async Task UpdateProviderAsync(Provider provider)
    {
        context.ServiceProviders.Update(provider);
        await context.SaveChangesAsync();
    }

    public async Task<List<ProviderSummaryOutDto>> ListProvidersAsync(int limit)
    {
        return await context.ServiceProviders
            .AsNoTracking()
            .OrderByDescending(p => p.IsActive)
            .ThenBy(p => p.Name)
            .Select(p => new ProviderSummaryOutDto(p.Id, p.Name, p.IsActive))
            .Take(limit)
            .ToListAsync();
    }

    public async Task DeleteProviderAsync(Provider provider)
    {
        context.ServiceProviders.Remove(provider);
        await context.SaveChangesAsync();
    }
}