
using MediatR;
using Microsoft.EntityFrameworkCore;
using Ordering.Application.Abstractions.Identity;
using Ordering.Application.Abstractions.Persistence;
using Ordering.Domain.Exceptions;

namespace Ordering.Application.Features.Addresses.Commands.SetDefaultAddress;

public sealed class SetDefaultAddressCommandHandler
    : IRequestHandler<SetDefaultAddressCommand>
{
    private readonly IOrderingDbContext _dbContext;
    private readonly ICurrentUserService _currentUserService;

    public SetDefaultAddressCommandHandler(
        IOrderingDbContext dbContext,
        ICurrentUserService currentUserService)
    {
        _dbContext = dbContext;
        _currentUserService = currentUserService;
    }

    public async Task Handle(
        SetDefaultAddressCommand request,
        CancellationToken cancellationToken)
    {
        var customerId = _currentUserService.UserId;

        var address = await _dbContext.CustomerAddresses
            .SingleOrDefaultAsync(
                address =>
                    address.Id == request.AddressId &&
                    address.CustomerId == customerId,
                cancellationToken);

        if (address is null)
            throw new NotFoundException("Address not found.");

        if (address.IsDefault)
            return;

        var currentDefaultAddresses =
            await _dbContext.CustomerAddresses
                .Where(address =>
                    address.CustomerId == customerId &&
                    address.IsDefault)
                .ToListAsync(cancellationToken);

        await using var transaction =
            await _dbContext.BeginTransactionAsync(cancellationToken);

        foreach (var currentDefaultAddress in currentDefaultAddresses)
            currentDefaultAddress.RemoveDefault();

        if (currentDefaultAddresses.Count > 0)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        address.SetAsDefault();

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }
}
