using System.Security.Claims;
using FormBuilder.Common.Interfaces;
using FormBuilder.Data.Entities;
using FormBuilder.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
namespace FormBuilder.Web.Controllers;

[Route("account")]
public sealed class AccountController(UserManager<AppUser> users, SignInManager<AppUser> signIn,
    IWebHostEnvironment environment, IFormService forms) : Controller
{
    [HttpGet("register"), AllowAnonymous]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost("register"), AllowAnonymous]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var email = model.Email.Trim().ToLowerInvariant();
        var user = new AppUser { FullName = model.FullName.Trim(), Email = email, UserName = email };
        var result = await users.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
            return View(model);
        }
        // Development convenience only: first account is Admin. Never do this in production.
        var role = "Creator";
        if (environment.IsDevelopment() && (await users.GetUsersInRoleAsync("Admin")).Count == 0)
            role = "Admin";
        var roleResult = await users.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
        {
            foreach (var error in roleResult.Errors) ModelState.AddModelError("", error.Description);
            return View(model);
        }
        await signIn.SignInAsync(user, isPersistent: false);
        return Redirect(role == "Admin" ? "/admin" : "/studio");
    }

    [HttpGet("login"), AllowAnonymous]
    public IActionResult Login(string? returnUrl = null) => View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost("login"), AllowAnonymous]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await users.FindByEmailAsync(model.Email.Trim());
        if (user is not null)
        {
            var result = await signIn.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);
            if (result.Succeeded)
            {
                if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                    return LocalRedirect(model.ReturnUrl);
                return Redirect(await users.IsInRoleAsync(user, "Admin") ? "/admin" :
                    await users.IsInRoleAsync(user, "Creator") ? "/studio" : "/");
            }
        }
        ModelState.AddModelError("", "Invalid email or password.");
        return View(model);
    }

    [Authorize, HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return Redirect("/");
    }
    [Authorize, HttpGet("profile")]
    public async Task<IActionResult> Profile()
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        return View(new ProfileViewModel { FullName = user.FullName, Email = user.Email ?? "" });
    }
    [Authorize, HttpPost("profile")]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        user.FullName = model.FullName.Trim();
        var result = await users.UpdateAsync(user);
        if (!result.Succeeded)
            foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
        else ViewBag.Saved = true;
        model.Email = user.Email ?? "";
        return View(model);
    }
    [Authorize, HttpGet("my-responses")]
    public async Task<IActionResult> MyResponses()
    {
        var id = users.GetUserId(User);
        if (!int.TryParse(id, out var userId)) return Challenge();
        return View(await forms.GetUserResponsesAsync(userId));
    }
    [HttpGet("denied")]
    public IActionResult Denied() => View();
}
