
using GMWOG.Api.Models;
using GMWOG.Api.DTO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Data;

namespace GMWOG.Api.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly GMWOGContext _context;

    public OrdersController(GMWOGContext context)
    {
        _context = context;
    }

    // 1. Оформление заказа
    [HttpPost]
    public async Task<IActionResult> Create(
        CreateOrderRequest request)
    {
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        if (request.DeliveryMethod != "Delivery" &&
            request.DeliveryMethod != "Pickup")
        {
            return BadRequest(new
            {
                message = "Некорректный способ доставки"
            });
        }

        if (request.DeliveryMethod == "Delivery" &&
            (string.IsNullOrWhiteSpace(request.DeliveryAddress) ||
             request.PickupPointId != null))
        {
            return BadRequest(new
            {
                message = "Укажите адрес доставки без пункта выдачи"
            });
        }

        if (request.DeliveryAddress?.Length > 500)
        {
            return BadRequest(new
            {
                message = "Адрес не должен превышать 500 символов"
            });
        }

        if (request.DeliveryMethod == "Pickup" &&
            (request.PickupPointId == null ||
             request.DeliveryAddress != null))
        {
            return BadRequest(new
            {
                message = "Выберите пункт выдачи без адреса доставки"
            });
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        // Проверяем существование и доступность ПВЗ
        if (request.DeliveryMethod == "Pickup")
        {
            var pickupExists = await _context.PickupPoints
                .AnyAsync(p =>
                    p.Id == request.PickupPointId &&
                    p.IsAvailable);

            if (!pickupExists)
            {
                return BadRequest(new
                {
                    message = "Пункт выдачи не найден или недоступен"
                });
            }
        }

        // Получаем корзину пользователя
        var cartItems = await _context.CartItems
            .Include(c => c.Product)
            .Where(c => c.UserId == userId)
            .ToListAsync();

        if (cartItems.Count == 0)
        {
            return BadRequest(new
            {
                message = "Корзина пуста"
            });
        }

        // Проверяем наличие товаров
        foreach (var group in cartItems.GroupBy(c => c.ProductId))
        {
            var product = group.First().Product;

            if (!product.IsAvailable)
            {
                return BadRequest(new
                {
                    message = $"Товар {product.Name} недоступен"
                });
            }

            if (group.Any(c => c.Quantity <= 0) ||
                group.Sum(c => (long)c.Quantity) > product.Stock)
            {
                return BadRequest(new
                {
                    message = $"Недостаточно товара: {product.Name}"
                });
            }
        }

        // Рассчитываем стоимость заказа
        decimal totalAmount = cartItems.Sum(c =>
            c.Product.Price * c.Quantity);

        if (totalAmount <= 0)
        {
            return BadRequest(new
            {
                message = "Некорректная сумма заказа"
            });
        }

        // Проверяем минимальную сумму доставки
        if (request.DeliveryMethod == "Delivery" &&
            totalAmount <= 600)
        {
            return BadRequest(new
            {
                message = "Сумма доставки должна превышать 600 рублей"
            });
        }

        // Создаём заказ
        var order = new Order
        {
            UserId = userId,
            StatusId = 1,
            CreatedAt = DateTime.UtcNow,
            TotalAmount = totalAmount,
            DeliveryMethod = request.DeliveryMethod,
            DeliveryAddress = request.DeliveryAddress?.Trim(),
            PickupPointId = request.PickupPointId
        };

        _context.Orders.Add(order);

        await _context.SaveChangesAsync();

        // Создаём позиции заказа и списываем товары
        foreach (var group in cartItems.GroupBy(c => c.ProductId))
        {
            var product = group.First().Product;
            int quantity = group.Sum(c => c.Quantity);

            var orderItem = new OrderItem
            {
                OrderId = order.Id,
                ProductId = product.Id,
                Quantity = quantity,
                PurchasePrice = product.Price
            };

            _context.OrderItems.Add(orderItem);

            product.Stock -= quantity;
        }

        // Очищаем корзину
        _context.CartItems.RemoveRange(cartItems);

        await _context.SaveChangesAsync();

        // Подтверждаем транзакцию
        await transaction.CommitAsync();

        return CreatedAtAction(
            nameof(GetById),
            new { id = order.Id },
            new
            {
                message = "Заказ успешно оформлен",
                id = order.Id,
                totalAmount = order.TotalAmount
            });
    }

    // 2. Получение своих заказов
    [HttpGet]
    public async Task<IActionResult> GetMyOrders()
    {
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        var orders = await _context.Orders
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new OrderResponse(
                o.Id,
                o.UserId,
                o.StatusId,
                o.Status.Name,
                o.CreatedAt,
                o.TotalAmount,
                o.DeliveryMethod,
                o.DeliveryAddress,
                o.PickupPointId,
                o.OrderItems.Select(i =>
                    new OrderItemResponse(
                        i.Id,
                        i.ProductId,
                        i.Product.Name,
                        i.Quantity,
                        i.PurchasePrice,
                        i.PurchasePrice * i.Quantity
                    )).ToList()
            ))
            .ToListAsync();

        return Ok(orders);
    }

    // 3. Получение заказа по ID
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        bool isAdmin = User.IsInRole("Admin");

        var order = await _context.Orders
            .Where(o =>
                o.Id == id &&
                (o.UserId == userId || isAdmin))
            .Select(o => new OrderResponse(
                o.Id,
                o.UserId,
                o.StatusId,
                o.Status.Name,
                o.CreatedAt,
                o.TotalAmount,
                o.DeliveryMethod,
                o.DeliveryAddress,
                o.PickupPointId,
                o.OrderItems.Select(i =>
                    new OrderItemResponse(
                        i.Id,
                        i.ProductId,
                        i.Product.Name,
                        i.Quantity,
                        i.PurchasePrice,
                        i.PurchasePrice * i.Quantity
                    )).ToList()
            ))
            .FirstOrDefaultAsync();

        if (order == null)
        {
            return NotFound(new
            {
                message = "Заказ не найден"
            });
        }

        return Ok(order);
    }

    // 4. Получение всех заказов администратором
    [HttpGet("all")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAllOrders()
    {
        var orders = await _context.Orders
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new OrderResponse(
                o.Id,
                o.UserId,
                o.StatusId,
                o.Status.Name,
                o.CreatedAt,
                o.TotalAmount,
                o.DeliveryMethod,
                o.DeliveryAddress,
                o.PickupPointId,
                o.OrderItems.Select(i =>
                    new OrderItemResponse(
                        i.Id,
                        i.ProductId,
                        i.Product.Name,
                        i.Quantity,
                        i.PurchasePrice,
                        i.PurchasePrice * i.Quantity
                    )).ToList()
            ))
            .ToListAsync();

        return Ok(orders);
    }

    // 5. Изменение статуса заказа
    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateStatus(
        int id,
        UpdateOrderStatusRequest request)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var order = await _context.Orders
            .Include(o => o.OrderItems)
            .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
        {
            return NotFound(new
            {
                message = "Заказ не найден"
            });
        }

        // Проверяем существование статуса
        var status = await _context.OrderStatuses
            .FirstOrDefaultAsync(s =>
                s.Id == request.StatusId);

        if (status == null)
        {
            return BadRequest(new
            {
                message = "Статус не найден"
            });
        }

        // Защита от повторного изменения
        if (order.StatusId == request.StatusId)
        {
            return Ok(new
            {
                message = "Статус уже установлен"
            });
        }

        // Завершённые и отменённые заказы не изменяем
        if (order.StatusId == 5 || order.StatusId == 6)
        {
            return BadRequest(new
            {
                message = "Заказ уже завершён или отменён"
            });
        }

        // Проверяем допустимость перехода статуса
        bool allowed =
            request.StatusId == 6 ||
            (order.StatusId == 1 &&
             request.StatusId == 2) ||
            (order.StatusId == 2 &&
             request.StatusId == 3 &&
             order.DeliveryMethod == "Delivery") ||
            (order.StatusId == 2 &&
             request.StatusId == 4 &&
             order.DeliveryMethod == "Pickup") ||
            ((order.StatusId == 3 ||
              order.StatusId == 4) &&
             request.StatusId == 5);

        if (!allowed)
        {
            return BadRequest(new
            {
                message = "Недопустимый переход статуса"
            });
        }

        // Возвращаем товары на склад при отмене
        if (request.StatusId == 6)
        {
            foreach (var item in order.OrderItems)
            {
                item.Product.Stock += item.Quantity;
            }
        }

        order.StatusId = request.StatusId;

        await _context.SaveChangesAsync();

        await transaction.CommitAsync();

        return Ok(new
        {
            message = "Статус заказа изменён",
            id = order.Id,
            statusId = status.Id,
            statusName = status.Name
        });
    }
}
