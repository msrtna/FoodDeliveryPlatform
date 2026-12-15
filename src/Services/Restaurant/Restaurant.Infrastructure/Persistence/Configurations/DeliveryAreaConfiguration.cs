
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Restaurant.Domain.Entities;

namespace Restaurant.Infrastructure.Persistence.Configurations;

public sealed class DeliveryAreaConfiguration
    : IEntityTypeConfiguration<DeliveryArea>
{
    public void Configure(EntityTypeBuilder<DeliveryArea> builder)
    {
        builder.ToTable("RestaurantDeliveryAreas");

        builder.HasKey(area => area.Id);
        builder.Property(area => area.Id)
            .ValueGeneratedNever();
        builder.Property(area => area.RestaurantId)
            .IsRequired();

        builder.Property(area => area.Province)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(area => area.City)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(area => area.DeliveryFee)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(area => area.IsActive)
            .IsRequired();

        builder.HasIndex(area => new
        {
            area.RestaurantId,
            area.Province,
            area.City
        })
            .IsUnique()
            .HasDatabaseName("IX_RestaurantDeliveryAreas_Restaurant_Province_City");

        builder.HasIndex(area => new
        {
            area.RestaurantId,
            area.IsActive
        })
            .HasDatabaseName("IX_RestaurantDeliveryAreas_Restaurant_IsActive");
    }
}
