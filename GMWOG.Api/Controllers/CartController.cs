
using GMWOG.Api.Models;
using GMWOG.Api.DTO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace GMWOG.Api.Controllers;

[ApiController]
[Route("api/cart")]
[Authorize]
public class CartController : ControllerBase
{
    private readonly GMWOGContext _context;

    public CartController(GMWOGContext context)
    {
        _context = context;
    }

    // Получение корзины
    [HttpGet]
    public async Task<IActionResult> GetCart()
    {
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        var items = await _context.CartItems
            .Where(c => c.UserId == userId)
            .Select(c => new CartItemResponse(
                c.Id,
                c.ProductId,
                c.Product.Name,
                c.Product.Price,
                c.Quantity,
                c.Product.Price * c.Quantity
            ))
            .ToListAsync();

        return Ok(new
        {
            items,
            totalPrice = items.Sum(c => c.TotalPrice)
        });
    }

    // Добавление товара в корзину
    [HttpPost]
    public async Task<IActionResult> AddItem(
        AddCartItemRequest request)
    {
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        if (request.Quantity <= 0)
        {
            return BadRequest(new
            {
                message = "Количество должно быть больше нуля"
            });
        }

        var product = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == request.ProductId);

        if (product == null)
        {
            return NotFound(new
            {
                message = "Товар не найден"
            });
        }

        if (!product.IsAvailable)
        {
            return BadRequest(new
            {
                message = "Товар недоступен"
            });
        }

        var existingItem = await _context.CartItems
            .FirstOrDefaultAsync(c =>
                c.UserId == userId &&
                c.ProductId == request.ProductId);

        long totalQuantity =
            (long)(existingItem?.Quantity ?? 0)
            + request.Quantity;

        if (totalQuantity > product.Stock)
        {
            return BadRequest(new
            {
                message = "Недостаточно товара на складе"
            });
        }

        if (existingItem != null)
        {
            existingItem.Quantity = (int)totalQuantity;
        }
        else
        {
            _context.CartItems.Add(new CartItem
            {
                UserId = userId,
                ProductId = request.ProductId,
                Quantity = request.Quantity,
                AddedAt = DateTime.UtcNow
            });
        }

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Товар добавлен в корзину"
        });
    }

    // Изменение количества товара
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateItem(
        int id,
        UpdateCartItemRequest request)
    {
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        if (request.Quantity <= 0)
        {
            return BadRequest(new
            {
                message = "Количество должно быть больше нуля"
            });
        }

        var item = await _context.CartItems
            .Include(c => c.Product)
            .FirstOrDefaultAsync(c =>
                c.Id == id &&
                c.UserId == userId);

        if (item == null)
        {
            return NotFound(new
            {
                message = "Товар в корзине не найден"
            });
        }

        if (!item.Product.IsAvailable)
        {
            return BadRequest(new
            {
                message = "Товар недоступен"
            });
        }

        if (request.Quantity > item.Product.Stock)
        {
            return BadRequest(new
            {
                message = "Недостаточно товара на складе"
            });
        }

        item.Quantity = request.Quantity;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Количество товара изменено",
            id = item.Id,
            quantity = item.Quantity,
            totalPrice = item.Product.Price * item.Quantity
        });
    }

    // Удаление одного товара из корзины
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteItem(int id)
    {
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        var item = await _context.CartItems
            .FirstOrDefaultAsync(c =>
                c.Id == id &&
                c.UserId == userId);

        if (item == null)
        {
            return NotFound(new
            {
                message = "Товар в корзине не найден"
            });
        }

        _context.CartItems.Remove(item);

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Товар удалён из корзины",
            id = item.Id
        });
    }

    // Полная очистка корзины
    [HttpDelete]
    public async Task<IActionResult> ClearCart()
    {
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        var items = await _context.CartItems
            .Where(c => c.UserId == userId)
            .ToListAsync();

        _context.CartItems.RemoveRange(items);

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Корзина успешно очищена",
            deletedCount = items.Count
        });
    }
}
