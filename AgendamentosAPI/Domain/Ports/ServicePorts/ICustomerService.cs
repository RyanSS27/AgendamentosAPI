using AgendamentosAPI.Dtos.Customer;

namespace AgendamentosAPI.Domain.Ports.ServicePorts;

public interface ICustomerService
{
    Task <CustomerOutDto>  AddCustomerAsync(CustomerInputDto customerInput);
    Task<CustomerOutDto> GetCustomerByIdAsync(Guid id);
    Task<CustomerOutDto> UpdateCustomerAsync(Guid id, CustomerInputDto customerInput);
    Task<List<CustomerSummaryOutDto>> ListCustomersAsync(int? limit);
    Task<CustomerOutDto> ActivateCustomerAsync(Guid id);
    Task<CustomerOutDto> InactivateCustomerAsync(Guid id);
    
    // Apenas para testes:
    Task DeleteCustomerAsync(Guid id);
}