using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Makany.Domain.Common;
using Makany.Domain.Entities;
using Makany.Web.Services;

namespace Makany.Web.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly IDashboardService _dashboard;
    private readonly UserManager<ApplicationUser> _users;

    public DashboardController(IDashboardService dashboard, UserManager<ApplicationUser> users)
    {
        _dashboard = dashboard;
        _users = users;
    }

    /// <summary>FR-39: the agent's own leads, visits, follow-ups, interested units and tasks.</summary>
    [Authorize(Policy = Policies.Staff)]
    public async Task<IActionResult> Sales(string? agentId, DateOnly? from, DateOnly? to, int? projectId, CancellationToken ct)
    {
        var userId = _users.GetUserId(User)!;
        var isSales = User.IsInRole(Roles.Sales) && !User.IsInRole(Roles.Manager) && !User.IsInRole(Roles.Admin);
        var targetId = isSales ? userId : (string.IsNullOrEmpty(agentId) ? userId : agentId);

        var filter = await _dashboard.BuildFilterAsync(from, to, projectId, ct);
        var vm = await _dashboard.SalesAsync(targetId, filter, ct);

        ViewBag.IsSales = isSales;
        ViewBag.AgentId = targetId;
        ViewBag.Agents = isSales ? null : await AgentListAsync(ct);
        return View(vm);
    }

    /// <summary>FR-40: totals, agent performance and project performance.</summary>
    [Authorize(Policy = Policies.Management)]
    public async Task<IActionResult> Manager(DateOnly? from, DateOnly? to, int? projectId, CancellationToken ct)
    {
        var filter = await _dashboard.BuildFilterAsync(from, to, projectId, ct);
        return View(await _dashboard.ManagerAsync(filter, ct));
    }

    /// <summary>FR-41: sales analytics (Could).</summary>
    [Authorize(Policy = Policies.Management)]
    public async Task<IActionResult> Analytics(DateOnly? from, DateOnly? to, int? projectId, CancellationToken ct)
    {
        var filter = await _dashboard.BuildFilterAsync(from, to, projectId, ct);
        return View(await _dashboard.AnalyticsAsync(filter, ct));
    }

    /// <summary>FR-42: lost lead analysis grouped by reason (Could).</summary>
    [Authorize(Policy = Policies.Management)]
    public async Task<IActionResult> LostAnalysis(DateOnly? from, DateOnly? to, int? projectId, CancellationToken ct)
    {
        var filter = await _dashboard.BuildFilterAsync(from, to, projectId, ct);
        return View(await _dashboard.LostAnalysisAsync(filter, ct));
    }

    private async Task<List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem>> AgentListAsync(CancellationToken ct)
    {
        var agents = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(
            _users.Users.Where(u => u.IsActive), ct);

        var result = new List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem>();
        foreach (var agent in agents.OrderBy(a => a.FullName))
        {
            if (await _users.IsInRoleAsync(agent, Roles.Sales))
                result.Add(new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem(agent.FullName, agent.Id));
        }
        return result;
    }
}
