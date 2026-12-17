using AgendamentosAPI.Domain.Entities;
using AgendamentosAPI.Dtos;
using AgendamentosAPI.Dtos.Appointments;
using AgendamentosAPI.Dtos.Customer;
using AgendamentosAPI.Dtos.Customer.Filters;

namespace AgendamentosAPI.Domain.Ports;

public interface ICustomerRepository
{
    Task AddCustomerAsync(Customer customer);
    Task<Customer?> GetCustomerByIdAsync(Guid id);
    Task UpdateCustomerAsync(Customer customer);
    Task<List<CustomerSummaryOutDto>> ListCustomersAsync(int limit);
    Task<PagedResult<CustomerSummaryOutDto>> SearchCustomersAsync(CustomerFilter filter);
    
    // Apenas para testes:
    Task DeleteCustomerAsync(Customer customer);
}