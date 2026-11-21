using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quest.Api.Mappers;
using Quest.Api.Security;
using Quest.Contracts.Responses;
using Quest.Domain.Services;

namespace Quest.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.Player)]
public sealed class ProductsController(IProductService productService, ICurrentUser currentUser) : ControllerBase
{
    [HttpGet(ApiEndpoints.Products.GetAll)]
    [ProducesResponseType<IReadOnlyList<ProductResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var products = await productService.GetCatalogAsync(currentUser.UserId, cancellationToken);
        var result = products.Select(p => p.ToResponse()).ToList();
        return Ok(result);
    }
}