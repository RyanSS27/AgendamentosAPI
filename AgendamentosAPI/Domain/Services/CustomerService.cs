using AgendamentosAPI.Domain.Entities;
using AgendamentosAPI.Domain.Entities.ValueObjects;
using AgendamentosAPI.Domain.Exceptions;
using AgendamentosAPI.Domain.Helpers;
using AgendamentosAPI.Domain.Ports;
using AgendamentosAPI.Domain.Ports.RepositoryPorts;
using AgendamentosAPI.Domain.Ports.ServicePorts;
using AgendamentosAPI.Dtos.Appointments;
using AgendamentosAPI.Dtos.Customer;
using AgendamentosAPI.Dtos.Customer.Filters;

namespace AgendamentosAPI.Domain.Services;

public class CustomerService(
    ICustomerRepository repository,
    IAppointmentRepository appointmentRepository) : ICustomerService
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
    
    public async Task<CustomerOutDto> ActivateCustomerAsync(Guid id)
    {
        var customer = await repository.GetCustomerByIdAsync(id);
        if (customer is null)
        {
            throw new NotFoundException($"Cliente de id '{id}' não encontrado.");
        }

        customer.ActiveAccount();
        await repository.UpdateCustomerAsync(customer);

        return CustomerOutDto.FromEntity(customer);
    }

    public async Task<CustomerOutDto> InactivateCustomerAsync(Guid id)
    {
        var customer = await repository.GetCustomerByIdAsync(id);
        if (customer is null)
        {
            throw new NotFoundException($"Cliente de id '{id}' não encontrado.");
        }

        if (!customer.IsActive)
        {
            return CustomerOutDto.FromEntity(customer);
        }

        var pending = await appointmentRepository.GetPendingScheduledByCustomerAsync(
            customer.Id,
            PaginationDefaults.MaxPageSize);

        if (pending.TotalCount > 0)
        {
            string message;
            if (pending.TotalCount == 1)
            {
                message = "Não é possível inativar o cliente enquanto houver 1 agendamento pendente (Scheduled). Cancele ou conclua manualmente antes de inativar.";
            }
            else
            {
                message = $"Não é possível inativar o cliente enquanto houver {pending.TotalCount} agendamentos pendentes (Scheduled). Cancele ou conclua cada um manualmente antes de inativar.";
            }

            var details = new Dictionary<string, object?>
            {
                ["totalPending"] = pending.TotalCount,
                ["pendingAppointments"] = pending.Items
            };

            throw new ConflictException(message, details);
        }

        customer.InactiveAccount();
        await repository.UpdateCustomerAsync(customer);

        return CustomerOutDto.FromEntity(customer);
    }

    public async Task<List<CustomerSummaryOutDto>> ListCustomersAsync(int? limit)
    {
        var normalizedLimit = PaginationDefaults.NormalizePageSize(limit);
        return await repository.ListCustomersAsync(normalizedLimit);
    }

    public async Task<PagedResult<CustomerSummaryOutDto>> SearchCustomersAsync(CustomerFilter filter)
    {
        var safeFilter = filter with
        {
            Name = DataNormalizer.NormalizeTextForSearch(filter.Name),
            Cpf = DataNormalizer.NormalizeDigitsOrNull(filter.Cpf),
            PhoneNumber = DataNormalizer.NormalizeDigitsOrNull(filter.PhoneNumber),
            Page = PaginationDefaults.NormalizePage(filter.Page),
            PageSize = PaginationDefaults.NormalizePageSize(filter.PageSize)
        };

        return await repository.SearchCustomersAsync(safeFilter);
    }

    public async Task DeleteCustomerAsync(Guid id)
    {
        var customer = await repository.GetCustomerByIdAsync(id);
        if (customer is null)
            throw new NotFoundException($"Cliente de id '{id}' não encontrado.");

        await repository.DeleteCustomerAsync(customer);
    }
}
