using System.Security.Claims;
using ISPSN.Application.Account;
using ISPSN.Domain.Exceptions;
using ISPSN.Infrastructure.Identity;
using ISPSN.Web.Models.Account;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ISPSN.Web.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly AccountService _accountService;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        SignInManager<ApplicationUser> signInManager,
        AccountService accountService,
        ILogger<AccountController> logger)
    {
        _signInManager = signInManager;
        _accountService = accountService;
        _logger = logger;
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new LoginInputModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Login(LoginInputModel input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        // The user name is the e-mail address. The e-mail and password are never logged.
        var result = await _signInManager.PasswordSignInAsync(
            input.Email, input.Password, isPersistent: false, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            // Only local URLs are allowed, to prevent an open redirect.
            if (Url.IsLocalUrl(input.ReturnUrl))
            {
                return LocalRedirect(input.ReturnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        if (result.IsLockedOut)
        {
            _logger.LogWarning("Login refused: account is locked out.");
            ModelState.AddModelError(string.Empty,
                "This account is locked because of too many failed attempts. Try again in 5 minutes.");
            return View(input);
        }

        _logger.LogWarning("Failed login attempt.");
        ModelState.AddModelError(string.Empty, "Invalid e-mail or password.");
        return View(input);
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    // UC11 (FR-37): any logged-in user; the global filter requires login.
    [HttpGet]
    public IActionResult ChangePassword()
    {
        return View(new ChangePasswordInputModel());
    }

    [HttpPost]
    public async Task<IActionResult> ChangePassword(ChangePasswordInputModel input)
    {
        if (!ModelState.IsValid)
        {
            ClearPasswords(input);
            return View(input);
        }

        try
        {
            await _accountService.ChangePasswordAsync(input.CurrentPassword, input.NewPassword);
        }
        catch (DomainRuleException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            _logger.LogWarning("Password change failed for user {UserId}.",
                User.FindFirstValue(ClaimTypes.NameIdentifier));
            ClearPasswords(input);
            return View(input);
        }

        // The security stamp changed, so the cookie is renewed to keep this session valid.
        var user = await _signInManager.UserManager.GetUserAsync(User);
        if (user is not null)
        {
            await _signInManager.RefreshSignInAsync(user);
        }

        _logger.LogInformation("Password changed for user {UserId}.",
            User.FindFirstValue(ClaimTypes.NameIdentifier));
        TempData["Success"] = "Your password has been changed.";
        return RedirectToAction(nameof(ChangePassword));
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    // Passwords are never sent back to the browser after a POST.
    private static void ClearPasswords(ChangePasswordInputModel input)
    {
        input.CurrentPassword = string.Empty;
        input.NewPassword = string.Empty;
        input.ConfirmNewPassword = string.Empty;
    }
}
