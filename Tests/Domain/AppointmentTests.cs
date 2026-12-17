using AgendamentosAPI.Domain.Entities;
using AgendamentosAPI.Domain.Entities.Enums;
using AgendamentosAPI.Domain.Exceptions;

namespace AgendamentosAPI.Tests.Domain;

public class AppointmentTests
{
    private static readonly DateTimeOffset NowUtc =
        new DateTimeOffset(2026, 12, 21, 14, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Construtor_ComProviderIdVazio_DeveLancarDomainException()
    {
        void Act()
        {
            new Appointment(
                Guid.Empty,
                Guid.NewGuid(),
                NowUtc.AddMinutes(30),
                NowUtc.AddMinutes(60),
                "Consulta",
                AppointmentStatus.Scheduled,
                null,
                NowUtc
            );
        }

        Assert.Throws<DomainException>(Act);
    }

    [Fact]
    public void Construtor_ComCustomerIdVazio_DeveLancarDomainException()
    {
        void Act()
        {
            new Appointment(
                Guid.NewGuid(),
                Guid.Empty,
                NowUtc.AddMinutes(30),
                NowUtc.AddMinutes(60),
                "Consulta",
                AppointmentStatus.Scheduled,
                null,
                NowUtc
            );
        }

        Assert.Throws<DomainException>(Act);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Construtor_ComTituloInvalido_DeveLancarDomainException(string? title)
    {
        void Act()
        {
            new Appointment(
                Guid.NewGuid(),
                Guid.NewGuid(),
                NowUtc.AddMinutes(30),
                NowUtc.AddMinutes(60),
                title!,
                AppointmentStatus.Scheduled,
                null,
                NowUtc
            );
        }

        Assert.Throws<DomainException>(Act);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-30)]
    public void Construtor_ComFimIgualOuAnteriorAoInicio_DeveLancarDomainException(int offsetMinutes)
    {
        DateTimeOffset start = NowUtc.AddMinutes(60);
        DateTimeOffset end = start.AddMinutes(offsetMinutes);

        void Act()
        {
            new Appointment(
                Guid.NewGuid(),
                Guid.NewGuid(),
                start,
                end,
                "Consulta",
                AppointmentStatus.Scheduled,
                null,
                NowUtc
            );
        }

        Assert.Throws<DomainException>(Act);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(9)]
    [InlineData(95)]
    [InlineData(120)]
    public void Construtor_ComDuracaoForaDosLimites_DeveLancarDomainException(int durationMinutes)
    {
        DateTimeOffset start = NowUtc.AddMinutes(30);
        DateTimeOffset end = start.AddMinutes(durationMinutes);

        void Act()
        {
            new Appointment(
                Guid.NewGuid(),
                Guid.NewGuid(),
                start,
                end,
                "Consulta",
                AppointmentStatus.Scheduled,
                null,
                NowUtc
            );
        }

        Assert.Throws<DomainException>(Act);
    }

    [Theory]
    [InlineData(12)]
    [InlineData(17)]
    [InlineData(23)]
    [InlineData(88)]
    public void Construtor_ComDuracaoNaoMultiplaDeCinco_DeveLancarDomainException(int durationMinutes)
    {
        DateTimeOffset start = NowUtc.AddMinutes(30);
        DateTimeOffset end = start.AddMinutes(durationMinutes);

        void Act()
        {
            new Appointment(
                Guid.NewGuid(),
                Guid.NewGuid(),
                start,
                end,
                "Consulta",
                AppointmentStatus.Scheduled,
                null,
                NowUtc
            );
        }

        Assert.Throws<DomainException>(Act);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(15)]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(90)]
    public void Construtor_ComDuracaoValida_DeveCriarComSucesso(int durationMinutes)
    {
        DateTimeOffset start = NowUtc.AddMinutes(30);
        DateTimeOffset end = start.AddMinutes(durationMinutes);

        var appointment = new Appointment(
            Guid.NewGuid(),
            Guid.NewGuid(),
            start,
            end,
            "Consulta",
            AppointmentStatus.Scheduled,
            "Observação",
            NowUtc
        );

        Assert.Equal(AppointmentStatus.Scheduled, appointment.Status);
        Assert.Equal("Consulta", appointment.AppointmentTitle);
    }

    [Fact]
    public void Construtor_NoPassadoComStatusScheduled_DeveLancarDomainException()
    {
        void Act()
        {
            new Appointment(
                Guid.NewGuid(),
                Guid.NewGuid(),
                NowUtc.AddMinutes(-60),
                NowUtc.AddMinutes(-30),
                "Consulta",
                AppointmentStatus.Scheduled,
                null,
                NowUtc
            );
        }

        Assert.Throws<DomainException>(Act);
    }

    [Theory]
    [InlineData(AppointmentStatus.Completed)]
    [InlineData(AppointmentStatus.Canceled)]
    public void Construtor_NoPassadoComStatusRetroativoValido_DeveCriar(AppointmentStatus status)
    {
        var appointment = new Appointment(
            Guid.NewGuid(),
            Guid.NewGuid(),
            NowUtc.AddMinutes(-60),
            NowUtc.AddMinutes(-30),
            "Consulta Retroativa",
            status,
            null,
            NowUtc
        );

        Assert.Equal(status, appointment.Status);
    }

    [Fact]
    public void Construtor_RN0040_NoFuturoComStatusCompleted_DeveLancarDomainException()
    {
        void Act()
        {
            new Appointment(
                Guid.NewGuid(),
                Guid.NewGuid(),
                NowUtc.AddMinutes(30),
                NowUtc.AddMinutes(60),
                "Consulta Futura",
                AppointmentStatus.Completed,
                null,
                NowUtc
            );
        }

        Assert.Throws<DomainException>(Act);
    }

