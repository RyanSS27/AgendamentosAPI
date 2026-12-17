using AgendamentosAPI.Domain.Entities;
using AgendamentosAPI.Domain.Entities.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentosAPI.Adapters.Infrastructure.Repositories.Configurations;

public class ProviderConfiguration : IEntityTypeConfiguration<Provider>
{
    public void Configure(EntityTypeBuilder<Provider> builder)
    {
        builder.ToTable("ServiceProviders");

        builder.Property(p => p.Cpf)
            .HasConversion(cpf => cpf.Value, value => new Cpf(value));

        builder.Property(p => p.Email)
            .HasConversion(email => email.Value, value => new Email(value))
            .IsRequired();
    }
}