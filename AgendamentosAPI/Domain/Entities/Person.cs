using AgendamentosAPI.Domain.Entities.ValueObjects;
using AgendamentosAPI.Domain.Exceptions;

namespace AgendamentosAPI.Domain.Entities;

public abstract class Person
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
    public string Name { get; protected set; } = string.Empty;
    public Cpf Cpf { get; protected set; } = null!;
    public bool IsActive { get; protected set; } = true;

    protected Person(string name, Cpf cpf)
    {
        ChangeName(name);
        Cpf = cpf ?? throw new DomainException("O CPF é obrigatório.");
    }

    protected Person() { }

    public void ChangeName(string newName)
    {
        if (string.IsNullOrWhiteSpace(newName))
            throw new DomainException("O nome não pode ser vazio.");

        Name = newName.Trim();
    }

    public void CorrectCpf(Cpf correctCpf)
    {
        Cpf = correctCpf ?? throw new DomainException("O CPF é obrigatório.");
    }

    public void InactiveAccount()
    {
        IsActive = false;
    }

    public void ActiveAccount()
    {
        IsActive = true;
    }
}