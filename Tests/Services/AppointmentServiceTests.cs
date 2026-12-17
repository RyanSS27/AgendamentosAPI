using AgendamentosAPI.Domain.Entities.Enums;
using AgendamentosAPI.Domain.Exceptions;
using AgendamentosAPI.Domain.Helpers;
using AgendamentosAPI.Domain.Ports.ServicePorts;
using AgendamentosAPI.Domain.Services;
using AgendamentosAPI.Dtos.Appointments;
using AgendamentosAPI.Dtos.Appointments.Filters;
using Microsoft.Extensions.Time.Testing;
using Tests.Fakes;
using FakeCalendarIntegrationService = AgendamentosAPI.Tests.Fakes.FakeCalendarIntegrationService;
using FakeCustomerRepository = AgendamentosAPI.Tests.Fakes.FakeCustomerRepository;
using FakeProviderRepository = AgendamentosAPI.Tests.Fakes.FakeProviderRepository;

namespace AgendamentosAPI.Tests.Services;

public class AppointmentServiceTests
{
    private readonly List<string> _callLog;
    private readonly FakeProviderRepository _providerRepo;
    private readonly FakeCustomerRepository _customerRepo;
    private readonly FakeAppointmentRepository _appointmentRepo;
    private readonly FakeCalendarIntegrationService _calendarService;
    private readonly FakeTimeProvider _clock;
    private readonly AppointmentService _service;

    public AppointmentServiceTests()
    {
        _callLog = new List<string>();
        _providerRepo = new FakeProviderRepository();
        _customerRepo = new FakeCustomerRepository();
        _appointmentRepo = new FakeAppointmentRepository(_callLog);
        _calendarService = new FakeCalendarIntegrationService(_callLog);
        _clock = new FakeTimeProvider(TestFixtures.BaseNowUtc);

        _service = new AppointmentService(
            _providerRepo,
            _customerRepo,
            _appointmentRepo,
            _calendarService,
            _clock
        );
    }

    [Fact]
    public async Task AddAppointmentAsync_SemStartOuEnd_DeveLancarDomainException()
    {
        var input = TestFixtures.CreateAppointmentInput(Guid.NewGuid(), Guid.NewGuid(), null, null);

        async Task ActAsync()
        {
            await _service.AddAppointmentAsync(input);
        }

        await Assert.ThrowsAsync<DomainException>(ActAsync);
    }

    [Fact]
    public async Task AddAppointmentAsync_ClienteInexistente_DeveLancarNotFoundException()
    {
        var provider = TestFixtures.CreateProvider();
        _providerRepo.Items.Add(provider);

        var input = TestFixtures.CreateAppointmentInput(
            provider.Id,
            Guid.NewGuid(),
            TestFixtures.BaseNowUtc.AddDays(1),
            TestFixtures.BaseNowUtc.AddDays(1).AddMinutes(30)
        );

        async Task ActAsync()
        {
            await _service.AddAppointmentAsync(input);
        }

        await Assert.ThrowsAsync<NotFoundException>(ActAsync);
    }

    [Fact]
    public async Task AddAppointmentAsync_PrestadorInexistente_DeveLancarNotFoundException()
    {
        var customer = TestFixtures.CreateCustomer();
        _customerRepo.Items.Add(customer);

        var input = TestFixtures.CreateAppointmentInput(
            Guid.NewGuid(),
            customer.Id,
            TestFixtures.BaseNowUtc.AddDays(1),
            TestFixtures.BaseNowUtc.AddDays(1).AddMinutes(30)
        );

        async Task ActAsync()
        {
            await _service.AddAppointmentAsync(input);
        }

        await Assert.ThrowsAsync<NotFoundException>(ActAsync);
    }

