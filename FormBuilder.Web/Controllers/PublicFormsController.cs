using System.Security.Claims;
using System.Text.Json;
using FormBuilder.Common.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace FormBuilder.Web.Controllers;

[Route("f")]
public sealed class PublicFormsController(IFormService forms) : Controller
{
    [AllowAnonymous, HttpGet("{slug}")]
    public async Task<IActionResult> Fill(string slug)
    {
        var form = await forms.FindBySlugAsync(slug);
        return form is null || !form.IsPublished ? NotFound() : View(form);
    }
    [AllowAnonymous, HttpGet("/embed/{slug}")]
    public async Task<IActionResult> Embed(string slug)
    {
        var form = await forms.FindBySlugAsync(slug);
        if (form is null || !form.IsPublished) return NotFound();
        ViewData["EmbedMode"] = true;
        // Public embed can be framed by external websites; admin pages use self-only CSP.
        Response.Headers["Content-Security-Policy"] = "frame-ancestors *";
        return View("Fill", form);
    }

    // Embedded public forms can be used without third-party cookies in strict browsers.
    // Origin check and per-IP rate limiting apply to this anonymous-only endpoint.
    [AllowAnonymous, IgnoreAntiforgeryToken, EnableRateLimiting("embedded-submissions")]
    [HttpPost("/embed/{slug}/submit")]
    public async Task<IActionResult> EmbedSubmit(string slug, [FromBody] SubmitPayload? payload)
    {
        var origin = Request.Headers["Origin"].ToString();
        var ownOrigin = $"{Request.Scheme}://{Request.Host}";
        if (!string.Equals(origin, ownOrigin, StringComparison.OrdinalIgnoreCase))
            return StatusCode(StatusCodes.Status403Forbidden,
                new { success = false, error = "Invalid submission origin." });
        // Avoid third-party cookie reliance; authenticated single-submission forms are not embeddable.
        var form = await forms.FindBySlugAsync(slug);
        if (form is null || !form.IsPublished || !form.AllowMultipleResponses)
            return BadRequest(new { success = false, error = "This form cannot be submitted in an embed." });
        if (payload?.Answers is null)
            return BadRequest(new { success = false, error = "No answers supplied." });
        var result = await forms.SubmitAsync(slug, payload.Answers, userId: null);
        return result.Success ? Ok(new { success = true, submissionId = result.Value!.Id })
            : BadRequest(new { success = false, error = result.Error, fieldErrors = result.FieldErrors });
    }

    [AllowAnonymous, HttpPost("{slug}/submit")]
    public async Task<IActionResult> Submit(string slug, [FromBody] SubmitPayload? payload)
    {
        if (payload?.Answers is null) return BadRequest(new { success = false, error = "No answers supplied." });
        int? id = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var parsed) ? parsed : null;
        var result = await forms.SubmitAsync(slug, payload.Answers, id);
        return result.Success ? Ok(new { success = true, submissionId = result.Value!.Id })
            : BadRequest(new { success = false, error = result.Error, fieldErrors = result.FieldErrors });
    }
    public sealed class SubmitPayload
    {
        public Dictionary<string, JsonElement> Answers { get; set; } = new();
    }
}
