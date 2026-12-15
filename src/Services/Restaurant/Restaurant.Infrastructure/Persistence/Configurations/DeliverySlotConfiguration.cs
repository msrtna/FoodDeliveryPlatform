
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Restaurant.Domain.Entities;

namespace Restaurant.Infrastructure.Persistence.Configurations;

public sealed class DeliverySlotConfiguration
    : IEntityTypeConfiguration<DeliverySlot>
{
    public void Configure(EntityTypeBuilder<DeliverySlot> builder)
    {
        builder.ToTable("RestaurantDeliverySlots");

        builder.HasKey(slot => slot.Id);

        builder.Property(slot => slot.RestaurantId)
            .IsRequired();

        builder.Property(slot => slot.StartTimeUtc)
            .IsRequired();

        builder.Property(slot => slot.EndTimeUtc)
            .IsRequired();

        builder.Property(slot => slot.Capacity)
            .IsRequired();

        builder.Property(slot => slot.ReservedOrders)
            .IsRequired();

        builder.Property(slot => slot.IsActive)
            .IsRequired();

        builder.HasIndex(slot => new
        {
            slot.RestaurantId,
            slot.StartTimeUtc
        })
            .HasDatabaseName("IX_RestaurantDeliverySlots_Restaurant_StartTime");

        builder.HasIndex(slot => new
        {
            slot.RestaurantId,
            slot.IsActive,
            slot.StartTimeUtc
        })
            .HasDatabaseName("IX_RestaurantDeliverySlots_Restaurant_IsActive_StartTime");
    }
}
