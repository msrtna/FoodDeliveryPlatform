
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ordering.Application.Features.Addresses.Commands.CreateAddress;
using Ordering.Application.Features.Addresses.Commands.DeleteAddress;
using Ordering.Application.Features.Addresses.Commands.SetDefaultAddress;
using Ordering.Application.Features.Addresses.Commands.UpdateAddress;
using Ordering.Application.Features.Addresses.Queries.GetAddressById;
using Ordering.Application.Features.Addresses.Queries.GetAddresses;

namespace Ordering.Api.Controllers;

[ApiController]
[Route("api/addresses")]
[Authorize]
public sealed class AddressesController : ControllerBase
{
    private readonly ISender _sender;

    public AddressesController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost]
    [ProducesResponseType(
        typeof(CreateAddressResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CreateAddressResponse>> CreateAddress(
        [FromBody] CreateAddressRequest request,
        CancellationToken cancellationToken)
    {
        var addressId = await _sender.Send(
            new CreateAddressCommand(
                request.Title,
                request.Province,
                request.City,
                request.StreetAddress,
                request.PostalCode,
                request.IsDefault),
            cancellationToken);

        return Ok(new CreateAddressResponse(addressId));
    }

    [HttpGet]
    [ProducesResponseType(
        typeof(IReadOnlyList<AddressDto>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<AddressDto>>> GetAddresses(
        CancellationToken cancellationToken)
    {
        var addresses = await _sender.Send(
            new GetAddressesQuery(),
            cancellationToken);

        return Ok(addresses);
    }

    [HttpGet("{addressId:guid}")]
    [ProducesResponseType(typeof(AddressDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AddressDto>> GetAddressById(
        Guid addressId,
        CancellationToken cancellationToken)
    {
        var address = await _sender.Send(
            new GetAddressByIdQuery(addressId),
            cancellationToken);

        return Ok(address);
    }

    [HttpPut("{addressId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateAddress(
        Guid addressId,
        [FromBody] UpdateAddressRequest request,
        CancellationToken cancellationToken)
    {
        await _sender.Send(
            new UpdateAddressCommand(
                addressId,
                request.Title,
                request.Province,
                request.City,
                request.StreetAddress,
                request.PostalCode),
            cancellationToken);

        return NoContent();
    }

    [HttpDelete("{addressId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAddress(
        Guid addressId,
        CancellationToken cancellationToken)
    {
        await _sender.Send(
            new DeleteAddressCommand(addressId),
            cancellationToken);

        return NoContent();
    }

    [HttpPatch("{addressId:guid}/default")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetDefaultAddress(
        Guid addressId,
        CancellationToken cancellationToken)
    {
        await _sender.Send(
            new SetDefaultAddressCommand(addressId),
            cancellationToken);

        return NoContent();
    }
}

public sealed record CreateAddressRequest(
    string Title,
    string Province,
    string City,
    string StreetAddress,
    string? PostalCode = null,
    bool IsDefault = false);

public sealed record CreateAddressResponse(Guid AddressId);

public sealed record UpdateAddressRequest(
    string Title,
    string Province,
    string City,
    string StreetAddress,
    string? PostalCode = null);
