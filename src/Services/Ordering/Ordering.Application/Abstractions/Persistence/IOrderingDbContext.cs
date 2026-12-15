
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Ordering.Domain.Entities;

namespace Ordering.Application.Abstractions.Persistence;

public interface IOrderingDbContext
{
    DbSet<Cart> Carts { get; }

    DbSet<Order> Orders { get; }

    DbSet<CustomerAddress> CustomerAddresses { get; }

    Task<IDbContextTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default);
}
