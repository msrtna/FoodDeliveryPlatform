using MediatR;
using Microsoft.EntityFrameworkCore;
using Ordering.Application.Abstractions.Identity;
using Ordering.Application.Abstractions.Persistence;
using Ordering.Domain.Entities;

namespace Ordering.Application.Features.Addresses.Commands.CreateAddress;

public sealed class CreateAddressCommandHandler
    : IRequestHandler<CreateAddressCommand, Guid>
{
    private readonly IOrderingDbContext _dbContext;
    private readonly ICurrentUserService _currentUserService;

    public CreateAddressCommandHandler(
        IOrderingDbContext dbContext,
        ICurrentUserService currentUserService)
    {
        _dbContext = dbContext;
        _currentUserService = currentUserService;
    }

    public async Task<Guid> Handle(
        CreateAddressCommand request,
        CancellationToken cancellationToken)
    {
        var customerId = _currentUserService.UserId;

        var existingAddresses = await _dbContext.CustomerAddresses
            .Where(address => address.CustomerId == customerId)
            .ToListAsync(cancellationToken);

        var shouldBeDefault =
            request.IsDefault || existingAddresses.Count == 0;

        if (shouldBeDefault)
        {
            foreach (var existingAddress in existingAddresses)
            {
                existingAddress.RemoveDefault();
            }
        }

        var address = CustomerAddress.Create(
            customerId,
            request.Title,
            request.Province,
            request.City,
            request.StreetAddress,
            request.PostalCode,
            shouldBeDefault);

        await _dbContext.CustomerAddresses.AddAsync(
            address,
            cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return address.Id;
    }
}