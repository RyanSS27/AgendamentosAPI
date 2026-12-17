using AgendamentosAPI.Adapters.Infrastructure.Repositories.Common;
using AgendamentosAPI.Domain.Entities;
using AgendamentosAPI.Domain.Ports;
using AgendamentosAPI.Dtos.Appointments;
using AgendamentosAPI.Dtos.ServiceProvider;
using AgendamentosAPI.Dtos.ServiceProvider.Filters;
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
            .Select(p => new ProviderSummaryOutDto(p.Id, p.Name, p.Cpf.Value, p.Email.Value, p.IsActive)) 
            .Take(limit)
            .ToListAsync();
    }
    
    public async Task<PagedResult<ProviderSummaryOutDto>> SearchProvidersAsync(ProviderFilter filter)
    {
        bool hasName = !string.IsNullOrEmpty(filter.Name);
        string namePattern = string.Empty;
        if (hasName)
        {
            namePattern = PagedQueryExecutor.BuildContainsPattern(filter.Name!);
        }

        bool hasCpf = !string.IsNullOrEmpty(filter.Cpf);
        string cpfPattern = string.Empty;
        if (hasCpf)
        {
            cpfPattern = PagedQueryExecutor.BuildContainsPattern(filter.Cpf!);
        }

        bool hasEmail = !string.IsNullOrEmpty(filter.Email);
        string emailPattern = string.Empty;
        if (hasEmail)
        {
            emailPattern = PagedQueryExecutor.BuildContainsPattern(filter.Email!);
        }

        IQueryable<Provider> query = context.ServiceProviders
            .FromSqlInterpolated($"""
                SELECT * FROM "ServiceProviders"
                WHERE ({hasName} = FALSE OR LOWER("Name") LIKE {namePattern} ESCAPE '\')
                  AND ({hasCpf} = FALSE OR "Cpf" LIKE {cpfPattern} ESCAPE '\')
                  AND ({hasEmail} = FALSE OR LOWER("Email") LIKE {emailPattern} ESCAPE '\')
                """)
            .AsNoTracking();

        if (filter.IsActive.HasValue)
        {
            bool isActive = filter.IsActive.Value;
            query = query.Where(p => p.IsActive == isActive);
        }

        if (filter.HasExternalCalendar.HasValue)
        {
            if (filter.HasExternalCalendar.Value)
            {
                query = query.Where(p => p.CalendarId != null && p.CalendarId != "");
            }
            else
            {
                query = query.Where(p => p.CalendarId == null || p.CalendarId == "");
            }
        }

        var projectedQuery = query
            .OrderByDescending(p => p.IsActive)
            .ThenBy(p => p.Name)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Cpf,
                p.Email,
                p.IsActive
            });

        var rawPage = await PagedQueryExecutor.ExecuteAsync(projectedQuery, filter);

        var items = new List<ProviderSummaryOutDto>(rawPage.Items.Count); 
        foreach (var item in rawPage.Items)
        {

            items.Add(new ProviderSummaryOutDto(
                item.Id,
                item.Name,
                item.Cpf.Value,
                item.Email.Value,
                item.IsActive
            ));
        }

        return new PagedResult<ProviderSummaryOutDto>(
            items,
            rawPage.TotalCount,
            rawPage.Page,
            rawPage.PageSize
        );
    }

    public async Task DeleteProviderAsync(Provider provider)
    {
        context.ServiceProviders.Remove(provider);
        await context.SaveChangesAsync();
    }
}