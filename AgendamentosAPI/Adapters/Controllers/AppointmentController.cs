using AgendamentosAPI.Adapters.Controllers.Requests;
using AgendamentosAPI.Domain.Ports.ServicePorts;
using AgendamentosAPI.Dtos.Appointments;
using AgendamentosAPI.Dtos.Appointments.Filters;
using Microsoft.AspNetCore.Mvc;

namespace AgendamentosAPI.Adapters.Controllers;

[ApiController]
[Route("/appointment")]
public class AppointmentController(IAppointmentService appointmentService) : ControllerBase
{
    [HttpGet("provider/{providerId:guid}/busy-slots")]
    public async Task<ActionResult<BusySlotsResponse>> GetBusyPeriodsSlots(
        Guid providerId,
        [FromQuery] DateOnly startDate,
        [FromQuery] DateOnly endDate)
    {
        var result = await appointmentService.GetBusyPeriodsSlotsAsync(providerId, startDate, endDate);
        return Ok(result);
    }
    
    [HttpGet("provider/{providerId:Guid}/free-slots")]
    public async Task<IActionResult> GetFreePeriodsSlots(Guid providerId, DateOnly start, DateOnly end, TimeSpan duration)
    {
        return Ok(await appointmentService.GetFreePeriodsSlotsAsync(providerId, start, end, duration));
    }

    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] SearchAppointmentsRequest request)
    {
        var filter = new AppointmentFilter
        {
            ProviderId = request.ProviderId,
            CustomerId = request.CustomerId,
            Status = request.Status,
            PeriodStart = request.PeriodStart,
            PeriodEnd = request.PeriodEnd,
            Page = request.Page,
            PageSize = request.PageSize
        };

        return Ok(await appointmentService.SearchAppointmentAsync(filter));
    }

    [HttpPost]
    public async Task<IActionResult> CreateEvent(AppointmentInputDto input)
    {
        return Ok(await appointmentService.AddAppointmentAsync(input));
    }

    [HttpPut("{appointmentId:Guid}")]
    public async Task<IActionResult> UpdateEvent(Guid appointmentId, AppointmentUpdateDto input)
    {
        return Ok(await appointmentService.UpdateAppointmentAsync(appointmentId, input));
    }

    [HttpPatch("{appointmentId:Guid}/cancel")]
    public async Task<IActionResult> CancelEvent(Guid appointmentId)
    {
        await appointmentService.CancelAppointmentAsync(appointmentId);
        return NoContent();
    }
}