    [Fact]
    public void Construtor_NoFuturoComStatusCanceled_DeveCriar()
    {
        var appointment = new Appointment(
            Guid.NewGuid(),
            Guid.NewGuid(),
            NowUtc.AddMinutes(30),
            NowUtc.AddMinutes(60),
            "Consulta Cancelada",
            AppointmentStatus.Canceled,
            null,
            NowUtc
        );

        Assert.Equal(AppointmentStatus.Canceled, appointment.Status);
    }

    [Fact]
    public void UpdateDetails_EmStatusScheduled_DeveAtualizarTituloEObservacoes()
    {
        var appointment = new Appointment(
            Guid.NewGuid(),
            Guid.NewGuid(),
            NowUtc.AddMinutes(30),
            NowUtc.AddMinutes(60),
            "Título Original",
            AppointmentStatus.Scheduled,
            "Obs Original",
            NowUtc
        );

        appointment.UpdateDetails("Novo Título", "Nova Obs");

        Assert.Equal("Novo Título", appointment.AppointmentTitle);
        Assert.Equal("Nova Obs", appointment.Observations);
    }

    [Theory]
    [InlineData(AppointmentStatus.Completed)]
    [InlineData(AppointmentStatus.Canceled)]
    public void UpdateDetails_EmStatusFinalizado_DeveLancarDomainException(AppointmentStatus status)
    {
        var appointment = new Appointment(
            Guid.NewGuid(),
            Guid.NewGuid(),
            NowUtc.AddMinutes(-60),
            NowUtc.AddMinutes(-30),
            "Título",
            status,
            null,
            NowUtc
        );

        void Act()
        {
            appointment.UpdateDetails("Novo Título", "Obs");
        }

        Assert.Throws<DomainException>(Act);
    }

    [Fact]
    public void UpdateDetails_ComTituloVazio_DeveLancarDomainException()
    {
        var appointment = new Appointment(
            Guid.NewGuid(),
            Guid.NewGuid(),
            NowUtc.AddMinutes(30),
            NowUtc.AddMinutes(60),
            "Título",
            AppointmentStatus.Scheduled,
            null,
            NowUtc
        );

        void Act()
        {
            appointment.UpdateDetails("   ", "Obs");
        }

        Assert.Throws<DomainException>(Act);
    }

    [Fact]
    public void Cancel_EmStatusCompleted_DeveLancarDomainException()
    {
        var appointment = new Appointment(
            Guid.NewGuid(),
            Guid.NewGuid(),
            NowUtc.AddMinutes(-60),
            NowUtc.AddMinutes(-30),
            "Consulta",
            AppointmentStatus.Completed,
            null,
            NowUtc
        );

        void Act()
        {
            appointment.Cancel();
        }

        Assert.Throws<DomainException>(Act);
    }

    [Fact]
    public void Cancel_EmStatusScheduledOuCanceled_DeveDefinirComoCanceled()
    {
        var appointment = new Appointment(
            Guid.NewGuid(),
            Guid.NewGuid(),
            NowUtc.AddMinutes(30),
            NowUtc.AddMinutes(60),
            "Consulta",
            AppointmentStatus.Scheduled,
            null,
            NowUtc
        );

        appointment.Cancel();
        appointment.Cancel();

        Assert.Equal(AppointmentStatus.Canceled, appointment.Status);
    }

    [Fact]
    public void Complete_EmStatusCanceled_DeveLancarDomainException()
    {
        var appointment = new Appointment(
            Guid.NewGuid(),
            Guid.NewGuid(),
            NowUtc.AddMinutes(-60),
            NowUtc.AddMinutes(-30),
            "Consulta",
            AppointmentStatus.Canceled,
            null,
            NowUtc
        );

        void Act()
        {
            appointment.Complete(NowUtc);
        }

        Assert.Throws<DomainException>(Act);
    }

    [Fact]
    public void Complete_RN0040_AgendamentoFuturo_DeveLancarDomainException()
    {
        var appointment = new Appointment(
            Guid.NewGuid(),
            Guid.NewGuid(),
            NowUtc.AddMinutes(30),
            NowUtc.AddMinutes(60),
            "Consulta",
            AppointmentStatus.Scheduled,
            null,
            NowUtc
        );

        void Act()
        {
            appointment.Complete(NowUtc);
        }

        Assert.Throws<DomainException>(Act);
    }

    [Fact]
    public void Complete_RN0040_AgendamentoNoInstanteExatoOuPassado_DeveConcluir()
    {
        var appointment = new Appointment(
            Guid.NewGuid(),
            Guid.NewGuid(),
            NowUtc,
            NowUtc.AddMinutes(30),
            "Consulta",
            AppointmentStatus.Scheduled,
            null,
            NowUtc
        );

        appointment.Complete(NowUtc);

        Assert.Equal(AppointmentStatus.Completed, appointment.Status);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void LinkExternalEvent_ComIdInvalido_DeveLancarDomainException(string? externalId)
    {
        var appointment = new Appointment(
            Guid.NewGuid(),
            Guid.NewGuid(),
            NowUtc.AddMinutes(30),
            NowUtc.AddMinutes(60),
            "Consulta",
            AppointmentStatus.Scheduled,
            null,
            NowUtc
        );

        void Act()
        {
            appointment.LinkExternalEvent(externalId!);
        }

        Assert.Throws<DomainException>(Act);
    }
}
