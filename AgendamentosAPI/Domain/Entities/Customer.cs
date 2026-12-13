using AgendamentosAPI.Domain.Exceptions;
using AgendamentosAPI.Domain.Helpers;

namespace AgendamentosAPI.Domain.Entities;

public class Customer
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; }
    public string Cpf { get; private set; }

    private readonly List<string> _phoneNumbers = [];
    public IReadOnlyCollection<string> PhoneNumbers => _phoneNumbers.AsReadOnly();

    public bool IsActive { get; private set; } = true;

    public Customer(string name, string cpf, List<string>? phoneNumbers)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("É necessário informar o nome do cliente.");

        var cleanCpf = ValidateCpf(cpf);
        var validatedPhones = ValidatePhoneList(phoneNumbers);

        Name = name.Trim();
        Cpf = cleanCpf;
        _phoneNumbers = validatedPhones;
    }

    protected Customer() { }

    public void UpdateDetails(string name, string cpf, List<string>? phoneNumbers)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O novo nome não pode ser vazio.");

        var cleanCpf = ValidateCpf(cpf);
        var validatedPhones = ValidatePhoneList(phoneNumbers);

        Name = name.Trim();
        Cpf = cleanCpf;

        _phoneNumbers.Clear();
        _phoneNumbers.AddRange(validatedPhones);
    }

    public void ChangeName(string newName)
    {
        if (string.IsNullOrWhiteSpace(newName))
            throw new DomainException("O novo nome não pode ser vazio.");

        Name = newName.Trim();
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

    public void InactiveAccount()
    {
        IsActive = false;
    }

    public void ActiveAccount()
    {
        IsActive = true;
    }

    public void CorrectCpf(string correctCpf)
    {
        Cpf = ValidateCpf(correctCpf);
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

    private static string ValidateCpf(string cpf)
    {
        if (string.IsNullOrWhiteSpace(cpf))
            throw new DomainException("O CPF é obrigatório.");

        var cleanCpf = DataNormalizer.NormalizeDigits(cpf);

        if (cleanCpf.Length != 11)
            throw new DomainException("O CPF deve seguir o formato de 11 dígitos numéricos.");

        return cleanCpf;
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