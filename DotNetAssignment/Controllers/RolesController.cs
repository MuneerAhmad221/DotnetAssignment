using DotNetAssignment.Data;
using DotNetAssignment.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace DotNetAssignment.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RolesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IStringLocalizer<RolesController> _localizer;

    public RolesController(AppDbContext db, IStringLocalizer<RolesController> localizer)
    {
        _db = db;
        _localizer = localizer;
    }


    [HttpGet]
    [Authorize]
    public async Task<ActionResult<IEnumerable<Role>>> GetAll()
    {
        return Ok(await _db.Roles.ToListAsync());
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<Role>> Create(Role dto)
    {
        if (await _db.Roles.AnyAsync(r => r.Name == dto.Name))
            return Conflict(new { message = _localizer["RoleExists"] });

        _db.Roles.Add(dto);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
    }

    [HttpGet("{id:int}")]
    [Authorize]
    public async Task<ActionResult<Role>> GetById(int id)
    {
        var role = await _db.Roles.FindAsync(id);
        if (role is null) return NotFound(new { message = _localizer["RoleNotFound"] });
        return Ok(role);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, Role dto)
    {
        var role = await _db.Roles.FindAsync(id);
        if (role is null) return NotFound(new { message = _localizer["RoleNotFound"] });
        role.Name = dto.Name;
        role.Description = dto.Description;
        await _db.SaveChangesAsync();
        return Ok(role);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var role = await _db.Roles.FindAsync(id);
        if (role is null) return NotFound(new { message = _localizer["RoleNotFound"] });
        _db.Roles.Remove(role);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
