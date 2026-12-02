using Microsoft.EntityFrameworkCore;
using Ordering.Domain.Entities;

namespace Ordering.Application.Abstractions.Persistence;

public interface IOrderingDbContext
{
    DbSet<Cart> Carts { get; }

    DbSet<Order> Orders { get; }

    Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default);
}