
using GMWOG.Api.Models;
using GMWOG.Api.DTO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace GMWOG.Api.Controllers;

[ApiController]
[Route("api/favorites")]
[Authorize]
public class FavoritesController : ControllerBase
{
    private readonly GMWOGContext _context;

    public FavoritesController(GMWOGContext context)
    {
        _context = context;
    }

    // Получение избранных товаров
    [HttpGet]
    public async Task<IActionResult> GetFavorites()
    {
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        var favorites = await _context.Favorites
            .Where(f => f.UserId == userId)
            .OrderByDescending(f => f.AddedAt)
            .Select(f => new FavoriteResponse(
                f.Id,
                f.ProductId,
                f.Product.Name,
                f.Product.Price,
                f.Product.ImagePath,
                f.Product.IsAvailable,
                f.AddedAt
            ))
            .ToListAsync();

        return Ok(favorites);
    }

    // Добавление товара в избранное
    [HttpPost("{productId:int}")]
    public async Task<IActionResult> AddFavorite(
        int productId)
    {
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        var product = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == productId);

        if (product == null)
        {
            return NotFound(new
            {
                message = "Товар не найден"
            });
        }

        var exists = await _context.Favorites
            .AnyAsync(f =>
                f.UserId == userId &&
                f.ProductId == productId);

        if (exists)
        {
            return BadRequest(new
            {
                message = "Товар уже находится в избранном"
            });
        }

        var favorite = new Favorite
        {
            UserId = userId,
            ProductId = productId,
            AddedAt = DateTime.UtcNow
        };

        _context.Favorites.Add(favorite);

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Товар добавлен в избранное",
            id = favorite.Id,
            productId = favorite.ProductId
        });
    }

    // Удаление товара из избранного
    [HttpDelete("{productId:int}")]
    public async Task<IActionResult> DeleteFavorite(
        int productId)
    {
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        var favorite = await _context.Favorites
            .FirstOrDefaultAsync(f =>
                f.UserId == userId &&
                f.ProductId == productId);

        if (favorite == null)
        {
            return NotFound(new
            {
                message = "Товар не найден в избранном"
            });
        }

        _context.Favorites.Remove(favorite);

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Товар удалён из избранного"
        });
    }
}
