using AgendamentosAPI.Domain.Exceptions;
using AgendamentosAPI.Domain.Helpers;

namespace AgendamentosAPI.Domain.Entities.ValueObjects;

public sealed record Cpf
{
    public string Value { get; }

    public Cpf(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("O CPF é obrigatório.");

        var cleanCpf = DataNormalizer.NormalizeDigits(value);

        if (cleanCpf.Length != 11)
            throw new DomainException("O CPF deve seguir o formato de 11 dígitos numéricos.");

        Value = cleanCpf;
    }

    public override string ToString() => Value;
}