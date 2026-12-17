using AgendamentosAPI.Domain.Entities.Enums;
using AgendamentosAPI.Domain.Exceptions;
using AgendamentosAPI.Domain.Helpers;
using AgendamentosAPI.Domain.Services;
using AgendamentosAPI.Dtos.Appointments;
using AgendamentosAPI.Dtos.Customer.Filters;
using AgendamentosAPI.Dtos.ServiceProvider.Filters;
using Tests.Fakes;
using FakeCustomerRepository = AgendamentosAPI.Tests.Fakes.FakeCustomerRepository;
using FakeProviderRepository = AgendamentosAPI.Tests.Fakes.FakeProviderRepository;

namespace AgendamentosAPI.Tests.Services;

public class CustomerAndProviderServiceTests
{
    [Fact]
    public async Task InactivateCustomerAsync_JaInativo_DeveRetornarSemAtualizarNemConsultarPendencias()
    {
        var customerRepo = new FakeCustomerRepository();
        var appointmentRepo = new FakeAppointmentRepository();
        var customer = TestFixtures.CreateCustomer(isActive: false);
        customerRepo.Items.Add(customer);

        var service = new CustomerService(customerRepo, appointmentRepo);
        var result = await service.InactivateCustomerAsync(customer.Id);

        Assert.False(result.IsActive);
        Assert.Equal(0, customerRepo.UpdateCalls);
        Assert.Equal(0, appointmentRepo.LastPendingLimit);
    }

    [Fact]
    public async Task InactivateCustomerAsync_ComUmAgendamentoPendente_DeveLancarConflictExceptionComResumo()
    {
        var customerRepo = new FakeCustomerRepository();
        var appointmentRepo = new FakeAppointmentRepository();
        var customer = TestFixtures.CreateCustomer(isActive: true);
        customerRepo.Items.Add(customer);

        var pendingAppointment = TestFixtures.CreateAppointment(
            Guid.NewGuid(),
            customer.Id,
            TestFixtures.BaseNowUtc.AddDays(1),
            TestFixtures.BaseNowUtc.AddDays(1).AddMinutes(30),
            "Retorno",
            AppointmentStatus.Scheduled,
            null,
            TestFixtures.BaseNowUtc
        );
        appointmentRepo.Items.Add(pendingAppointment);

        var service = new CustomerService(customerRepo, appointmentRepo);

        async Task ActAsync()
        {
            await service.InactivateCustomerAsync(customer.Id);
        }

        var ex = await Assert.ThrowsAsync<ConflictException>(ActAsync);
        Assert.True(customer.IsActive);
        Assert.Equal(0, customerRepo.UpdateCalls);
        Assert.Equal(1, ex.Details["totalPending"]);

        var items = Assert.IsAssignableFrom<IReadOnlyCollection<AppointmentSummaryDto>>(ex.Details["pendingAppointments"]);
        var summary = Assert.Single(items);
        Assert.Equal(pendingAppointment.Id, summary.Id);
        Assert.Equal("Retorno", summary.AppointmentTitle);
        Assert.Equal(AppointmentStatus.Scheduled, summary.Status);
    }

    [Fact]
    public async Task InactivateProviderAsync_Com30AgendamentosPendentes_DeveLimitarListaA25EManterTotal30()
    {
        var providerRepo = new FakeProviderRepository();
        var appointmentRepo = new FakeAppointmentRepository();
        var provider = TestFixtures.CreateProvider(isActive: true);
        providerRepo.Items.Add(provider);

        for (int i = 0; i < 30; i++)
        {
            DateTimeOffset start = TestFixtures.BaseNowUtc.AddDays(1).AddHours(i);
            appointmentRepo.Items.Add(TestFixtures.CreateAppointment(
                provider.Id,
                Guid.NewGuid(),
                start,
                start.AddMinutes(30),
                "Atendimento " + i,
                AppointmentStatus.Scheduled,
                null,
                TestFixtures.BaseNowUtc
            ));
        }

        var service = new ProviderService(providerRepo, appointmentRepo);

        async Task ActAsync()
        {
            await service.InactivateProviderAsync(provider.Id);
        }

        var ex = await Assert.ThrowsAsync<ConflictException>(ActAsync);
        Assert.True(provider.IsActive);
        Assert.Equal(0, providerRepo.UpdateCalls);
        Assert.Equal(PaginationDefaults.MaxPageSize, appointmentRepo.LastPendingLimit);
        Assert.Equal(30, ex.Details["totalPending"]);

        var items = Assert.IsAssignableFrom<IReadOnlyCollection<AppointmentSummaryDto>>(ex.Details["pendingAppointments"]);
        Assert.Equal(PaginationDefaults.MaxPageSize, items.Count);
    }