    [Fact]
    public async Task AddAppointmentAsync_ClienteInativoComStatusScheduled_DeveLancarDomainException()
    {
        var customer = TestFixtures.CreateCustomer(isActive: false);
        var provider = TestFixtures.CreateProvider();
        _customerRepo.Items.Add(customer);
        _providerRepo.Items.Add(provider);

        var input = TestFixtures.CreateAppointmentInput(
            provider.Id,
            customer.Id,
            new DateTimeOffset(2026, 12, 22, 13, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 22, 13, 30, 0, TimeSpan.Zero)
        );

        async Task ActAsync()
        {
            await _service.AddAppointmentAsync(input);
        }

        await Assert.ThrowsAsync<DomainException>(ActAsync);
        Assert.Equal(0, _calendarService.CreateEventCalls);
    }

    [Fact]
    public async Task AddAppointmentAsync_PrestadorInativoComStatusScheduled_DeveLancarDomainException()
    {
        var customer = TestFixtures.CreateCustomer(isActive: true);
        var provider = TestFixtures.CreateProvider(isActive: false);
        _customerRepo.Items.Add(customer);
        _providerRepo.Items.Add(provider);

        var input = TestFixtures.CreateAppointmentInput(
            provider.Id,
            customer.Id,
            new DateTimeOffset(2026, 12, 22, 13, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 22, 13, 30, 0, TimeSpan.Zero)
        );

        async Task ActAsync()
        {
            await _service.AddAppointmentAsync(input);
        }

        await Assert.ThrowsAsync<DomainException>(ActAsync);
        Assert.Equal(0, _calendarService.CreateEventCalls);
    }

    [Fact]
    public async Task AddAppointmentAsync_ForaDoExpediente_DeveLancarDomainException()
    {
        var customer = TestFixtures.CreateCustomer();
        var provider = TestFixtures.CreateProvider(calendarId: "agenda@teste.com");
        _customerRepo.Items.Add(customer);
        _providerRepo.Items.Add(provider);

        var input = TestFixtures.CreateAppointmentInput(
            provider.Id,
            customer.Id,
            new DateTimeOffset(2026, 12, 22, 22, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 22, 22, 30, 0, TimeSpan.Zero)
        );

        async Task ActAsync()
        {
            await _service.AddAppointmentAsync(input);
        }

        await Assert.ThrowsAsync<DomainException>(ActAsync);
        Assert.Equal(0, _calendarService.GetBusyCalls);
        Assert.Equal(0, _calendarService.CreateEventCalls);
    }

    [Fact]
    public async Task AddAppointmentAsync_ComConflitoNoBanco_DeveBloquearSemAcionarAgendaExterna()
    {
        var customer = TestFixtures.CreateCustomer();
        var provider = TestFixtures.CreateProvider(calendarId: "agenda@teste.com");
        _customerRepo.Items.Add(customer);
        _providerRepo.Items.Add(provider);
        _appointmentRepo.NextHasConflict = true;

        var input = TestFixtures.CreateAppointmentInput(
            provider.Id,
            customer.Id,
            new DateTimeOffset(2026, 12, 22, 13, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 22, 13, 30, 0, TimeSpan.Zero)
        );

        async Task ActAsync()
        {
            await _service.AddAppointmentAsync(input);
        }

        await Assert.ThrowsAsync<DomainException>(ActAsync);
        Assert.Equal(0, _calendarService.CreateEventCalls);
        Assert.Empty(_appointmentRepo.Items);
    }

    [Fact]
    public async Task AddAppointmentAsync_ConflitoDeMesmoClienteComOutroPrestador_DeveLancarDomainException()
    {
        var customer = TestFixtures.CreateCustomer();
        var providerA = TestFixtures.CreateProvider();
        var providerB = TestFixtures.CreateProvider();
        _customerRepo.Items.Add(customer);
        _providerRepo.Items.Add(providerA);
        _providerRepo.Items.Add(providerB);

        var start = new DateTimeOffset(2026, 12, 22, 13, 0, 0, TimeSpan.Zero);
        var end = new DateTimeOffset(2026, 12, 22, 13, 30, 0, TimeSpan.Zero);
        _appointmentRepo.Items.Add(TestFixtures.CreateAppointment(providerA.Id, customer.Id, start, end, utcNow: TestFixtures.BaseNowUtc));

        var input = TestFixtures.CreateAppointmentInput(providerB.Id, customer.Id, start, end);

        async Task ActAsync()
        {
            await _service.AddAppointmentAsync(input);
        }

        await Assert.ThrowsAsync<DomainException>(ActAsync);
    }

