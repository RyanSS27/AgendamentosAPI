using AgendamentosAPI.Adapters.Controllers.Requests;
using AgendamentosAPI.Domain.Ports.ServicePorts;
using AgendamentosAPI.Dtos.Appointments;
using AgendamentosAPI.Dtos.Customer;
using AgendamentosAPI.Dtos.Customer.Filters;
using Microsoft.AspNetCore.Mvc;

namespace AgendamentosAPI.Adapters.Controllers;

[ApiController]
[Route("api/customers")]
public class CustomerController(ICustomerService customerService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> AddCustomer(CustomerInputDto input)
    {
        var customer = await customerService.AddCustomerAsync(input);
        return CreatedAtAction(nameof(GetCustomerById), new { id = customer.Id }, customer);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetCustomerById(Guid id)
    {
        return Ok(await customerService.GetCustomerByIdAsync(id));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateCustomer(Guid id, CustomerInputDto input)
    {
        return Ok(await customerService.UpdateCustomerAsync(id, input));
    }
    
    [HttpPatch("{id:guid}/activate")]
    public async Task<ActionResult<CustomerOutDto>> ActivateCustomer(Guid id)
    {
        var updatedCustomer = await customerService.ActivateCustomerAsync(id);
        return Ok(updatedCustomer);
    }

    [HttpPatch("{id:guid}/inactivate")]
    public async Task<ActionResult<CustomerOutDto>> InactivateCustomer(Guid id)
    {
        var updatedCustomer = await customerService.InactivateCustomerAsync(id);
        return Ok(updatedCustomer);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteCustomer(Guid id)
    {
        await customerService.DeleteCustomerAsync(id);
        return NoContent();
    }
    
    [HttpGet("search")]
    public async Task<ActionResult<PagedResult<CustomerSummaryOutDto>>> SearchCustomers(
        [FromQuery] SearchCustomersRequest request)
    {
        var filter = new CustomerFilter
        {
            Name = request.Name,
            Cpf = request.Cpf,
            PhoneNumber = request.PhoneNumber,
            IsActive = request.IsActive,
            Page = request.Page,
            PageSize = request.PageSize
        };

        var result = await customerService.SearchCustomersAsync(filter);
        return Ok(result);
    }

    [HttpGet("list/{limit:int?}")]
    public async Task<IActionResult> ListCustomers(int? limit)
    {
        return Ok(await customerService.ListCustomersAsync(limit));
    }
}