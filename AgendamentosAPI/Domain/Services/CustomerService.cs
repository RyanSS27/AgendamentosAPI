using AgendamentosAPI.Domain.Entities;
using AgendamentosAPI.Domain.Entities.ValueObjects;
using AgendamentosAPI.Domain.Exceptions;
using AgendamentosAPI.Domain.Helpers;
using AgendamentosAPI.Domain.Ports;
using AgendamentosAPI.Domain.Ports.ServicePorts;
using AgendamentosAPI.Dtos.Customer;

namespace AgendamentosAPI.Domain.Services;

public class CustomerService(ICustomerRepository repository) : ICustomerService
{
    public async Task<CustomerOutDto> AddCustomerAsync(CustomerInputDto input)
    {
        var customer = new Customer(
            input.Name,
            new Cpf(input.Cpf),
            input.PhoneNumbers
        );

        await repository.AddCustomerAsync(customer);
        return CustomerOutDto.FromEntity(customer);
    }

    public async Task<CustomerOutDto> GetCustomerByIdAsync(Guid id)
    {
        var customer = await repository.GetCustomerByIdAsync(id);
        if (customer is null)
            throw new NotFoundException($"Cliente de id '{id}' não encontrado.");

        return CustomerOutDto.FromEntity(customer);
    }

    public async Task<CustomerOutDto> UpdateCustomerAsync(Guid id, CustomerInputDto input)
    {
        var customer = await repository.GetCustomerByIdAsync(id);
        if (customer is null)
            throw new NotFoundException($"Cliente de id '{id}' não encontrado.");

        customer.UpdateDetails(input.Name, new Cpf(input.Cpf), input.PhoneNumbers);
        await repository.UpdateCustomerAsync(customer);

        return CustomerOutDto.FromEntity(customer);
    }

    public async Task<List<CustomerSummaryOutDto>> ListCustomersAsync(int? limit)
    {
        var normalizedLimit = PaginationDefaults.NormalizePageSize(limit);
        return await repository.ListCustomersAsync(normalizedLimit);
    }

    public async Task DeleteCustomerAsync(Guid id)
    {
        var customer = await repository.GetCustomerByIdAsync(id);
        if (customer is null)
            throw new NotFoundException($"Cliente de id '{id}' não encontrado.");

        await repository.DeleteCustomerAsync(customer);
    }
}