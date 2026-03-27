using Mall.Api.Data;
using Mall.Contracts.Catalog;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Mall.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ProductsController(MallDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProductDto>>> GetAll(CancellationToken cancellationToken)
    {
        var products = await dbContext.Products
            .OrderByDescending(x => x.IsFeatured)
            .ThenBy(x => x.Category)
            .ThenBy(x => x.Name)
            .Select(x => new ProductDto(
                x.Id,
                x.Name,
                x.Category,
                x.Description,
                x.Price,
                x.Stock,
                x.ImageUrl,
                x.IsFeatured))
            .ToListAsync(cancellationToken);

        return Ok(products);
    }
}
