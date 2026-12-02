
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ordering.Domain.Entities;

namespace Ordering.Infrastructure.Persistence.Configurations;

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.Ignore(order => order.Subtotal);
        builder.Ignore(order => order.TotalAmount);

        builder.ToTable("Orders");

        builder.HasKey(order => order.Id);

        builder.Property(order => order.RestaurantName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(order => order.RestaurantPhone)
            .IsRequired()
            .HasMaxLength(30);

        builder.Property(order => order.CustomerPhone)
            .IsRequired()
            .HasMaxLength(30);

        builder.Property(order => order.Status)
            .IsRequired();

        builder.Property(order => order.ScheduleType)
            .IsRequired();

        builder.Property(order => order.DiscountCode)
            .HasMaxLength(50);

        builder.Property(order => order.IdempotencyKey)
            .HasMaxLength(200);

        builder.Property(order => order.CancellationReason)
            .HasMaxLength(1000);

        builder.Property(order => order.RejectionReason)
            .HasMaxLength(1000);

        builder.Property(order => order.DiscountAmount)
            .HasPrecision(18, 2);

        builder.Property(order => order.DeliveryFee)
            .HasPrecision(18, 2);

        builder.OwnsOne(order => order.DeliveryAddress, address =>
        {
            address.Property(x => x.Province)
                .IsRequired()
                .HasMaxLength(100)
                .HasColumnName("DeliveryProvince");

            address.Property(x => x.City)
                .IsRequired()
                .HasMaxLength(100)
                .HasColumnName("DeliveryCity");

            address.Property(x => x.StreetAddress)
                .IsRequired()
                .HasMaxLength(500)
                .HasColumnName("DeliveryStreetAddress");

            address.Property(x => x.PostalCode)
                .HasMaxLength(20)
                .HasColumnName("DeliveryPostalCode");

            address.Property(x => x.RecipientPhoneNumber)
                .IsRequired()
                .HasMaxLength(30)
                .HasColumnName("DeliveryRecipientPhoneNumber");

            address.Property(x => x.DeliveryInstructions)
                .HasMaxLength(500)
                .HasColumnName("DeliveryInstructions");
        });

        builder.Navigation(order => order.DeliveryAddress)
            .IsRequired();

        builder.HasMany(order => order.Items)
            .WithOne()
            .HasForeignKey(item => item.OrderId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(order => order.StatusHistory)
            .WithOne()
            .HasForeignKey(history => history.OrderId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(order => order.CancellationRequests)
            .WithOne()
            .HasForeignKey(request => request.OrderId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(order => order.CustomerId);

        builder.HasIndex(order => order.RestaurantId);

        builder.HasIndex(order => order.Status);

        builder.HasIndex(order => order.CreatedAtUtc);

        builder.HasIndex(order => new
        {
            order.CustomerId,
            order.IdempotencyKey
        })
        .IsUnique()
        .HasFilter("[IdempotencyKey] IS NOT NULL");
    }
}
