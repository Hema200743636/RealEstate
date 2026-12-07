using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Makany.Data;
using Makany.Domain.Common;
using Makany.Domain.Entities;
using Makany.Web.Services;
using Makany.Web.ViewModels.Admin;
using Makany.Web.Resources;

namespace Makany.Web.Areas.Admin.Controllers;

/// <summary>FR-06 / FR-07: Admin creates staff accounts and deactivates or reactivates users.</summary>
[Area("Admin")]
[Authorize(Policy = Policies.AdminOnly)]
public class UsersController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly MakanyDbContext _db;

    public UsersController(UserManager<ApplicationUser> users, MakanyDbContext db)
    {
        _users = users;
        _db = db;
    }

    public async Task<IActionResult> Index(string? search, string? role, CancellationToken ct)
    {
        var users = _users.Users.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            users = users.Where(u => u.FullName.Contains(term) || (u.Email != null && u.Email.Contains(term)) ||
                                     (u.PhoneNumber != null && u.PhoneNumber.Contains(term)));
        }

        var list = await users.OrderBy(u => u.FullName).ToListAsync(ct);
        var rows = new List<UserRowViewModel>();
        foreach (var user in list)
        {
            var roles = (await _users.GetRolesAsync(user)).ToList();
            var userRole = roles.FirstOrDefault() ?? string.Empty;
            if (!string.IsNullOrEmpty(role) && !roles.Contains(role)) continue;

            var ratings = await _db.AgentRatings.Where(r => r.AgentId == user.Id).Select(r => r.Stars).ToListAsync(ct);
            rows.Add(new UserRowViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber ?? string.Empty,
                Role = userRole,
                Roles = roles,
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt,
                LeadCount = await _db.Leads.CountAsync(l => l.AssignedAgentId == user.Id, ct),
                AverageRating = ratings.Count == 0 ? null : Math.Round(ratings.Average(), 2)
            });
        }

        return View(new UserListViewModel
        {
            Users = rows,
            Search = search,
            Role = role,
            Roles = RoleList(),
            ActiveCount = rows.Count(r => r.IsActive),
            InactiveCount = rows.Count(r => !r.IsActive)
        });
    }

    public IActionResult Create() => View(new UserFormViewModel { Roles = RoleList() });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Password))
            ModelState.AddModelError(nameof(model.Password), Strings.Get("Set a temporary password for the new account."));

        if (await PhoneTakenAsync(model.PhoneNumber, null))
            ModelState.AddModelError(nameof(model.PhoneNumber), Strings.Get("This phone number is already used by another account."));

        if (!ModelState.IsValid)
        {
            model.Roles = RoleList();
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            EmailConfirmed = true,
            FullName = model.FullName.Trim(),
            PhoneNumber = model.PhoneNumber.Trim(),
            IsActive = model.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        IdentityResult result;
        try
        {
            result = await _users.CreateAsync(user, model.Password!);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(model.PhoneNumber), Strings.Get("This phone number is already used by another account."));
            model.Roles = RoleList();
            return View(model);
        }

        if (!result.Succeeded)
        {
            // One clear message when the email is taken instead of "user name taken" plus "email taken".
            if (result.Errors.Any(e => e.Code is "DuplicateUserName" or "DuplicateEmail"))
                ModelState.AddModelError(string.Empty, Strings.Get("An account with this email already exists."));
            else
                foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            model.Roles = RoleList();
            return View(model);
        }

        await _users.AddToRoleAsync(user, model.Role);
        TempData["Success"] = Strings.Format("Account created for {0} ({1}).", user.FullName, model.Role);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(string id)
    {
        var user = await _users.FindByIdAsync(id);
        if (user is null) return NotFound();

        var roles = await _users.GetRolesAsync(user);
        return View(new UserFormViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber ?? string.Empty,
            Role = roles.FirstOrDefault() ?? Roles.Customer,
            IsActive = user.IsActive,
            Roles = RoleList()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(UserFormViewModel model)
    {
        var user = await _users.FindByIdAsync(model.Id ?? string.Empty);
        if (user is null) return NotFound();

        ModelState.Remove(nameof(model.Password));
        if (await PhoneTakenAsync(model.PhoneNumber, user.Id))
            ModelState.AddModelError(nameof(model.PhoneNumber), Strings.Get("This phone number is already used by another account."));

        if (!ModelState.IsValid)
        {
            model.Roles = RoleList();
            return View(model);
        }

        user.FullName = model.FullName.Trim();
        user.PhoneNumber = model.PhoneNumber.Trim();
        user.IsActive = model.IsActive;
        user.DeactivatedAt = model.IsActive ? null : user.DeactivatedAt ?? DateTime.UtcNow;

        IdentityResult update;
        try
        {
            update = await _users.UpdateAsync(user);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(model.PhoneNumber), Strings.Get("This phone number is already used by another account."));
            model.Roles = RoleList();
            return View(model);
        }

        if (!update.Succeeded)
        {
            foreach (var error in update.Errors) ModelState.AddModelError(string.Empty, error.Description);
            model.Roles = RoleList();
            return View(model);
        }

        // The role chosen on the form becomes the account's only role, so saving reconciles an
        // account that arrived holding more than one role instead of leaving the extra one behind.
        var currentRoles = await _users.GetRolesAsync(user);
        if (currentRoles.Count != 1 || currentRoles[0] != model.Role)
        {
            await _users.RemoveFromRolesAsync(user, currentRoles);
            await _users.AddToRoleAsync(user, model.Role);
        }

        if (!string.IsNullOrWhiteSpace(model.Password))
        {
            var token = await _users.GeneratePasswordResetTokenAsync(user);
            var reset = await _users.ResetPasswordAsync(user, token, model.Password);
            if (!reset.Succeeded)
            {
                foreach (var error in reset.Errors) ModelState.AddModelError(string.Empty, error.Description);
                model.Roles = RoleList();
                return View(model);
            }
        }

        // Sign the user out everywhere when the account is deactivated or its role changed.
        await _users.UpdateSecurityStampAsync(user);

        TempData["Success"] = Strings.Get("Account updated.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(string id)
    {
        var user = await _users.FindByIdAsync(id);
        if (user is null) return NotFound();

        if (user.Id == _users.GetUserId(User))
        {
            TempData["Error"] = Strings.Get("You cannot deactivate your own account.");
            return RedirectToAction(nameof(Index));
        }

        user.IsActive = !user.IsActive;
        user.DeactivatedAt = user.IsActive ? null : DateTime.UtcNow;
        await _users.UpdateAsync(user);
        await _users.UpdateSecurityStampAsync(user);

        TempData["Success"] = user.IsActive ? Strings.Get("Account reactivated.") : Strings.Get("Account deactivated.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>True when another account already uses this phone number (unique index in the database).</summary>
    private Task<bool> PhoneTakenAsync(string? phone, string? exceptUserId)
    {
        var value = phone?.Trim();
        if (string.IsNullOrEmpty(value)) return Task.FromResult(false);
        return _users.Users.AnyAsync(u => u.PhoneNumber == value && u.Id != exceptUserId);
    }

    /// <summary>Role options with the localized role name as the label (the value stays the role name).</summary>
    private static List<SelectListItem> RoleList() =>
        Roles.All.Select(r => new SelectListItem(Strings.Get(r), r)).ToList();
}
