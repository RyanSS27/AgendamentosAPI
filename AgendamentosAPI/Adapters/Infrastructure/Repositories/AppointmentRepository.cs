using AgendamentosAPI.Domain.Entities;
using AgendamentosAPI.Domain.Entities.Enums;
using AgendamentosAPI.Domain.Helpers;
using AgendamentosAPI.Domain.Ports.RepositoryPorts;
using AgendamentosAPI.Domain.Ports.ServicePorts;
using AgendamentosAPI.Dtos.Appointments;
using AgendamentosAPI.Dtos.Appointments.Filters;
using Microsoft.EntityFrameworkCore;

namespace AgendamentosAPI.Adapters.Infrastructure.Repositories;

public class AppointmentRepository(ApplicationDbContext context) : IAppointmentRepository
{
    public async Task AddAppointmentAsync(Appointment appointment)
    {
        await context.Appointments.AddAsync(appointment);
        await context.SaveChangesAsync();
    }

    public async Task UpdateAppointmentAsync(Appointment appointment)
    {
        context.Appointments.Update(appointment);
        await context.SaveChangesAsync();
    }

    public async Task<Appointment?> GetAppointmentByIdAsync(Guid id)
    {
        return await context.Appointments.FindAsync(id);
    }

    public async Task<List<Appointment>> ListAppointmentsByProviderIdAsync(Guid id, int limit)
    {
        return await context.Appointments.
            OrderBy(a => a.CreatedAt)
            .Where(a => a.ProviderId == id)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<PagedResult<Appointment>> SearchAppointmentsAsync(AppointmentFilter filter)
    {
        // Inicia a query em modo somente leitura (sem rastreamento do ChangeTracker) e sem acionar o banco ainda
        var query = context.Appointments.AsNoTracking();

        if (filter.ProviderId.HasValue)
            query = query.Where(a => a.ProviderId == filter.ProviderId.Value);

        if (filter.CustomerId.HasValue)
            query = query.Where(a => a.CustomerId == filter.CustomerId.Value);

        if (filter.Status.HasValue)
            query = query.Where(a => a.Status == filter.Status.Value);

        if (filter.PeriodStart.HasValue)
        {
            var utcPeriodStart = filter.PeriodStart.Value.ToUniversalTime();
            query = query.Where(a => a.Start >= utcPeriodStart);
        }

        if (filter.PeriodEnd.HasValue)
        {
            var utcPeriodEnd = filter.PeriodEnd.Value.ToUniversalTime();
            query = query.Where(a => a.Start <= utcPeriodEnd);
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(a => a.Start)
            .Skip((filter.Page - 1) * filter.PageSize) // tira 1 para começar do zero
            .Take(filter.PageSize)
            .ToListAsync();

        // Aqui ela é traduzida para SQL e executada, com o ToListAsync()
        return new PagedResult<Appointment>(items, totalCount, filter.Page, filter.PageSize);
    }

    public async Task<bool> HasConflictAsync(Guid providerId, Guid customerId, DateTimeOffset start, DateTimeOffset end)
    {
        var utcStart = start.ToUniversalTime();
        var utcEnd = end.ToUniversalTime();

        return await context.Appointments
            .AnyAsync(a => 
                (a.ProviderId == providerId || a.CustomerId == customerId) &&
                a.Status == AppointmentStatus.Scheduled && 
                a.Start < utcEnd && 
                a.End > utcStart);
    }
    
    public async Task<IReadOnlyCollection<TimePeriod>> GetScheduledPeriodsAsync(
        Guid providerId,
        DateTimeOffset startUtc,
        DateTimeOffset endUtc)
    {
        var utcStart = startUtc.ToUniversalTime();
        var utcEnd = endUtc.ToUniversalTime();

        return await context.Appointments
            .AsNoTracking()
            .Where(a =>
                a.ProviderId == providerId &&
                a.Status == AppointmentStatus.Scheduled &&
                a.Start < utcEnd &&
                a.End > utcStart)
            .OrderBy(a => a.Start)
            .Select(a => new TimePeriod(a.Start.ToUniversalTime(), a.End.ToUniversalTime()))
            .ToListAsync();
    }
    
    public async Task<PagedResult<AppointmentSummaryDto>> GetPendingScheduledByCustomerAsync(
        Guid customerId,
        int limit)
    {
        var query = context.Appointments
            .AsNoTracking()
            .Where(a => a.CustomerId == customerId && a.Status == AppointmentStatus.Scheduled);

        return await GetPendingScheduledAsync(query, limit);
    }

    public async Task<PagedResult<AppointmentSummaryDto>> GetPendingScheduledByProviderAsync(
        Guid providerId,
        int limit)
    {
        var query = context.Appointments
            .AsNoTracking()
            .Where(a => a.ProviderId == providerId && a.Status == AppointmentStatus.Scheduled);

        return await GetPendingScheduledAsync(query, limit);
    }

    private static async Task<PagedResult<AppointmentSummaryDto>> GetPendingScheduledAsync(
        IQueryable<Appointment> query,
        int limit)
    {
        int normalizedLimit = PaginationDefaults.NormalizePageSize(limit);
        int totalCount = await query.CountAsync();

        if (totalCount == 0)
        {
            return new PagedResult<AppointmentSummaryDto>(
                new List<AppointmentSummaryDto>(),
                0,
                PaginationDefaults.DefaultPage,
                normalizedLimit
            );
        }

        var rawItems = await query
            .OrderBy(a => a.Start)
            .Take(normalizedLimit)
            .Select(a => new
            {
                a.Id,
                a.AppointmentTitle,
                a.Start,
                a.End,
                a.Status
            })
            .ToListAsync();

        var items = new List<AppointmentSummaryDto>(rawItems.Count);
        foreach (var item in rawItems)
        {
            items.Add(new AppointmentSummaryDto(
                item.Id,
                item.AppointmentTitle,
                item.Start.ToUniversalTime(),
                item.End.ToUniversalTime(),
                item.Status
            ));
        }

        return new PagedResult<AppointmentSummaryDto>(
            items,
            totalCount,
            PaginationDefaults.DefaultPage,
            normalizedLimit
        );
    }

    // Apenas para testes:
    public async Task DeleteAppointmentAsync(Appointment appointment)
    {
        context.Appointments.Remove(appointment);
        await context.SaveChangesAsync();
    }
}