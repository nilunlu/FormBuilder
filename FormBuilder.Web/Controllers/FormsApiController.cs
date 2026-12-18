using System.Security.Claims;
using FormBuilder.Common.Interfaces;
using FormBuilder.Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace FormBuilder.Web.Controllers;

[ApiController]
[Route("api/forms")]
[Authorize(Roles = "Admin,Creator")]
public sealed class FormsApiController(IFormService forms) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] FormWriteRequest request)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return Unauthorized();
        var result = await forms.CreateAsync(request, id);
        return result.Success ? Ok(result) : BadRequest(result);
    }
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] FormWriteRequest request)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Unauthorized();
        if (await forms.FindForManagementAsync(id, userId, User.IsInRole("Admin")) is null) return NotFound();
        var result = await forms.UpdateAsync(id, request, userId, User.IsInRole("Admin"));
        return result.Success ? Ok(result) : BadRequest(result);
    }
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Unauthorized();
        return await forms.DeleteAsync(id, userId, User.IsInRole("Admin"))
            ? Ok(new { success = true }) : NotFound();
    }
}
