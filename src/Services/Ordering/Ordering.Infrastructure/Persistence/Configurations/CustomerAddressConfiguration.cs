
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ordering.Domain.Entities;

namespace Ordering.Infrastructure.Persistence.Configurations;

public sealed class CustomerAddressConfiguration
    : IEntityTypeConfiguration<CustomerAddress>
{
    public void Configure(EntityTypeBuilder<CustomerAddress> builder)
    {
        builder.ToTable("CustomerAddresses");

        builder.HasKey(address => address.Id);

        builder.Property(address => address.CustomerId)
            .IsRequired();

        builder.Property(address => address.Title)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(address => address.Province)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(address => address.City)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(address => address.StreetAddress)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(address => address.PostalCode)
            .HasMaxLength(20);

        builder.Property(address => address.IsDefault)
            .IsRequired();

        builder.Property(address => address.CreatedAtUtc)
            .IsRequired();

        builder.Property(address => address.UpdatedAtUtc)
            .IsRequired();

        builder.HasIndex(address => address.CustomerId);

        builder.HasIndex(address => address.CustomerId)
            .IsUnique()
            .HasFilter("[IsDefault] = 1");
    }
}
