using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ordering.Domain.Entities;

namespace Ordering.Infrastructure.Persistence.Configurations;

public sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("OrderItems");

        builder.HasKey(item => item.Id);

        builder.Property(item => item.MenuItemName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(item => item.UnitPrice)
            .HasPrecision(18, 2);

        builder.Ignore(item => item.TotalPrice);
    }
}