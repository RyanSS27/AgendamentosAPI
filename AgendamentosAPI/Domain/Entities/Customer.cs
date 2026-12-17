using AgendamentosAPI.Domain.Entities.ValueObjects;
using AgendamentosAPI.Domain.Exceptions;
using AgendamentosAPI.Domain.Helpers;

namespace AgendamentosAPI.Domain.Entities;

public class Customer : Person
{
    private readonly List<string> _phoneNumbers = [];
    public IReadOnlyCollection<string> PhoneNumbers => _phoneNumbers.AsReadOnly();

    public Customer(string name, Cpf cpf, List<string>? phoneNumbers)
        : base(name, cpf)
    {
        _phoneNumbers = ValidatePhoneList(phoneNumbers);
    }

    protected Customer() { }

    public void UpdateDetails(string name, Cpf cpf, List<string>? phoneNumbers)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O novo nome não pode ser vazio.");

        if (cpf is null)
            throw new DomainException("O CPF é obrigatório.");

        var validatedPhones = ValidatePhoneList(phoneNumbers);

        Name = name.Trim();
        Cpf = cpf;

        _phoneNumbers.Clear();
        _phoneNumbers.AddRange(validatedPhones);
    }

    public void AddPhoneNumber(string phoneNumber)
    {
        var cleanPhone = ValidatePhoneNumber(phoneNumber);

        if (_phoneNumbers.Contains(cleanPhone))
            throw new DomainException("Este número de telefone já está cadastrado para o cliente.");

        _phoneNumbers.Add(cleanPhone);
    }

    public void RemovePhoneNumber(string phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
            throw new DomainException("O número de telefone deve ser válido para remoção.");

        var cleanPhone = DataNormalizer.NormalizeDigits(phoneNumber);

        if (!_phoneNumbers.Contains(cleanPhone))
            throw new DomainException("Este número não pertence ao cliente.");

        if (_phoneNumbers.Count == 1)
            throw new DomainException("O cliente deve conter ao menos um telefone de contato. Não é possível remover o último.");

        _phoneNumbers.Remove(cleanPhone);
    }

    public void ChangePhoneNumber(string oldNumber, string newNumber)
    {
        if (string.IsNullOrWhiteSpace(oldNumber) || string.IsNullOrWhiteSpace(newNumber))
            throw new DomainException("Tanto o número antigo quanto o novo devem ser informados.");

        var cleanOld = DataNormalizer.NormalizeDigits(oldNumber);
        var cleanNew = ValidatePhoneNumber(newNumber);

        if (!_phoneNumbers.Contains(cleanOld))
            throw new DomainException("O número antigo não pertence a este cliente.");

        if (_phoneNumbers.Contains(cleanNew))
            throw new DomainException("Este número de telefone já está cadastrado para o cliente.");

        _phoneNumbers.Remove(cleanOld);
        _phoneNumbers.Add(cleanNew);
    }

    private static List<string> ValidatePhoneList(List<string>? phoneNumbers)
    {
        if (phoneNumbers is null || phoneNumbers.Count == 0)
            throw new DomainException("O cliente deve ter no mínimo 1 número de contato.");

        var validatedPhones = new List<string>(phoneNumbers.Count);
        var seen = new HashSet<string>(phoneNumbers.Count);

        foreach (var phone in phoneNumbers)
        {
            var cleanPhone = ValidatePhoneNumber(phone);

            if (!seen.Add(cleanPhone))
                throw new DomainException("Não é permitido cadastrar números de telefone duplicados para o mesmo cliente.");

            validatedPhones.Add(cleanPhone);
        }

        return validatedPhones;
    }

    private static string ValidatePhoneNumber(string phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
            throw new DomainException("O número de telefone não pode ser vazio.");

        var cleanPhone = DataNormalizer.NormalizeDigits(phoneNumber);

        if (cleanPhone.Length < 10 || cleanPhone.Length > 11)
            throw new DomainException("O formato do telefone é inválido (deve conter o DDD e o número).");

        return cleanPhone;
    }
}