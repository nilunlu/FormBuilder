using System.Text;
using System.Security.Claims;
using System.Text.Json;
using FormBuilder.Common.Interfaces;
using FormBuilder.Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace FormBuilder.Web.Controllers;

[Authorize(Roles = "Admin,Creator")]
[Route("admin")]
[Route("studio")]
public sealed class AdminController(IFormService forms) : Controller
{
    private int CurrentUserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    private bool IsAdministrator => User.IsInRole("Admin");
    private int? OwnerFilter => IsAdministrator ? null : CurrentUserId;

    [HttpGet("")]
    public async Task<IActionResult> Index() => View(await forms.ListAsync(creatorId: OwnerFilter));
    [HttpGet("forms")]
    public async Task<IActionResult> Forms(string? q) => View(await forms.ListAsync(q, creatorId: OwnerFilter));
    [HttpGet("editor/{id:int?}")]
    public async Task<IActionResult> Editor(int? id)
    {
        if (id is null) return View(null);
        var record = await forms.FindForManagementAsync(id.Value, CurrentUserId, IsAdministrator);
        return record is null ? NotFound() : View(record);
    }
    [HttpGet("forms/{id:int}/responses")]
    public async Task<IActionResult> Responses(int id)
    {
        var form = await forms.FindForManagementAsync(id, CurrentUserId, IsAdministrator);
        if (form is null) return NotFound();
        ViewBag.Form = form;
        return View(await forms.GetResponsesAsync(id));
    }
    [HttpGet("forms/{id:int}/share")]
    public async Task<IActionResult> Share(int id)
    {
        var form = await forms.FindForManagementAsync(id, CurrentUserId, IsAdministrator);
        if (form is null) return NotFound();
        return View(form);
    }
    [HttpGet("forms/{id:int}/export")]
    public async Task<IActionResult> Export(int id)
    {
        var form = await forms.FindForManagementAsync(id, CurrentUserId, IsAdministrator);
        if (form is null) return NotFound();
        var responses = await forms.GetResponsesAsync(id);
        var fields = new List<string>();
        try
        {
            using var doc = JsonDocument.Parse(form.DefinitionJson);
            if (doc.RootElement.TryGetProperty("fields", out var items) || doc.RootElement.TryGetProperty("Fields", out items))
                foreach (var field in items.EnumerateArray())
                    if (field.TryGetProperty("id", out var key) || field.TryGetProperty("Id", out key))
                        fields.Add(key.GetString() ?? "");
        }
        catch (JsonException) { /* Existing records may be malformed; CSV export remains available. */ }
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", new[] { "ResponseId", "UserEmail", "SubmittedAt" }.Concat(fields).Select(EscapeCsv)));
        foreach (var response in responses)
        {
            var values = new Dictionary<string, string>();
            try
            {
                using var doc = JsonDocument.Parse(response.AnswersJson);
                foreach (var item in doc.RootElement.EnumerateObject())
                    values[item.Name] = item.Value.ToString();
            }
            catch (JsonException) { }
            sb.AppendLine(string.Join(",", new[]
                { response.Id.ToString(), response.UserEmail ?? "Guest", response.SubmittedAt.ToString("u") }
                .Concat(fields.Select(f => values.GetValueOrDefault(f, ""))).Select(EscapeCsv)));
        }
        return File(new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray(),
            "text/csv", $"form-{id}-responses.csv");
    }
    private static string EscapeCsv(string? s)
    {
        s ??= "";
        // Avoid spreadsheet formula injection when opening exported CSVs.
        if (s.Length > 0 && "=+-@".Contains(s[0])) s = "'" + s;
        return "\"" + s.Replace("\"", "\"\"") + "\"";
    }
}
