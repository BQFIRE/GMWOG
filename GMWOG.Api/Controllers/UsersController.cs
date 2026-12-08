
using GMWOG.Api.Models;
using GMWOG.Api.DTO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Data;

namespace GMWOG.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly GMWOGContext _context;

    public UsersController(GMWOGContext context)
    {
        _context = context;
    }

    // 1. Получение своего профиля
    [HttpGet("me")]
    public async Task<IActionResult> GetMe()
    {
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        var user = await _context.Users
            .Where(u => u.Id == userId)
            .Select(u => new UserResponse(
                u.Id,
                u.Login,
                u.RoleId,
                u.Role.Name,
                u.CreatedAt
            ))
            .FirstOrDefaultAsync();

        if (user == null)
        {
            return NotFound(new
            {
                message = "Пользователь не найден"
            });
        }

        return Ok(user);
    }

    // 2. Редактирование своего профиля
    [HttpPut("me")]
    public async Task<IActionResult> UpdateMe(
        UpdateUserRequest request)
    {
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
        {
            return Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(request.Login))
        {
            return BadRequest(new
            {
                message = "Логин не может быть пустым"
            });
        }

        string login = request.Login.Trim();

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            return NotFound(new
            {
                message = "Пользователь не найден"
            });
        }

        var loginExists = await _context.Users
            .AnyAsync(u =>
                u.Login == login &&
                u.Id != userId);

        if (loginExists)
        {
            return Conflict(new
            {
                message = "Этот логин уже занят"
            });
        }

        user.Login = login;

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return Ok(new
        {
            message = "Профиль успешно обновлён",
            id = user.Id,
            login = user.Login
        });
    }

    // 3. Получение всех пользователей
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAll()
    {
        var users = await _context.Users
            .OrderBy(u => u.Id)
            .Select(u => new UserResponse(
                u.Id,
                u.Login,
                u.RoleId,
                u.Role.Name,
                u.CreatedAt
            ))
            .ToListAsync();

        return Ok(users);
    }

    // 4. Получение пользователя по ID
    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetById(int id)
    {
        var user = await _context.Users
            .Where(u => u.Id == id)
            .Select(u => new UserResponse(
                u.Id,
                u.Login,
                u.RoleId,
                u.Role.Name,
                u.CreatedAt
            ))
            .FirstOrDefaultAsync();

        if (user == null)
        {
            return NotFound(new
            {
                message = "Пользователь не найден"
            });
        }

        return Ok(user);
    }

    // 5. Изменение роли пользователя
    [HttpPatch("{id:int}/role")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateRole(
        int id,
        UpdateUserRoleRequest request)
    {
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int adminId))
        {
            return Unauthorized();
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        // Проверяем актуальную роль администратора в БД
        var isAdmin = await _context.Users
            .AnyAsync(u =>
                u.Id == adminId &&
                u.Role.Name == "Admin");

        if (!isAdmin)
        {
            return Forbid();
        }

        // Запрещаем администратору менять свою роль
        if (adminId == id)
        {
            return BadRequest(new
            {
                message = "Нельзя изменить собственную роль"
            });
        }

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user == null)
        {
            return NotFound(new
            {
                message = "Пользователь не найден"
            });
        }

        var role = await _context.Roles
            .FirstOrDefaultAsync(r =>
                r.Id == request.RoleId &&
                (r.Name == "User" || r.Name == "Admin"));

        if (role == null)
        {
            return BadRequest(new
            {
                message = "Роль не найдена или недопустима"
            });
        }

        user.RoleId = role.Id;

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return Ok(new
        {
            message = "Роль пользователя изменена",
            id = user.Id,
            roleId = role.Id,
            roleName = role.Name
        });
    }
}