    [Fact]
    public async Task AddAppointmentAsync_RN0025_SemAgendaExterna_DeveSalvarSemChamarCalendar()
    {
        var customer = TestFixtures.CreateCustomer();
        var provider = TestFixtures.CreateProvider(calendarId: null);
        _customerRepo.Items.Add(customer);
        _providerRepo.Items.Add(provider);

        var input = TestFixtures.CreateAppointmentInput(
            provider.Id,
            customer.Id,
            new DateTimeOffset(2026, 12, 22, 13, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 22, 13, 30, 0, TimeSpan.Zero)
        );

        var result = await _service.AddAppointmentAsync(input);

        Assert.Single(_appointmentRepo.Items);
        Assert.Null(result.ExternalEventId);
        Assert.Equal(0, _calendarService.GetBusyCalls);
        Assert.Equal(0, _calendarService.CreateEventCalls);
    }

    [Fact]
    public async Task AddAppointmentAsync_AgendaExternaOcupada_DeveBloquearSemCriarEvento()
    {
        var customer = TestFixtures.CreateCustomer();
        var provider = TestFixtures.CreateProvider(calendarId: "agenda@teste.com");
        _customerRepo.Items.Add(customer);
        _providerRepo.Items.Add(provider);

        var start = new DateTimeOffset(2026, 12, 22, 13, 0, 0, TimeSpan.Zero);
        var end = new DateTimeOffset(2026, 12, 22, 13, 30, 0, TimeSpan.Zero);
        _calendarService.BusyPeriodsToReturn.Add(new TimePeriod(start, end));

        var input = TestFixtures.CreateAppointmentInput(provider.Id, customer.Id, start, end);

        async Task ActAsync()
        {
            await _service.AddAppointmentAsync(input);
        }

        await Assert.ThrowsAsync<DomainException>(ActAsync);
        Assert.Equal(0, _calendarService.CreateEventCalls);
        Assert.Empty(_appointmentRepo.Items);
    }

    [Fact]
    public async Task AddAppointmentAsync_FalhaNoBancoAposCriarEventoExterno_DeveFazerRollbackNaAgenda()
    {
        var customer = TestFixtures.CreateCustomer();
        var provider = TestFixtures.CreateProvider(calendarId: "agenda@teste.com");
        _customerRepo.Items.Add(customer);
        _providerRepo.Items.Add(provider);
        _appointmentRepo.ThrowOnAdd = new InvalidOperationException("Falha simulada no banco");

        var input = TestFixtures.CreateAppointmentInput(
            provider.Id,
            customer.Id,
            new DateTimeOffset(2026, 12, 22, 13, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 22, 13, 30, 0, TimeSpan.Zero)
        );

        async Task ActAsync()
        {
            await _service.AddAppointmentAsync(input);
        }

        await Assert.ThrowsAsync<InvalidOperationException>(ActAsync);
        Assert.Equal(1, _calendarService.CreateEventCalls);
        Assert.Equal(1, _calendarService.CancelEventCalls);
        Assert.Equal("evt-google-123", _calendarService.LastCanceledExternalId);
    }

