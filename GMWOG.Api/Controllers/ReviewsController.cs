
using GMWOG.Api.Models;
using GMWOG.Api.DTO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace GMWOG.Api.Controllers;

[ApiController]
[Route("api/reviews")]
[Authorize]
public class ReviewsController : ControllerBase
{
    private readonly GMWOGContext _context;

    public ReviewsController(GMWOGContext context)
    {
        _context = context;
    }

    // Получение отзывов о товаре
    [HttpGet("product/{productId:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetProductReviews(
        int productId)
    {
        var productExists = await _context.Products
            .AnyAsync(p => p.Id == productId);

        if (!productExists)
        {
            return NotFound(new
            {
                message = "Товар не найден"
            });
        }

        var reviews = await _context.Reviews
            .Where(r => r.ProductId == productId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new ReviewResponse(
                r.Id,
                r.UserId,
                r.User.Login,
                r.ProductId,
                r.Product.Name,
                r.Rating,
                r.Comment,
                r.CreatedAt
            ))
            .ToListAsync();

        return Ok(new
        {
            productId,
            averageRating = reviews.Count == 0
                ? 0
                : Math.Round(
                    reviews.Average(r => r.Rating), 2),
            reviewsCount = reviews.Count,
            reviews
        });
    }

    // Получение своих отзывов
    [HttpGet("my")]
    public async Task<IActionResult> GetMyReviews()
    {
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        var reviews = await _context.Reviews
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new ReviewResponse(
                r.Id,
                r.UserId,
                r.User.Login,
                r.ProductId,
                r.Product.Name,
                r.Rating,
                r.Comment,
                r.CreatedAt
            ))
            .ToListAsync();

        return Ok(reviews);
    }

    // Добавление отзыва
    [HttpPost]
    public async Task<IActionResult> CreateReview(
        CreateReviewRequest request)
    {
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        if (request.Rating < 1 || request.Rating > 5)
        {
            return BadRequest(new
            {
                message = "Оценка должна быть от 1 до 5"
            });
        }

        if (string.IsNullOrWhiteSpace(request.Comment))
        {
            return BadRequest(new
            {
                message = "Комментарий не может быть пустым"
            });
        }

        var productExists = await _context.Products
            .AnyAsync(p => p.Id == request.ProductId);

        if (!productExists)
        {
            return NotFound(new
            {
                message = "Товар не найден"
            });
        }

        var reviewExists = await _context.Reviews
            .AnyAsync(r =>
                r.UserId == userId &&
                r.ProductId == request.ProductId);

        if (reviewExists)
        {
            return BadRequest(new
            {
                message = "Вы уже оставили отзыв на этот товар"
            });
        }

        var review = new Review
        {
            UserId = userId,
            ProductId = request.ProductId,
            Rating = request.Rating,
            Comment = request.Comment.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _context.Reviews.Add(review);

        await _context.SaveChangesAsync();

        return StatusCode(201, new
        {
            message = "Отзыв успешно добавлен",
            id = review.Id
        });
    }

    // Редактирование своего отзыва
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateReview(
        int id,
        UpdateReviewRequest request)
    {
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        if (request.Rating < 1 || request.Rating > 5)
        {
            return BadRequest(new
            {
                message = "Оценка должна быть от 1 до 5"
            });
        }

        if (string.IsNullOrWhiteSpace(request.Comment))
        {
            return BadRequest(new
            {
                message = "Комментарий не может быть пустым"
            });
        }

        var review = await _context.Reviews
            .FirstOrDefaultAsync(r =>
                r.Id == id &&
                r.UserId == userId);

        if (review == null)
        {
            return NotFound(new
            {
                message = "Отзыв не найден"
            });
        }

        review.Rating = request.Rating;
        review.Comment = request.Comment.Trim();

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Отзыв успешно изменён",
            id = review.Id
        });
    }

    // Удаление отзыва
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteReview(int id)
    {
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        var review = await _context.Reviews
            .FirstOrDefaultAsync(r => r.Id == id);

        if (review == null)
        {
            return NotFound(new
            {
                message = "Отзыв не найден"
            });
        }

        if (review.UserId != userId &&
            !User.IsInRole("Admin"))
        {
            return Forbid();
        }

        _context.Reviews.Remove(review);

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Отзыв успешно удалён"
        });
    }
}
