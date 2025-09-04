using DotNetAssignment.Data;
using DotNetAssignment.Models;
using DotNetAssignment.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace DotNetAssignment.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IAuthService _auth;
    private readonly IStringLocalizer<AuthController> _localizer;

    public AuthController(AppDbContext db, IAuthService auth, IStringLocalizer<AuthController> localizer)
    {
        _db = db;
        _auth = auth;
        _localizer = localizer;
    }


    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] User dto)
    {
        if (await _db.Users.AnyAsync(u => u.Username == dto.Username || u.Email == dto.Email))
            return Conflict(new { message = _localizer["UserExists"] });

        dto.PasswordHash = await _auth.HashPassword(dto.PasswordHash);
        _db.Users.Add(dto);
        await _db.SaveChangesAsync();
        return Ok(new { message = _localizer["Registered"] });
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest req)
    {
        var tokens = await _auth.LoginAsync(req.UsernameOrEmail, req.Password);
        if (tokens is null) return Unauthorized(new { message = _localizer["InvalidCredentials"] });
        return Ok(tokens);
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponse>> Refresh([FromBody] AuthResponse req)
    {
        var tokens = await _auth.RefreshAsync(req.RefreshToken);
        if (tokens is null) return Unauthorized(new { message = _localizer["InvalidRefresh"] });
        return Ok(tokens);
    }
}
