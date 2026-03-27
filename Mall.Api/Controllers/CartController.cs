using System.Security.Claims;
using Mall.Api.Infrastructure.Errors;
using Mall.Api.Services;
using Mall.Contracts.Cart;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mall.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public sealed class CartController(ICartService cartService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<CartDto>> GetCart(CancellationToken cancellationToken)
    {
        return Ok(await cartService.GetCartAsync(GetUserId(), cancellationToken));
    }

    [HttpPost("items")]
    public async Task<ActionResult<CartDto>> AddItem(AddCartItemRequest request, CancellationToken cancellationToken)
    {
        return await Execute(async () => Ok(await cartService.AddItemAsync(GetUserId(), request.ProductId, request.Quantity, cancellationToken)));
    }

    [HttpPatch("items/{productId:guid}")]
    public async Task<ActionResult<CartDto>> UpdateQuantity(Guid productId, UpdateCartItemQuantityRequest request, CancellationToken cancellationToken)
    {
        return await Execute(async () => Ok(await cartService.UpdateQuantityAsync(GetUserId(), productId, request.Quantity, cancellationToken)));
    }

    [HttpDelete("items/{productId:guid}")]
    public async Task<ActionResult<CartDto>> RemoveItem(Guid productId, CancellationToken cancellationToken)
    {
        return await Execute(async () => Ok(await cartService.RemoveItemAsync(GetUserId(), productId, cancellationToken)));
    }

    private string GetUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new ApiException("当前用户未登录。", StatusCodes.Status401Unauthorized);
    }

    private async Task<ActionResult<CartDto>> Execute(Func<Task<ActionResult<CartDto>>> action)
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
