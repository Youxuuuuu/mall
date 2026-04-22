using System.Security.Claims;
using Mall.Api.Infrastructure.Errors;
using Mall.Api.Services;
using Mall.Contracts.Catalog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mall.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public sealed class FavoritesController(IFavoriteService favoriteService, ICatalogQueryService catalogQueryService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ProductCatalogPageDto>> GetAll(
        [FromQuery] string? category,
        [FromQuery] string? keyword,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] int page = 1,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var catalog = await catalogQueryService.GetFavoritesAsync(
                GetUserId(),
                category,
                keyword,
                minPrice,
                maxPrice,
                page,
                cancellationToken);

            return Ok(catalog);
        }
        catch (ApiException ex)
        {
            return StatusCode(ex.StatusCode, new { message = ex.Message });
        }
    }

    [HttpPost("{productId:guid}")]
    public Task<IActionResult> Add(Guid productId, CancellationToken cancellationToken)
    {
        return Execute(async () =>
        {
            await favoriteService.AddAsync(GetUserId(), productId, cancellationToken);
            return NoContent();
        });
    }

    [HttpDelete("{productId:guid}")]
    public Task<IActionResult> Remove(Guid productId, CancellationToken cancellationToken)
    {
        return Execute(async () =>
        {
            await favoriteService.RemoveAsync(GetUserId(), productId, cancellationToken);
            return NoContent();
        });
    }

    private string GetUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new ApiException("当前用户未登录。", StatusCodes.Status401Unauthorized);
    }

    private async Task<IActionResult> Execute(Func<Task<IActionResult>> action)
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