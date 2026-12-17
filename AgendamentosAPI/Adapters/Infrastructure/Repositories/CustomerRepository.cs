using AgendamentosAPI.Adapters.Infrastructure.Repositories.Common;
using AgendamentosAPI.Domain.Entities;
using AgendamentosAPI.Domain.Ports;
using AgendamentosAPI.Dtos;
using AgendamentosAPI.Dtos.Appointments;
using AgendamentosAPI.Dtos.Customer;
using AgendamentosAPI.Dtos.Customer.Filters;
using Microsoft.EntityFrameworkCore;

namespace AgendamentosAPI.Adapters.Infrastructure.Repositories;

public class CustomerRepository(ApplicationDbContext context) : ICustomerRepository
{
    public async Task AddCustomerAsync(Customer customer)
    {
        await context.Customers.AddAsync(customer);
        await context.SaveChangesAsync();
    }

    public async Task<Customer?> GetCustomerByIdAsync(Guid id)
    {
        return await context.Customers.FindAsync(id);
    }

    public async Task UpdateCustomerAsync(Customer customer)
    {
        context.Customers.Update(customer);
        await context.SaveChangesAsync();
    }

    public async Task<List<CustomerSummaryOutDto>> ListCustomersAsync(int limit)
    {
        return await context.Customers
            .AsNoTracking()
            .OrderByDescending(c => c.IsActive)
            .ThenBy(c => c.Name)
            .Select(c => new CustomerSummaryOutDto(c.Id, c.Name, c.Cpf.Value, c.IsActive))
            .Take(limit)
            .ToListAsync();
    }
    
    public async Task<PagedResult<CustomerSummaryOutDto>> SearchCustomersAsync(CustomerFilter filter)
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

        bool hasPhone = !string.IsNullOrEmpty(filter.PhoneNumber);
        string phonePattern = string.Empty;
        if (hasPhone)
        {
            phonePattern = PagedQueryExecutor.BuildContainsPattern(filter.PhoneNumber!);
        }

        IQueryable<Customer> query = context.Customers
            .FromSqlInterpolated($"""
                SELECT * FROM "Customers"
                WHERE ({hasName} = FALSE OR LOWER("Name") LIKE {namePattern} ESCAPE '\')
                  AND ({hasCpf} = FALSE OR "Cpf" LIKE {cpfPattern} ESCAPE '\')
                  AND ({hasPhone} = FALSE OR EXISTS (
                      SELECT 1 FROM unnest("PhoneNumbers") AS phone
                      WHERE phone LIKE {phonePattern} ESCAPE '\'
                  ))
                """)
            .AsNoTracking();

        if (filter.IsActive.HasValue)
        {
            bool isActive = filter.IsActive.Value;
            query = query.Where(c => c.IsActive == isActive);
        }

        var projectedQuery = query
            .OrderByDescending(c => c.IsActive)
            .ThenBy(c => c.Name)
            .Select(c => new
            {
                c.Id,
                c.Name,
                c.Cpf,
                c.IsActive
            });

        var rawPage = await PagedQueryExecutor.ExecuteAsync(projectedQuery, filter);

        var items = new List<CustomerSummaryOutDto>(rawPage.Items.Count);
        foreach (var item in rawPage.Items)
        {
            items.Add(new CustomerSummaryOutDto(
                item.Id,
                item.Name,
                item.Cpf.Value,
                item.IsActive
            ));
        }

        return new PagedResult<CustomerSummaryOutDto>(
            items,
            rawPage.TotalCount,
            rawPage.Page,
            rawPage.PageSize
        );
    }

    public async Task DeleteCustomerAsync(Customer customer)
    {
        context.Customers.Remove(customer);
        await context.SaveChangesAsync();
    }
}