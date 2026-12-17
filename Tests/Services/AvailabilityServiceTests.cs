using AgendamentosAPI.Domain.Exceptions;
using AgendamentosAPI.Domain.Ports.ServicePorts;
using AgendamentosAPI.Domain.Services;
using AgendamentosAPI.Dtos.Appointments;
using Microsoft.Extensions.Time.Testing;
using Tests.Fakes;
using FakeCalendarIntegrationService = AgendamentosAPI.Tests.Fakes.FakeCalendarIntegrationService;
using FakeCustomerRepository = AgendamentosAPI.Tests.Fakes.FakeCustomerRepository;
using FakeProviderRepository = AgendamentosAPI.Tests.Fakes.FakeProviderRepository;

namespace AgendamentosAPI.Tests.Services;

public class AvailabilityServiceTests
{
    private readonly FakeProviderRepository _providerRepo;
    private readonly FakeCustomerRepository _customerRepo;
    private readonly FakeAppointmentRepository _appointmentRepo;
    private readonly FakeCalendarIntegrationService _calendarService;
    private readonly FakeTimeProvider _clock;
    private readonly AppointmentService _service;

    public AvailabilityServiceTests()
    {
        _providerRepo = new FakeProviderRepository();
        _customerRepo = new FakeCustomerRepository();
        _appointmentRepo = new FakeAppointmentRepository();
        _calendarService = new FakeCalendarIntegrationService();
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
    public async Task GetFreePeriodsSlotsAsync_DataInicioMaiorQueFim_DeveLancarDomainException()
    {
        async Task ActAsync()
        {
            await _service.GetFreePeriodsSlotsAsync(
                Guid.NewGuid(),
                new DateOnly(2026, 12, 25),
                new DateOnly(2026, 12, 24),
                TimeSpan.FromMinutes(30)
            );
        }

        await Assert.ThrowsAsync<DomainException>(ActAsync);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(12)]
    [InlineData(95)]
    public async Task GetFreePeriodsSlotsAsync_DuracaoInvalida_DeveLancarDomainException(int durationMinutes)
    {
        async Task ActAsync()
        {
            await _service.GetFreePeriodsSlotsAsync(
                Guid.NewGuid(),
                new DateOnly(2026, 12, 22),
                new DateOnly(2026, 12, 22),
                TimeSpan.FromMinutes(durationMinutes)
            );
        }

        await Assert.ThrowsAsync<DomainException>(ActAsync);
    }

    [Fact]
    public async Task GetFreePeriodsSlotsAsync_DataAnteriorAoDiaDoPrestador_DeveLancarDomainException()
    {
        var provider = TestFixtures.CreateProvider();
        _providerRepo.Items.Add(provider);

        async Task ActAsync()
        {
            await _service.GetFreePeriodsSlotsAsync(
                provider.Id,
                new DateOnly(2026, 12, 20),
                new DateOnly(2026, 12, 22),
                TimeSpan.FromMinutes(30)
            );
        }

        await Assert.ThrowsAsync<DomainException>(ActAsync);
    }

    [Fact]
    public async Task GetFreePeriodsSlotsAsync_ViradaDeFuso_NaoDeveRejeitarDiaAtualLocalDoPrestador()
    {
        // 2026-12-22T01:30Z ainda é 2026-12-21 22:30 em America/Sao_Paulo (-03:00)
        _clock.SetUtcNow(new DateTimeOffset(2026, 12, 22, 1, 30, 0, TimeSpan.Zero));
        var provider = TestFixtures.CreateProvider(shiftStart: new TimeOnly(22, 0), shiftEnd: new TimeOnly(2, 0));
        _providerRepo.Items.Add(provider);

        var result = await _service.GetFreePeriodsSlotsAsync(
            provider.Id,
            new DateOnly(2026, 12, 21),
            new DateOnly(2026, 12, 21),
            TimeSpan.FromMinutes(30)
        );

        Assert.Single(result.Days);
    }

    [Theory]
    [InlineData(17, 2, 0, 17, 5)]
    [InlineData(17, 2, 1, 17, 5)]
    [InlineData(17, 5, 0, 17, 5)]
    public async Task GetFreePeriodsSlotsAsync_RN0048_DeveArredondarDiaVigenteParaProximoMultiploDeCinco(
        int nowHourUtc,
        int nowMinuteUtc,
        int nowSecondUtc,
        int expectedHourUtc,
        int expectedMinuteUtc)
    {
        _clock.SetUtcNow(new DateTimeOffset(2026, 12, 21, nowHourUtc, nowMinuteUtc, nowSecondUtc, TimeSpan.Zero));
        var provider = TestFixtures.CreateProvider();
        _providerRepo.Items.Add(provider);

        var result = await _service.GetFreePeriodsSlotsAsync(
            provider.Id,
            new DateOnly(2026, 12, 21),
            new DateOnly(2026, 12, 21),
            TimeSpan.FromMinutes(30)
        );

        var day = Assert.Single(result.Days);
        var period = Assert.Single(day.TimePeriods);
        Assert.Equal(new DateTimeOffset(2026, 12, 21, expectedHourUtc, expectedMinuteUtc, 0, TimeSpan.Zero), period.Start);
        Assert.Equal(new DateTimeOffset(2026, 12, 21, 21, 0, 0, TimeSpan.Zero), period.End);
        Assert.Equal(TimeSpan.Zero, period.Start.Offset);
    }

    [Fact]
    public async Task GetFreePeriodsSlotsAsync_RN0048_TempoRestanteMenorQueDuracao_DescartaDia()
    {
        // 20:40Z = 17:40 em -03:00; restam apenas 20 min até 18:00
        _clock.SetUtcNow(new DateTimeOffset(2026, 12, 21, 20, 40, 0, TimeSpan.Zero));
        var provider = TestFixtures.CreateProvider();
        _providerRepo.Items.Add(provider);

        var result = await _service.GetFreePeriodsSlotsAsync(
            provider.Id,
            new DateOnly(2026, 12, 21),
            new DateOnly(2026, 12, 21),
            TimeSpan.FromMinutes(30)
        );

        Assert.Empty(result.Days);
    }

    [Fact]
    public async Task GetFreePeriodsSlotsAsync_RNF0043_RNF0046_DeveLimitarBuscaA42DiasInclusivos()
    {
        var provider = TestFixtures.CreateProvider();
        _providerRepo.Items.Add(provider);

        var startDate = new DateOnly(2026, 12, 22);
        var endDate = new DateOnly(2027, 3, 1);

        var result = await _service.GetFreePeriodsSlotsAsync(
            provider.Id,
            startDate,
            endDate,
            TimeSpan.FromMinutes(30)
        );

        var daysList = new List<DailyFreeTime>(result.Days);
        Assert.Equal(42, daysList.Count);
        Assert.Equal(startDate, daysList[0].Date);
        Assert.Equal(startDate.AddDays(41), daysList[daysList.Count - 1].Date);
    }

    [Fact]
    public async Task GetFreePeriodsSlotsAsync_RN0025_RN0051_MesclaSobreposicoesEAdjacencias()
    {
        var provider = TestFixtures.CreateProvider(calendarId: "agenda@teste.com");
        var customer = TestFixtures.CreateCustomer();
        _providerRepo.Items.Add(provider);

        _appointmentRepo.Items.Add(TestFixtures.CreateAppointment(
            provider.Id,
            customer.Id,
            new DateTimeOffset(2026, 12, 22, 13, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 22, 14, 0, 0, TimeSpan.Zero),
            utcNow: TestFixtures.BaseNowUtc
        ));

        _calendarService.BusyPeriodsToReturn.Add(new TimePeriod(
            new DateTimeOffset(2026, 12, 22, 13, 30, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 22, 14, 30, 0, TimeSpan.Zero)
        ));
        _calendarService.BusyPeriodsToReturn.Add(new TimePeriod(
            new DateTimeOffset(2026, 12, 22, 14, 30, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 22, 15, 0, 0, TimeSpan.Zero)
        ));

        _calendarService.BusyPeriodsToReturn.Add(new TimePeriod(
            new DateTimeOffset(2026, 12, 22, 15, 20, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 22, 16, 0, 0, TimeSpan.Zero)
        ));

        var result = await _service.GetFreePeriodsSlotsAsync(
            provider.Id,
            new DateOnly(2026, 12, 22),
            new DateOnly(2026, 12, 22),
            TimeSpan.FromMinutes(30)
        );

        var day = Assert.Single(result.Days);
        var periodsList = new List<TimePeriod>(day.TimePeriods);
        Assert.Equal(2, periodsList.Count);
        Assert.Equal(new DateTimeOffset(2026, 12, 22, 11, 0, 0, TimeSpan.Zero), periodsList[0].Start);
        Assert.Equal(new DateTimeOffset(2026, 12, 22, 13, 0, 0, TimeSpan.Zero), periodsList[0].End);
        Assert.Equal(new DateTimeOffset(2026, 12, 22, 16, 0, 0, TimeSpan.Zero), periodsList[1].Start);
        Assert.Equal(new DateTimeOffset(2026, 12, 22, 21, 0, 0, TimeSpan.Zero), periodsList[1].End);
    }

    [Fact]
    public async Task GetFreePeriodsSlotsAsync_RN0039_TurnoNoturno_CalculaAlemDaMeiaNoite()
    {
        var provider = TestFixtures.CreateProvider(shiftStart: new TimeOnly(22, 0), shiftEnd: new TimeOnly(2, 0));
        var customer = TestFixtures.CreateCustomer();
        _providerRepo.Items.Add(provider);

        _appointmentRepo.Items.Add(TestFixtures.CreateAppointment(
            provider.Id,
            customer.Id,
            new DateTimeOffset(2026, 12, 23, 2, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 23, 3, 0, 0, TimeSpan.Zero),
            utcNow: TestFixtures.BaseNowUtc
        ));

        var result = await _service.GetFreePeriodsSlotsAsync(
            provider.Id,
            new DateOnly(2026, 12, 22),
            new DateOnly(2026, 12, 22),
            TimeSpan.FromMinutes(30)
        );

        var day = Assert.Single(result.Days);
        var periodsList = new List<TimePeriod>(day.TimePeriods);
        Assert.Equal(2, periodsList.Count);
        Assert.Equal(new DateTimeOffset(2026, 12, 23, 1, 0, 0, TimeSpan.Zero), periodsList[0].Start);
        Assert.Equal(new DateTimeOffset(2026, 12, 23, 2, 0, 0, TimeSpan.Zero), periodsList[0].End);
        Assert.Equal(new DateTimeOffset(2026, 12, 23, 3, 0, 0, TimeSpan.Zero), periodsList[1].Start);
        Assert.Equal(new DateTimeOffset(2026, 12, 23, 5, 0, 0, TimeSpan.Zero), periodsList[1].End);
    }

    [Fact]
    public async Task GetBusyPeriodsSlotsAsync_RF0055_RecortaEventosLongosEMantemDatasPassadas()
    {
        var provider = TestFixtures.CreateProvider(calendarId: "agenda@teste.com");
        _providerRepo.Items.Add(provider);

        _calendarService.BusyPeriodsToReturn.Add(new TimePeriod(
            new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 20, 23, 0, 0, TimeSpan.Zero)
        ));

        _calendarService.BusyPeriodsToReturn.Add(new TimePeriod(
            new DateTimeOffset(2026, 12, 21, 5, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 21, 7, 0, 0, TimeSpan.Zero)
        ));

        var result = await _service.GetBusyPeriodsSlotsAsync(
            provider.Id,
            new DateOnly(2026, 12, 20),
            new DateOnly(2026, 12, 21)
        );

        var day = Assert.Single(result.BusyDays);
        Assert.Equal(new DateOnly(2026, 12, 20), day.Date);

        var period = Assert.Single(day.TimePeriods);
        Assert.Equal(new DateTimeOffset(2026, 12, 20, 11, 0, 0, TimeSpan.Zero), period.Start);
        Assert.Equal(new DateTimeOffset(2026, 12, 20, 21, 0, 0, TimeSpan.Zero), period.End);
    }

    [Fact]
    public async Task GetBusyPeriodsSlotsAsync_RN0025_SemAgendaExterna_NaoChamaCalendar()
    {
        var provider = TestFixtures.CreateProvider(calendarId: null);
        _providerRepo.Items.Add(provider);

        var result = await _service.GetBusyPeriodsSlotsAsync(
            provider.Id,
            new DateOnly(2026, 12, 22),
            new DateOnly(2026, 12, 25)
        );

        Assert.Empty(result.BusyDays);
        Assert.Equal(0, _calendarService.GetBusyCalls);
    }

    [Fact]
    public async Task GetBusyPeriodsSlotsAsync_DataInicioMaiorQueFim_DeveLancarDomainException()
    {
        async Task ActAsync()
        {
            await _service.GetBusyPeriodsSlotsAsync(
                Guid.NewGuid(),
                new DateOnly(2026, 12, 25),
                new DateOnly(2026, 12, 24)
            );
        }

        await Assert.ThrowsAsync<DomainException>(ActAsync);
    }
}
