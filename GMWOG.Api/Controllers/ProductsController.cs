using GMWOG.Api.Models;
using GMWOG.Api.DTO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GMWOG.Api.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    private readonly GMWOGContext _context;

    public ProductsController(GMWOGContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var products = await _context.Products
            .Select(p => new ProductResponse(
                p.Id,
                p.Name,
                p.Price
            ))
            .ToListAsync();

        return Ok(products);
    }
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var product = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product == null)
        {
            return NotFound(new
            {
                message = "Товар не найден"
            });
        }

        return Ok(new ProductResponse(
            product.Id,
            product.Name,
            product.Price
        ));
    }
    [HttpGet("search")]
    public async Task<IActionResult> Search(string name)
    {
        var products = await _context.Products
            .Where(p => p.Name.Contains(name))
            .Select(p => new ProductResponse(
                p.Id,
                p.Name,
                p.Price
            ))
            .ToListAsync();

        return Ok(products);
    }
    [HttpGet("category/{categoryId}")]
    public async Task<IActionResult> GetByCategory(int categoryId)
    {
        var products = await _context.Products
            .Where(p => p.CategoryId == categoryId)
            .Select(p => new ProductResponse(
                p.Id,
                p.Name,
                p.Price
            ))
            .ToListAsync();

        return Ok(products);
    }
}
