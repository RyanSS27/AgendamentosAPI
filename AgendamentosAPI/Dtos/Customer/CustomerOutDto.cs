namespace AgendamentosAPI.Dtos.Customer;

public record CustomerOutDto(
    Guid Id,
    string Name,
    string Cpf,
    IReadOnlyCollection<string> PhoneNumbers,
    bool IsActive
)
{
    public static CustomerOutDto FromEntity(Domain.Entities.Customer customer)
    {
        return new CustomerOutDto(
            customer.Id,
            customer.Name,
            customer.Cpf.Value,
            customer.PhoneNumbers,
            customer.IsActive
        );
    }
}