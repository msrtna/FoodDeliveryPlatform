using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ordering.Domain.Entities;

namespace Ordering.Infrastructure.Persistence.Configurations;

public sealed class CancellationRequestConfiguration
    : IEntityTypeConfiguration<CancellationRequest>
{
    public void Configure(EntityTypeBuilder<CancellationRequest> builder)
    {
        builder.ToTable("CancellationRequests");

        builder.HasKey(request => request.Id);

        builder.Property(request => request.Reason)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(request => request.ReviewReason)
            .HasMaxLength(1000);
    }
}