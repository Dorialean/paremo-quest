using Microsoft.AspNetCore.Mvc;
using Quest.Api.Mappers;
using Quest.Common.Abstractions;
using Quest.Contracts.Responses;
using Quest.Domain.Services;

namespace Quest.Api.Controllers;

[ApiController]
public sealed class ProductsController(IProductService productService, IStockService stockService, IClock clock) : ControllerBase
{
    [HttpGet(ApiEndpoints.Products.GetAll)]
    [ProducesResponseType<IReadOnlyList<ProductResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var userId = 0; // TODO: берём из CurrentUser.
        var products = await productService.GetAvailableForUserAsync(userId, cancellationToken);

        var today = clock.MoscowToday;
        var result = new List<ProductResponse>(products.Count);
        foreach (var p in products)
        {
            var available = await stockService.HasAvailabilityAsync(p.Id, today, cancellationToken);
            result.Add(p.ToResponse(available));
        }

        return Ok(result);
    }
}