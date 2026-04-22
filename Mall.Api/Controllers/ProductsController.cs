using System.Security.Claims;
using Mall.Api.Infrastructure.Errors;
using Mall.Api.Services;
using Mall.Contracts.Catalog;
using Microsoft.AspNetCore.Mvc;

namespace Mall.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ProductsController(ICatalogQueryService catalogQueryService) : ControllerBase
{
    [HttpGet]
    public Task<ActionResult<ProductCatalogPageDto>> GetAll(
        [FromQuery] string? category,
        [FromQuery] string? keyword,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] int page = 1,
        CancellationToken cancellationToken = default)
    {
        return Execute(async () => Ok(await catalogQueryService.GetProductsAsync(
            GetOptionalUserId(),
            category,
            keyword,
            minPrice,
            maxPrice,
            page,
            cancellationToken)));
    }

    private string? GetOptionalUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    private async Task<ActionResult<ProductCatalogPageDto>> Execute(Func<Task<ActionResult<ProductCatalogPageDto>>> action)
    {
        try
        {
            return await action();
        }
        catch (ApiException ex)
        {
            return StatusCode(ex.StatusCode, new { message = ex.Message });
        }
    }
}