using GMWOG.Api.Models;
using GMWOG.Api.DTO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace GMWOG.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly GMWOGContext _context;
    private readonly SymmetricSecurityKey _key;

    public AuthController(
        GMWOGContext context,
        SymmetricSecurityKey key)
    {
        _context = context;
        _key = key;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(
        RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Login) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new
            {
                message = "Введите логин и пароль"
            });
        }

        var existingUser = await _context.Users
            .FirstOrDefaultAsync(u => u.Login == request.Login);

        if (existingUser != null)
        {
            return BadRequest(new
            {
                message = "Такой логин уже существует"
            });
        }

        var user = new User
        {
            Login = request.Login,
            RoleId = 1,
            CreatedAt = DateTime.UtcNow
        };

        var hasher = new PasswordHasher<User>();

        user.PasswordHash = hasher.HashPassword(
            user, request.Password);

        _context.Users.Add(user);

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Регистрация прошла успешно",
            id = user.Id,
            login = user.Login
        });
    }
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(
    LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Login) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new
            {
                message = "Введите логин и пароль"
            });
        }

        var user = await _context.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Login == request.Login);

        if (user == null)
        {
            return Unauthorized(new
            {
                message = "Неверный логин или пароль"
            });
        }

        var hasher = new PasswordHasher<User>();

        var result = hasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            request.Password);

        if (result == PasswordVerificationResult.Failed)
        {
            return Unauthorized(new
            {
                message = "Неверный логин или пароль"
            });
        }

        return Ok(new
        {
            access_token = CreateToken(user),
            token_type = "Bearer"
        });
    }
    private string CreateToken(User user)
    {
        var claims = new[]
        {
        new Claim("sub", user.Id.ToString()),
        new Claim("name", user.Login),
        new Claim("role", user.Role.Name)
    };

        var token = new JwtSecurityToken(
            issuer: "GMWOG",
            audience: "GMWOG.Api",
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: new SigningCredentials(
                _key,
                SecurityAlgorithms.HmacSha256)
        );

        return new JwtSecurityTokenHandler()
            .WriteToken(token);

    }

    [HttpGet("me")]
    [Authorize]
    public IActionResult GetMe()
    {
        return Ok(new
        {
            id = User.FindFirst("sub")?.Value,
            login = User.Identity?.Name,
            role = User.FindFirst("role")?.Value
        });
    }

    [HttpGet("admin")]
    [Authorize(Roles = "Admin")]
    public IActionResult Admin()
    {
        return Ok(new
        {
            message = "Добро пожаловать, администратор!"
        });
    }
}