    [Fact]
    public async Task AddAppointmentAsync_RetroativoCompleted_ComTimeProvider_DeveCriarMesmoComCadastroInativo()
    {
        var customer = TestFixtures.CreateCustomer(isActive: false);
        var provider = TestFixtures.CreateProvider(calendarId: "agenda@teste.com", isActive: false);
        _customerRepo.Items.Add(customer);
        _providerRepo.Items.Add(provider);

        var input = TestFixtures.CreateAppointmentInput(
            provider.Id,
            customer.Id,
            TestFixtures.BaseNowUtc.AddDays(-1),
            TestFixtures.BaseNowUtc.AddDays(-1).AddMinutes(30),
            status: AppointmentStatus.Completed
        );

        var result = await _service.AddAppointmentAsync(input);

        Assert.Equal(AppointmentStatus.Completed.ToString(), result.Status);
        Assert.Equal(1, _calendarService.CreateEventCalls);
    }

    [Fact]
    public async Task AddAppointmentAsync_ComStatusCanceled_NaoDeveCriarEventoExterno()
    {
        var customer = TestFixtures.CreateCustomer();
        var provider = TestFixtures.CreateProvider(calendarId: "agenda@teste.com");
        _customerRepo.Items.Add(customer);
        _providerRepo.Items.Add(provider);

        var input = TestFixtures.CreateAppointmentInput(
            provider.Id,
            customer.Id,
            TestFixtures.BaseNowUtc.AddDays(-1),
            TestFixtures.BaseNowUtc.AddDays(-1).AddMinutes(30),
            status: AppointmentStatus.Canceled
        );

        var result = await _service.AddAppointmentAsync(input);

        Assert.Equal(AppointmentStatus.Canceled.ToString(), result.Status);
        Assert.Equal(0, _calendarService.CreateEventCalls);
    }

    [Fact]
    public async Task AddAppointmentAsync_ComRelogioCongeladoNoFuturo_BloqueiaScheduledRetroativo()
    {
        var customer = TestFixtures.CreateCustomer();
        var provider = TestFixtures.CreateProvider();
        _customerRepo.Items.Add(customer);
        _providerRepo.Items.Add(provider);

        var input = TestFixtures.CreateAppointmentInput(
            provider.Id,
            customer.Id,
            TestFixtures.BaseNowUtc.AddMinutes(-30),
            TestFixtures.BaseNowUtc,
            status: AppointmentStatus.Scheduled
        );

        async Task ActAsync()
        {
            await _service.AddAppointmentAsync(input);
        }

        await Assert.ThrowsAsync<DomainException>(ActAsync);
    }

    [Fact]
    public async Task UpdateAppointmentAsync_RF0052_RN0050_DeveSincronizarTituloEObservacoesNaAgendaExterna()
    {
        var provider = TestFixtures.CreateProvider(calendarId: "agenda@teste.com");
        var customer = TestFixtures.CreateCustomer();
        _providerRepo.Items.Add(provider);

        var appointment = TestFixtures.CreateAppointment(
            provider.Id,
            customer.Id,
            TestFixtures.BaseNowUtc.AddDays(1),
            TestFixtures.BaseNowUtc.AddDays(1).AddMinutes(30),
            "Título Antigo",
            AppointmentStatus.Scheduled,
            "Obs Antiga",
            TestFixtures.BaseNowUtc,
            "evt-999"
        );
        _appointmentRepo.Items.Add(appointment);

        var updateDto = new AppointmentUpdateDto("Título Atualizado", "Obs Atualizada");
        var result = await _service.UpdateAppointmentAsync(appointment.Id, updateDto);

        Assert.Equal("Título Atualizado", result.Title);
        Assert.Equal(1, _calendarService.UpdateEventCalls);
        Assert.Equal("Título Atualizado", _calendarService.LastUpdatedTitle);
        Assert.Equal("Obs Atualizada", _calendarService.LastUpdatedObservations);
    }

