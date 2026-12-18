using FormBuilder.Common.Interfaces;
using Microsoft.AspNetCore.Mvc;
namespace FormBuilder.Web.Controllers;
public sealed class HomeController(IFormService forms) : Controller
{
    public async Task<IActionResult> Index(string? q) => View(await forms.ListAsync(q, published: true));
    public IActionResult Error() => View();
}
