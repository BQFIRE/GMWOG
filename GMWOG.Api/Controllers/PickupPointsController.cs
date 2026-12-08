using GMWOG.Api.Models;
using GMWOG.Api.DTO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace GMWOG.Api.Controllers;

[ApiController]
[Route("api/pickup-points")]
public class PickupPointsController : ControllerBase
{
    private readonly GMWOGContext _context;

    public PickupPointsController(GMWOGContext context)
    {
        _context = context;
    }

    // Получение доступных пунктов выдачи
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetPickupPoints()
    {
        var points = await _context.PickupPoints
            .Where(p => p.IsAvailable)
            .OrderBy(p => p.Id)
            .Select(p => new PickupPointResponse(
                p.Id,
                p.Name,
                p.Address,
                p.WorkingHours,
                p.IsAvailable
            ))
            .ToListAsync();

        return Ok(points);
    }

    // Получение пункта выдачи по ID
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById(int id)
    {
        var point = await _context.PickupPoints
            .Where(p => p.Id == id && p.IsAvailable)
            .Select(p => new PickupPointResponse(
                p.Id,
                p.Name,
                p.Address,
                p.WorkingHours,
                p.IsAvailable
            ))
            .FirstOrDefaultAsync();

        if (point == null)
        {
            return NotFound(new
            {
                message = "Пункт выдачи не найден"
            });
        }

        return Ok(point);
    }

    // Получение всех пунктов администратором
    [HttpGet("all")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAll()
    {
        var points = await _context.PickupPoints
            .OrderBy(p => p.Id)
            .Select(p => new PickupPointResponse(
                p.Id,
                p.Name,
                p.Address,
                p.WorkingHours,
                p.IsAvailable
            ))
            .ToListAsync();

        return Ok(points);
    }

    // Изменение доступности пункта выдачи
    [HttpPatch("{id:int}/availability")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateAvailability(
        int id,
        [FromBody] bool isAvailable)
    {
        var point = await _context.PickupPoints
            .FirstOrDefaultAsync(p => p.Id == id);

        if (point == null)
        {
            return NotFound(new
            {
                message = "Пункт выдачи не найден"
            });
        }

        point.IsAvailable = isAvailable;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Доступность пункта выдачи изменена",
            id = point.Id,
            isAvailable = point.IsAvailable
        });
    }
}