using GMWOG.Api.Models;
using GMWOG.Api.DTO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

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
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(
    CreateProductRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new
            {
                message = "Введите название товара"
            });
        }

        if (request.Price <= 0 ||
            request.Stock < 0 ||
            request.PackageQuantity <= 0)
        {
            return BadRequest(new
            {
                message = "Некорректные данные товара"
            });
        }

        var categoryExists = await _context.Categories
            .AnyAsync(c => c.Id == request.CategoryId);

        if (!categoryExists)
        {
            return BadRequest(new
            {
                message = "Категория не найдена"
            });
        }

        var product = new Product
        {
            Name = request.Name,
            Description = request.Description,
            Price = request.Price,
            CategoryId = request.CategoryId,
            ImagePath = request.ImagePath,
            Stock = request.Stock,
            PackageQuantity = request.PackageQuantity,
            IsAvailable = request.IsAvailable
        };

        _context.Products.Add(product);

        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetById),
            new { id = product.Id },
            new ProductResponse(
                product.Id,
                product.Name,
                product.Price
            )
        );
    }
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(
    int id, UpdateProductRequest request)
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

        if (string.IsNullOrWhiteSpace(request.Name) ||
            request.Price <= 0 ||
            request.Stock < 0 ||
            request.PackageQuantity <= 0)
        {
            return BadRequest(new
            {
                message = "Некорректные данные товара"
            });
        }

        var categoryExists = await _context.Categories
            .AnyAsync(c => c.Id == request.CategoryId);

        if (!categoryExists)
        {
            return BadRequest(new
            {
                message = "Категория не найдена"
            });
        }

        product.Name = request.Name;
        product.Description = request.Description;
        product.Price = request.Price;
        product.CategoryId = request.CategoryId;
        product.ImagePath = request.ImagePath;
        product.Stock = request.Stock;
        product.PackageQuantity = request.PackageQuantity;
        product.IsAvailable = request.IsAvailable;

        await _context.SaveChangesAsync();

        return Ok(new ProductResponse(
            product.Id,
            product.Name,
            product.Price
        ));
    }
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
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

        _context.Products.Remove(product);

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Товар успешно удалён",
            id = id
        });
    }
}
