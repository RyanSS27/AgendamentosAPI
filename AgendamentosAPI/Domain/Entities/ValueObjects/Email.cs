using System.Text.RegularExpressions;
using AgendamentosAPI.Domain.Exceptions;
using AgendamentosAPI.Domain.Helpers;

namespace AgendamentosAPI.Domain.Entities.ValueObjects;

public sealed partial record Email
{
    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailFormatRegex();

    public string Value { get; }

    public Email(string value)
    {
        var normalizedEmail = DataNormalizer.NormalizeEmail(value);

        if (string.IsNullOrWhiteSpace(normalizedEmail))
            throw new DomainException("O e-mail é obrigatório.");

        if (!EmailFormatRegex().IsMatch(normalizedEmail))
            throw new DomainException("O formato do e-mail informado é inválido.");

        Value = normalizedEmail;
    }

    public override string ToString() => Value;
}