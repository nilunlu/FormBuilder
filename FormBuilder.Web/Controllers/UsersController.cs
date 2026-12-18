using System.Security.Claims;
using FormBuilder.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace FormBuilder.Web.Controllers;

[Authorize(Roles = "Admin")]
[Route("admin/users")]
public sealed class UsersController(UserManager<AppUser> users) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var all = await users.Users.OrderBy(x => x.Id).ToListAsync();
        var list = new List<UserRow>();
        foreach (var user in all)
            list.Add(new UserRow(user.Id, user.FullName, user.Email ?? "", (await users.GetRolesAsync(user)).FirstOrDefault() ?? "User"));
        return View(list);
    }
    [HttpPost("{id:int}/role")]
    public async Task<IActionResult> ChangeRole(int id, [FromBody] ChangeRoleRequest? request)
    {
        if (request?.Role is not ("Admin" or "Creator" or "User")) return BadRequest(new { error = "Invalid role." });
        var current = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (current == id.ToString() && request.Role != "Admin")
            return BadRequest(new { error = "You cannot demote your own account." });
        var target = await users.FindByIdAsync(id.ToString());
        if (target is null) return NotFound();
        var roles = await users.GetRolesAsync(target);
        if (roles.Contains(request.Role)) return Ok(new { success = true });
        var admins = await users.GetUsersInRoleAsync("Admin");
        if (roles.Contains("Admin") && admins.Count <= 1)
            return BadRequest(new { error = "At least one administrator is required." });
        if (roles.Count > 0)
        {
            var removed = await users.RemoveFromRolesAsync(target, roles);
            if (!removed.Succeeded) return BadRequest(new { error = "Could not change role." });
        }
        var added = await users.AddToRoleAsync(target, request.Role);
        return added.Succeeded ? Ok(new { success = true }) : BadRequest(new { error = "Could not assign role." });
    }
    public sealed record UserRow(int Id, string Name, string Email, string Role);
    public sealed class ChangeRoleRequest { public string Role { get; set; } = "User"; }
}
