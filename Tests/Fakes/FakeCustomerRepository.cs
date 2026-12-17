using AgendamentosAPI.Domain.Entities;
using AgendamentosAPI.Domain.Ports;
using AgendamentosAPI.Domain.Ports.RepositoryPorts;
using AgendamentosAPI.Dtos.Appointments;
using AgendamentosAPI.Dtos.Customer;
using AgendamentosAPI.Dtos.Customer.Filters;

namespace AgendamentosAPI.Tests.Fakes;

internal sealed class FakeCustomerRepository : ICustomerRepository
{
    public List<Customer> Items { get; } = new List<Customer>();
    public int UpdateCalls { get; private set; }
    public CustomerFilter? LastSearchFilter { get; private set; }

    public async Task AddCustomerAsync(Customer customer)
    {
        throw new NotImplementedException();
    }

    public Task<Customer?> GetCustomerByIdAsync(Guid id)
    {
        foreach (Customer item in Items)
        {
            if (item.Id == id)
            {
                return Task.FromResult<Customer?>(item);
            }
        }

        return Task.FromResult<Customer?>(null);
    }

    public Task UpdateCustomerAsync(Customer customer)
    {
        UpdateCalls++;
        return Task.CompletedTask;
    }

    public async Task<List<CustomerSummaryOutDto>> ListCustomersAsync(int limit)
    {
        throw new NotImplementedException();
    }

    public Task<PagedResult<CustomerSummaryOutDto>> SearchCustomersAsync(CustomerFilter filter)
    {
        LastSearchFilter = filter;
        return Task.FromResult(new PagedResult<CustomerSummaryOutDto>(
            new List<CustomerSummaryOutDto>(),
            0,
            filter.Page,
            filter.PageSize
        ));
    }

    public async Task DeleteCustomerAsync(Customer customer)
    {
        throw new NotImplementedException();
    }

    // Se ICustomerRepository exigir outros métodos (Add/Delete/List), use Alt + Enter -> Implement missing members no Rider.
}