    [Fact]
    public async Task InactivateProviderAsync_ApenasConcluidosECancelados_DeveInativar()
    {
        var providerRepo = new FakeProviderRepository();
        var appointmentRepo = new FakeAppointmentRepository();
        var provider = TestFixtures.CreateProvider(isActive: true);
        providerRepo.Items.Add(provider);

        appointmentRepo.Items.Add(TestFixtures.CreateAppointment(
            provider.Id,
            Guid.NewGuid(),
            TestFixtures.BaseNowUtc.AddDays(-2),
            TestFixtures.BaseNowUtc.AddDays(-2).AddMinutes(30),
            status: AppointmentStatus.Completed,
            utcNow: TestFixtures.BaseNowUtc
        ));
        appointmentRepo.Items.Add(TestFixtures.CreateAppointment(
            provider.Id,
            Guid.NewGuid(),
            TestFixtures.BaseNowUtc.AddDays(1),
            TestFixtures.BaseNowUtc.AddDays(1).AddMinutes(30),
            status: AppointmentStatus.Canceled,
            utcNow: TestFixtures.BaseNowUtc
        ));

        var service = new ProviderService(providerRepo, appointmentRepo);
        var result = await service.InactivateProviderAsync(provider.Id);

        Assert.False(result.IsActive);
        Assert.Equal(1, providerRepo.UpdateCalls);
    }

    [Fact]
    public async Task SearchCustomersAsync_DeveSanitizarFiltrosParciaisEPaginacao()
    {
        var customerRepo = new FakeCustomerRepository();
        var service = new CustomerService(customerRepo, new FakeAppointmentRepository());

        var filter = new CustomerFilter
        {
            Name = "  João  ",
            Cpf = "123.45",
            PhoneNumber = "(11) 9876",
            Page = -1,
            PageSize = 100
        };

        await service.SearchCustomersAsync(filter);

        Assert.NotNull(customerRepo.LastSearchFilter);
        Assert.Equal("joão", customerRepo.LastSearchFilter!.Name);
        Assert.Equal("12345", customerRepo.LastSearchFilter.Cpf);
        Assert.Equal("119876", customerRepo.LastSearchFilter.PhoneNumber);
        Assert.Equal(1, customerRepo.LastSearchFilter.Page);
        Assert.Equal(25, customerRepo.LastSearchFilter.PageSize);
    }

    [Fact]
    public async Task SearchProvidersAsync_DeveConverterFiltrosVaziosParaNullENormalizarEmail()
    {
        var providerRepo = new FakeProviderRepository();
        var service = new ProviderService(providerRepo, new FakeAppointmentRepository());

        var filter = new ProviderFilter
        {
            Name = "   ",
            Cpf = "...",
            Email = "  RYAN@  ",
            Page = 0,
            PageSize = 0
        };

        await service.SearchProvidersAsync(filter);

        Assert.NotNull(providerRepo.LastSearchFilter);
        Assert.Null(providerRepo.LastSearchFilter!.Name);
        Assert.Null(providerRepo.LastSearchFilter.Cpf);
        Assert.Equal("ryan@", providerRepo.LastSearchFilter.Email);
        Assert.Equal(1, providerRepo.LastSearchFilter.Page);
        Assert.Equal(PaginationDefaults.DefaultPageSize, providerRepo.LastSearchFilter.PageSize);
    }
}