using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Makany.Domain.Common;
using Makany.Domain.Entities;
using Makany.Web.Services;
using Makany.Web.Services.Email;
using Makany.Web.ViewModels.Account;
using Makany.Web.Resources;

namespace Makany.Web.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly ILeadService _leads;
    private readonly IEmailSender _email;
    private readonly ILogger<AccountController> _logger;

    public AccountController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn,
        ILeadService leads, IEmailSender email, ILogger<AccountController> logger)
    {
        _users = users;
        _signIn = signIn;
        _leads = leads;
        _email = email;
        _logger = logger;
    }

    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _users.FindByEmailAsync(model.Email.Trim());
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, Strings.Get("Email or password is incorrect."));
            return View(model);
        }

        if (!user.IsActive)
        {
            ModelState.AddModelError(string.Empty, Strings.Get("This account has been deactivated. Contact the administrator."));
            return View(model);
        }

        var result = await _signIn.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            _logger.LogInformation("User {Email} signed in.", user.Email);
            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return Redirect(model.ReturnUrl);
            // An admin starts on the administration home rather than the customer home page.
            if (User.IsInRole(Roles.Admin))
                return RedirectToAction("Index", "Home", new { area = "Admin" });
            return RedirectToAction("Index", "Home");
        }

        if (result.IsLockedOut)
            ModelState.AddModelError(string.Empty, Strings.Get("Too many failed attempts. Try again in a few minutes."));
        else
            ModelState.AddModelError(string.Empty, Strings.Get("Email or password is incorrect."));

        return View(model);
    }

    [AllowAnonymous]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        return View(new RegisterViewModel());
    }

    /// <summary>BR-02 / BR-03: only Customers self-register, and they always get the Customer role.</summary>
    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        // The phone number is unique in the database; check it here so the user gets a message, not an error page.
        if (!string.IsNullOrWhiteSpace(model.PhoneNumber) &&
            await _users.Users.AnyAsync(u => u.PhoneNumber == model.PhoneNumber.Trim()))
        {
            ModelState.AddModelError(nameof(model.PhoneNumber), Strings.Get("This phone number is already used by another account."));
            return View(model);
        }

        if (await _users.FindByEmailAsync(model.Email.Trim()) is not null)
        {
            ModelState.AddModelError(nameof(model.Email), Strings.Get("An account with this email already exists."));
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            EmailConfirmed = true,
            FullName = model.FullName.Trim(),
            PhoneNumber = model.PhoneNumber.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        IdentityResult result;
        try
        {
            result = await _users.CreateAsync(user, model.Password);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(model.PhoneNumber), Strings.Get("This phone number is already used by another account."));
            return View(model);
        }

        if (!result.Succeeded)
        {
            foreach (var text in result.Errors
                         .Select(e => e.Code is "DuplicateUserName" or "DuplicateEmail"
                             ? Strings.Get("An account with this email already exists.")
                             : e.Description)
                         .Distinct())
                ModelState.AddModelError(string.Empty, text);
            return View(model);
        }

        await _users.AddToRoleAsync(user, Roles.Customer);

        // FR-29: attach earlier manual leads that used the same phone or email.
        await _leads.LinkUnlinkedLeadsAsync(user);

        await _signIn.SignInAsync(user, isPersistent: false);
        TempData["Success"] = Strings.Get("Welcome! Your customer account is ready.");
        return RedirectToAction("Index", "Units");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signIn.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    /// <summary>
    /// FR-03. The reset link is emailed when SMTP is configured (Smtp:Host and Smtp:From). Without
    /// SMTP, the local development build shows the link on the confirmation page instead.
    /// </summary>
    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _users.FindByEmailAsync(model.Email.Trim());
        if (user is null || !user.IsActive)
        {
            TempData["ResetLink"] = null;
            TempData["Info"] = Strings.Get("If an account exists for that email, a reset link has been created.");
            return RedirectToAction(nameof(ForgotPasswordConfirmation));
        }

        var token = await _users.GeneratePasswordResetTokenAsync(user);
        // The emailed link is always https; the local fallback keeps the current scheme so it opens.
        var link = Url.Action(nameof(ResetPassword), "Account", new { email = user.Email, token }, "https", Request.Host.Value);
        var localLink = Url.Action(nameof(ResetPassword), "Account", new { email = user.Email, token }, Request.Scheme);

        TempData["ResetLink"] = null;
        if (_email.IsConfigured && link is not null)
        {
            try
            {
                await _email.SendAsync(user.Email!, Strings.Get("Reset your Makany password"),
                    Strings.Format("<p>{0}</p><p><a href=\"{1}\">{1}</a></p>",
                        Strings.Get("Use this link to choose a new password. The link works once and expires within a day."), link));
            }
            catch (Exception ex)
            {
                // Never leak the link or the failure reason to the page; the message stays generic.
                _logger.LogError(ex, "Sending the password reset email failed for {Email}.", user.Email);
            }
        }
        else
        {
            // Local fallback: no SMTP configured, so the confirmation page shows the link.
            TempData["ResetLink"] = localLink ?? link;
        }

        TempData["Info"] = Strings.Get("If an account exists for that email, a reset link has been created.");
        return RedirectToAction(nameof(ForgotPasswordConfirmation));
    }

    [AllowAnonymous]
    public IActionResult ForgotPasswordConfirmation() => View();

    [AllowAnonymous]
    public IActionResult ResetPassword(string email, string token)
    {
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(token))
            return RedirectToAction(nameof(Login));
        return View(new ResetPasswordViewModel { Email = email, Token = token });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _users.FindByEmailAsync(model.Email);
        if (user is null)
        {
            TempData["Success"] = Strings.Get("Your password was reset. You can sign in now.");
            return RedirectToAction(nameof(Login));
        }

        var result = await _users.ResetPasswordAsync(user, model.Token, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        TempData["Success"] = Strings.Get("Your password was reset. You can sign in now.");
        return RedirectToAction(nameof(Login));
    }

    public async Task<IActionResult> Profile()
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return RedirectToAction(nameof(Login));

        var roles = await _users.GetRolesAsync(user);
        return View(new ProfileViewModel
        {
            FullName = user.FullName,
            PhoneNumber = user.PhoneNumber ?? string.Empty,
            Email = user.Email ?? string.Empty,
            Role = roles.FirstOrDefault() ?? string.Empty,
            CreatedAt = user.CreatedAt
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return RedirectToAction(nameof(Login));

        ModelState.Remove(nameof(model.Email));
        if (!string.IsNullOrWhiteSpace(model.PhoneNumber) &&
            await _users.Users.AnyAsync(u => u.PhoneNumber == model.PhoneNumber.Trim() && u.Id != user.Id))
            ModelState.AddModelError(nameof(model.PhoneNumber), Strings.Get("This phone number is already used by another account."));

        if (!ModelState.IsValid)
        {
            var roles = await _users.GetRolesAsync(user);
            model.Email = user.Email ?? string.Empty;
            model.Role = roles.FirstOrDefault() ?? string.Empty;
            model.CreatedAt = user.CreatedAt;
            return View(model);
        }

        user.FullName = model.FullName.Trim();
        user.PhoneNumber = model.PhoneNumber.Trim();
        IdentityResult result;
        try
        {
            result = await _users.UpdateAsync(user);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(model.PhoneNumber), Strings.Get("This phone number is already used by another account."));
            var roles2 = await _users.GetRolesAsync(user);
            model.Email = user.Email ?? string.Empty;
            model.Role = roles2.FirstOrDefault() ?? string.Empty;
            model.CreatedAt = user.CreatedAt;
            return View(model);
        }

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        await _signIn.RefreshSignInAsync(user);
        TempData["Success"] = Strings.Get("Profile updated.");
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return RedirectToAction(nameof(Login));

        if (!ModelState.IsValid)
        {
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Profile));
        }

        var result = await _users.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Description));
            return RedirectToAction(nameof(Profile));
        }

        await _signIn.RefreshSignInAsync(user);
        TempData["Success"] = Strings.Get("Password changed.");
        return RedirectToAction(nameof(Profile));
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();
}
