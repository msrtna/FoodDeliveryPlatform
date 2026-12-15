
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Restaurant.Application.Features.DeliveryAreas.Commands.ActivateDeliveryArea;
using Restaurant.Application.Features.DeliveryAreas.Commands.CreateDeliveryArea;
using Restaurant.Application.Features.DeliveryAreas.Commands.DeactivateDeliveryArea;
using Restaurant.Application.Features.DeliveryAreas.Commands.DeleteDeliveryArea;
using Restaurant.Application.Features.DeliveryAreas.Commands.UpdateDeliveryAreaFee;
using Restaurant.Application.Features.DeliveryAreas.Queries.GetRestaurantDeliveryAreas;

namespace Restaurant.Api.Controllers;

[ApiController]
[Route("api/restaurants/{restaurantId:guid}/delivery-areas")]
public sealed class RestaurantDeliveryAreasController : ControllerBase
{
    private readonly ISender _sender;

    public RestaurantDeliveryAreasController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    public async Task<IActionResult> GetDeliveryAreas(
        Guid restaurantId,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new GetRestaurantDeliveryAreasQuery(restaurantId),
            cancellationToken);

        if (result is null)
            return NotFound();

        return Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> CreateDeliveryArea(
        Guid restaurantId,
        [FromBody] CreateDeliveryAreaRequest request,
        CancellationToken cancellationToken)
    {
        var areaId = await _sender.Send(
            new CreateDeliveryAreaCommand(
                restaurantId,
                request.Province,
                request.City,
                request.DeliveryFee),
            cancellationToken);

        if (areaId is null)
            return NotFound();

        return CreatedAtAction(
            nameof(GetDeliveryAreas),
            new { restaurantId },
            new { id = areaId });
    }

    [HttpPut("{areaId:guid}")]
    public async Task<IActionResult> UpdateDeliveryFee(
        Guid restaurantId,
        Guid areaId,
        [FromBody] UpdateDeliveryAreaFeeRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _sender.Send(
            new UpdateDeliveryAreaFeeCommand(
                restaurantId,
                areaId,
                request.DeliveryFee),
            cancellationToken);

        if (!updated)
            return NotFound();

        return NoContent();
    }

    [HttpPatch("{areaId:guid}/activate")]
    public async Task<IActionResult> ActivateDeliveryArea(
        Guid restaurantId,
        Guid areaId,
        CancellationToken cancellationToken)
    {
        var updated = await _sender.Send(
            new ActivateDeliveryAreaCommand(restaurantId, areaId),
            cancellationToken);

        if (!updated)
            return NotFound();

        return NoContent();
    }

    [HttpPatch("{areaId:guid}/deactivate")]
    public async Task<IActionResult> DeactivateDeliveryArea(
        Guid restaurantId,
        Guid areaId,
        CancellationToken cancellationToken)
    {
        var updated = await _sender.Send(
            new DeactivateDeliveryAreaCommand(restaurantId, areaId),
            cancellationToken);

        if (!updated)
            return NotFound();

        return NoContent();
    }

    [HttpDelete("{areaId:guid}")]
    public async Task<IActionResult> DeleteDeliveryArea(
        Guid restaurantId,
        Guid areaId,
        CancellationToken cancellationToken)
    {
        var deleted = await _sender.Send(
            new DeleteDeliveryAreaCommand(restaurantId, areaId),
            cancellationToken);

        if (!deleted)
            return NotFound();

        return NoContent();
    }
}

public sealed record CreateDeliveryAreaRequest(
    string Province,
    string City,
    decimal DeliveryFee);

public sealed record UpdateDeliveryAreaFeeRequest(
    decimal DeliveryFee);
