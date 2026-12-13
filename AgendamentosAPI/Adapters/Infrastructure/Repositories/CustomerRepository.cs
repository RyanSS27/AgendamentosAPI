using AgendamentosAPI.Domain.Entities;
using AgendamentosAPI.Domain.Ports;
using AgendamentosAPI.Dtos;
using AgendamentosAPI.Dtos.Customer;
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

    public async Task DeleteCustomerAsync(Customer customer)
    {
        context.Customers.Remove(customer);
        await context.SaveChangesAsync();
    }
}