    [Fact]
    public async Task CancelAppointmentAsync_RN0035_JaCancelado_DeveRetornarSemChamarAgendaNemBanco()
    {
        var provider = TestFixtures.CreateProvider(calendarId: "agenda@teste.com");
        var customer = TestFixtures.CreateCustomer();
        _providerRepo.Items.Add(provider);

        var appointment = TestFixtures.CreateAppointment(
            provider.Id,
            customer.Id,
            TestFixtures.BaseNowUtc.AddDays(1),
            TestFixtures.BaseNowUtc.AddDays(1).AddMinutes(30),
            status: AppointmentStatus.Canceled,
            utcNow: TestFixtures.BaseNowUtc,
            externalEventId: "evt-cancel-1"
        );
        _appointmentRepo.Items.Add(appointment);

        var result = await _service.CancelAppointmentAsync(appointment.Id);

        Assert.Equal(AppointmentStatus.Canceled.ToString(), result.Status);
        Assert.Equal(0, _calendarService.CancelEventCalls);
        Assert.Empty(_callLog);
    }

    [Fact]
    public async Task CancelAppointmentAsync_RN0035_DeveExcluirNaAgendaAntesDePersistirEPreservarExternalEventId()
    {
        var provider = TestFixtures.CreateProvider(calendarId: "agenda@teste.com");
        var customer = TestFixtures.CreateCustomer();
        _providerRepo.Items.Add(provider);

        var appointment = TestFixtures.CreateAppointment(
            provider.Id,
            customer.Id,
            TestFixtures.BaseNowUtc.AddDays(1),
            TestFixtures.BaseNowUtc.AddDays(1).AddMinutes(30),
            status: AppointmentStatus.Scheduled,
            utcNow: TestFixtures.BaseNowUtc,
            externalEventId: "evt-audit-42"
        );
        _appointmentRepo.Items.Add(appointment);

        var result = await _service.CancelAppointmentAsync(appointment.Id);

        Assert.Equal(AppointmentStatus.Canceled.ToString(), result.Status);
        Assert.Equal("evt-audit-42", result.ExternalEventId);
        Assert.Equal(new List<string> { "calendar:cancel", "appointmentRepo:update" }, _callLog);
    }

    [Fact]
    public async Task CancelAppointmentAsync_FalhaNoBancoAposExcluirNaAgenda_PropagaExcecaoParaNovaTentativa()
    {
        var provider = TestFixtures.CreateProvider(calendarId: "agenda@teste.com");
        var customer = TestFixtures.CreateCustomer();
        _providerRepo.Items.Add(provider);
        _appointmentRepo.ThrowOnUpdate = new InvalidOperationException("Timeout no banco");

        var appointment = TestFixtures.CreateAppointment(
            provider.Id,
            customer.Id,
            TestFixtures.BaseNowUtc.AddDays(1),
            TestFixtures.BaseNowUtc.AddDays(1).AddMinutes(30),
            status: AppointmentStatus.Scheduled,
            utcNow: TestFixtures.BaseNowUtc,
            externalEventId: "evt-retry-7"
        );
        _appointmentRepo.Items.Add(appointment);

        async Task ActAsync()
        {
            await _service.CancelAppointmentAsync(appointment.Id);
        }

        await Assert.ThrowsAsync<InvalidOperationException>(ActAsync);
        Assert.Equal(1, _calendarService.CancelEventCalls);
    }

    [Fact]
    public async Task SearchAppointmentAsync_RNF0015_RNF0016_DeveNormalizarPaginaELimiteDeTamanho()
    {
        var filter = new AppointmentFilter
        {
            Page = 0,
            PageSize = 500
        };

        await _service.SearchAppointmentAsync(filter);

        Assert.NotNull(_appointmentRepo.LastSearchFilter);
        Assert.Equal(PaginationDefaults.DefaultPage, _appointmentRepo.LastSearchFilter!.Page);
        Assert.Equal(PaginationDefaults.MaxPageSize, _appointmentRepo.LastSearchFilter.PageSize);
    }

    [Fact]
    public async Task GetAppointmentByIdAsync_Inexistente_DeveLancarNotFoundException()
    {
        async Task ActAsync()
        {
            await _service.GetAppointmentByIdAsync(Guid.NewGuid());
        }

        await Assert.ThrowsAsync<NotFoundException>(ActAsync);
    }
}
