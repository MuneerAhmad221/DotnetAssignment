using DotNetAssignment.Data;
using DotNetAssignment.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using System.Data;
using Microsoft.Data.Sqlite;

namespace DotNetAssignment.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ILogger<UsersController> _logger;
    private readonly IConfiguration _config;

    private readonly IStringLocalizer<UsersController> _localizer;

    public UsersController(AppDbContext db,
        ILogger<UsersController> logger,
        IStringLocalizer<UsersController> localizer,
        IConfiguration config)
    {
        _db = db;
        _logger = logger;
        _localizer = localizer;
        _config = config;
    }


    [HttpGet]
    [Authorize]
    public async Task<ActionResult<IEnumerable<User>>> GetAll()
    {
        var users = await _db.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role).ToListAsync();
        return Ok(users);
    }

    [HttpGet("{id:int}")]
    [Authorize]
    public async Task<ActionResult<User>> Get(int id)
    {
        var user = await _db.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role).FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound(new { message = _localizer["UserNotFound"] });
        return Ok(user);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<User>> Create(User dto)
    {
        if (await _db.Users.AnyAsync(u => u.Username == dto.Username || u.Email == dto.Email))
            return Conflict(new { message = _localizer["UserExists"] });

        _db.Users.Add(dto);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = dto.Id }, dto);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, User dto)
    {
        var user = await _db.Users.FindAsync(id);
        if (user is null) return NotFound(new { message = _localizer["UserNotFound"] });

        user.Username = dto.Username;
        user.Email = dto.Email;
        await _db.SaveChangesAsync();
        return Ok(user);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user is null) return NotFound(new { message = _localizer["UserNotFound"] });
        _db.Users.Remove(user);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // Assign role
    [HttpPost("{id:int}/roles/{roleName}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> AddRole(int id, string roleName)
    {
        var user = await _db.Users.Include(u => u.UserRoles).FirstOrDefaultAsync(u => u.Id == id);
        var role = await _db.Roles.FirstOrDefaultAsync(r => r.Name == roleName);
        if (user is null || role is null) return NotFound(new { message = _localizer["UserOrRoleMissing"] });

        if (!user.UserRoles.Any(ur => ur.RoleId == role.Id))
        {
            user.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = role.Id });
            await _db.SaveChangesAsync();
        }
        return Ok(new { message = _localizer["RoleAssigned"] });
    }

    // Example ADO.NET endpoint to demonstrate raw SQL (complex query)
    [HttpGet("stats")]
    [Authorize(Roles = "Admin")]
    public IActionResult GetUserRoleCounts()
    {
        var connString = _config.GetConnectionString("Default")!;
        using var conn = new SqliteConnection(connString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT r.Name AS Role, COUNT(ur.UserId) AS UserCount
            FROM Roles r
            LEFT JOIN UserRoles ur ON r.Id = ur.RoleId
            GROUP BY r.Name
            ORDER BY r.Name;";
        using var reader = cmd.ExecuteReader();
        var results = new List<object>();
        while (reader.Read())
        {
            results.Add(new { Role = reader.GetString(0), UserCount = reader.GetInt32(1) });
        }
        return Ok(results);
    }
}
