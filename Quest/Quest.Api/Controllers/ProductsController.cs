using Microsoft.AspNetCore.Mvc;
using Quest.Api.Mappers;
using Quest.Common.Abstractions;
using Quest.Contracts.Responses;
using Quest.Domain.Services;

namespace Quest.Api.Controllers;

[ApiController]
public sealed class ProductsController : ControllerBase
{
    private readonly IProductService _productService;
    private readonly IStockService _stockService;
    private readonly IClock _clock;

    public ProductsController(IProductService productService, IStockService stockService, IClock clock)
    {
        _productService = productService;
        _stockService = stockService;
        _clock = clock;
    }

    [HttpGet(ApiEndpoints.Products.GetAll)]
    [ProducesResponseType<IReadOnlyList<ProductResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var userId = 0; // TODO: берём из CurrentUser.
        var products = await _productService.GetAvailableForUserAsync(userId, cancellationToken);

        var today = _clock.MoscowToday;
        var result = new List<ProductResponse>(products.Count);
        foreach (var p in products)
        {
            var available = await _stockService.HasAvailabilityAsync(p.Id, today, cancellationToken);
            result.Add(p.ToResponse(available));
        }

        return Ok(result);
    }
}