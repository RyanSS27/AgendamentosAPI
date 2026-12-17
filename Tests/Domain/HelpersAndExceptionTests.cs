using AgendamentosAPI.Domain.Exceptions;
using AgendamentosAPI.Domain.Helpers;

namespace AgendamentosAPI.Tests.Domain;

public class HelpersAndExceptionTests
{
    [Theory]
    [InlineData(-5, 1)]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(4, 4)]
    public void PaginationDefaults_NormalizePage_DeveGarantirMinimoUm(int input, int expected)
    {
        Assert.Equal(expected, PaginationDefaults.NormalizePage(input));
    }

    [Theory]
    [InlineData(-10, 25)]
    [InlineData(0, 25)]
    [InlineData(1, 1)]
    [InlineData(25, 25)]
    [InlineData(100, 25)]
    public void PaginationDefaults_NormalizePageSize_DeveRespeitarIntervalo(int input, int expected)
    {
        Assert.Equal(expected, PaginationDefaults.NormalizePageSize(input));
    }

    [Fact]
    public void ConflictException_DeveCopiarDetalhesDefensivamente()
    {
        var original = new Dictionary<string, object?> { ["totalPending"] = 2 };
        var ex = new ConflictException("Conflito", original);

        original["totalPending"] = 99;

        Assert.Equal("Conflito", ex.Message);
        Assert.Equal(2, ex.Details["totalPending"]);
    }

    [Fact]
    public void ConflictException_SemDetalhes_DeveInicializarDicionarioVazio()
    {
        var ex = new ConflictException("Conflito");

        Assert.Empty(ex.Details);
    }
}