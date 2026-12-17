using AgendamentosAPI.Domain.Ports.ServicePorts;
using AgendamentosAPI.Dtos.ServiceProvider;
using Microsoft.AspNetCore.Mvc;

namespace AgendamentosAPI.Adapters.Controllers;

[ApiController]
[Route("api/providers")]
public class ProviderController(IProviderService providerService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> AddProvider(ProviderInpDto inp)
    {
        var provider = await providerService.AddProviderAsync(inp);
        return CreatedAtAction(nameof(GetProvider), new { id = provider.Id }, provider);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetProvider(Guid id)
    {
        return Ok(await providerService.GetProviderByIdAsync(id));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateProvider(Guid id, ProviderInpDto inp)
    {
        return Ok(await providerService.UpdateProviderAsync(id, inp));
    }
    
    [HttpPatch("{id:guid}/activate")]
    public async Task<ActionResult<ProviderOutDto>> ActivateProvider(Guid id)
    {
        var updatedProvider = await providerService.ActivateProviderAsync(id);
        return Ok(updatedProvider);
    }

    [HttpPatch("{id:guid}/inactivate")]
    public async Task<ActionResult<ProviderOutDto>> InactivateProvider(Guid id)
    {
        var updatedProvider = await providerService.InactivateProviderAsync(id);
        return Ok(updatedProvider);
    }


    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteProvider(Guid id)
    {
        await providerService.DeleteProviderAsync(id);
        return NoContent();
    }

    [HttpGet("list/{limit:int?}")]
    public async Task<IActionResult> ListProviders(int? limit)
    {
        return Ok(await providerService.ListProvidersAsync(limit));
    }
}