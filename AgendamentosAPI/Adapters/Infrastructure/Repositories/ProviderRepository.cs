using AgendamentosAPI.Domain.Ports;
using AgendamentosAPI.Dtos.ServiceProvider;
using Microsoft.EntityFrameworkCore;
using ServiceProvider = AgendamentosAPI.Domain.Entities.ServiceProvider;

namespace AgendamentosAPI.Adapters.Infrastructure.Repositories;

public class ProviderRepository(ApplicationDbContext context) : IServiceProviderRepository
{
    public async Task AddProviderAsync(ServiceProvider serviceProvider)
    {
        await context.ServiceProviders.AddAsync(serviceProvider);
        await context.SaveChangesAsync();
    }

    public async Task<ServiceProvider?> GetProviderByIdAsync(Guid id)
    {
        return  await context.ServiceProviders.FindAsync(id);
    }

    public async Task UpdateProviderAsync(ServiceProvider serviceProvider)
    {
        context.ServiceProviders.Update(serviceProvider);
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

    public async Task DeleteProviderAsync(ServiceProvider serviceProvider)
    {
        context.ServiceProviders.Remove(serviceProvider);
        await context.SaveChangesAsync();
    }
}