using Microsoft.EntityFrameworkCore;
using Makany.Data;
using Makany.Domain.Common;
using Makany.Domain.Entities;
using Makany.Domain.Enums;
using Makany.Web.ViewModels.Common;
using Makany.Web.ViewModels.Leads;

namespace Makany.Web.Services;

public interface ILeadService
{
    Task<Lead?> GetDetailsAsync(int id, CancellationToken ct = default);
    Task<PagedList<Lead>> SearchAsync(LeadFilter filter, string? scopeAgentId, int pageSize = 15, CancellationToken ct = default);
    Task<Dictionary<LeadStatus, int>> StatusCountsAsync(string? scopeAgentId, CancellationToken ct = default);
    Task<bool> CanAccessAsync(int leadId, string userId, bool privileged, CancellationToken ct = default);
    Task<Lead> CreateAsync(LeadFormViewModel form, string? actorId, string actorName, CancellationToken ct = default);
    Task<ServiceResult> UpdateAsync(LeadFormViewModel form, string? actorId, string actorName, CancellationToken ct = default);
    Task<ServiceResult> ChangeStatusAsync(int leadId, LeadStatus newStatus, int? lostReasonId, string? lostNotes, string? actorId, string actorName, CancellationToken ct = default);
    Task<ServiceResult> AssignAsync(int leadId, string? agentId, string? actorId, string actorName, CancellationToken ct = default);
    Task<ServiceResult> AddFollowUpAsync(FollowUpInputViewModel input, string? actorId, string actorName, CancellationToken ct = default);
    Task<ServiceResult> AddNoteAsync(int leadId, string note, string? actorId, string actorName, CancellationToken ct = default);
    Task<Lead> EnsureLeadForCustomerAsync(ApplicationUser customer, LeadSource source, int? unitId, string? note, CancellationToken ct = default);
    Task<int> LinkUnlinkedLeadsAsync(ApplicationUser customer, CancellationToken ct = default);
    Task SoftDeleteAsync(int leadId, string? actorId, string actorName, CancellationToken ct = default);
    Task<List<FollowUp>> FollowUpsDueAsync(string agentId, DateOnly date, CancellationToken ct = default);
}

public class LeadService : ILeadService
{
    private readonly MakanyDbContext _db;
    private readonly INotificationService _notifications;

    public LeadService(MakanyDbContext db, INotificationService notifications)
    {
        _db = db;
        _notifications = notifications;
    }

    public Task<Lead?> GetDetailsAsync(int id, CancellationToken ct = default) =>
        _db.Leads
            .Include(l => l.AssignedAgent)
            .Include(l => l.Customer)
            .Include(l => l.LostReason)
            .Include(l => l.Interests).ThenInclude(i => i.Unit!).ThenInclude(u => u.Floor!)
                .ThenInclude(f => f.Building!).ThenInclude(b => b.Project)
            .Include(l => l.Activities.OrderByDescending(a => a.CreatedAt))
            .Include(l => l.FollowUps.OrderByDescending(f => f.DueDate))
            .Include(l => l.Visits.OrderByDescending(v => v.VisitDate))
            .FirstOrDefaultAsync(l => l.Id == id, ct);

    public async Task<PagedList<Lead>> SearchAsync(LeadFilter filter, string? scopeAgentId, int pageSize = 15, CancellationToken ct = default)
    {
        var query = _db.Leads.AsNoTracking()
            .Include(l => l.AssignedAgent)
            .Include(l => l.Interests).ThenInclude(i => i.Unit!).ThenInclude(u => u.Floor!)
                .ThenInclude(f => f.Building!).ThenInclude(b => b.Project)
            .AsQueryable();

        // BR-06: a Sales Agent only sees their own leads.
        if (!string.IsNullOrEmpty(scopeAgentId))
            query = query.Where(l => l.AssignedAgentId == scopeAgentId);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(l => l.FullName.Contains(term) || l.Phone.Contains(term) ||
                                     (l.Email != null && l.Email.Contains(term)));
        }

        if (filter.Status.HasValue) query = query.Where(l => l.Status == filter.Status.Value);
        if (filter.Source.HasValue) query = query.Where(l => l.Source == filter.Source.Value);

        if (!string.IsNullOrEmpty(filter.AgentId))
        {
            query = filter.AgentId == "unassigned"
                ? query.Where(l => l.AssignedAgentId == null)
                : query.Where(l => l.AssignedAgentId == filter.AgentId);
        }

        if (filter.ProjectId.HasValue)
            query = query.Where(l => l.Interests.Any(i => i.Unit!.Floor!.Building!.ProjectId == filter.ProjectId.Value));

        if (filter.From.HasValue)
        {
            var from = filter.From.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(l => l.CreatedAt >= from);
        }

        if (filter.To.HasValue)
        {
            var to = filter.To.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(l => l.CreatedAt < to);
        }

        query = query.OrderByDescending(l => l.CreatedAt).ThenByDescending(l => l.Id);
        return await PagedList<Lead>.CreateAsync(query, filter.Page, pageSize, ct);
    }

    public async Task<Dictionary<LeadStatus, int>> StatusCountsAsync(string? scopeAgentId, CancellationToken ct = default)
    {
        var query = _db.Leads.AsNoTracking().AsQueryable();
        if (!string.IsNullOrEmpty(scopeAgentId)) query = query.Where(l => l.AssignedAgentId == scopeAgentId);
        var grouped = await query.GroupBy(l => l.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);
        return grouped.ToDictionary(g => g.Key, g => g.Count);
    }

    public async Task<bool> CanAccessAsync(int leadId, string userId, bool privileged, CancellationToken ct = default)
    {
        if (privileged) return true;
        return await _db.Leads.AnyAsync(l => l.Id == leadId && l.AssignedAgentId == userId, ct);
    }

    public async Task<Lead> CreateAsync(LeadFormViewModel form, string? actorId, string actorName, CancellationToken ct = default)
    {
        var lead = new Lead
        {
            FullName = form.FullName.Trim(),
            Phone = form.Phone.Trim(),
            Email = string.IsNullOrWhiteSpace(form.Email) ? null : form.Email.Trim(),
            Source = form.Source,
            Status = LeadStatus.New,
            // Managers and admins may assign someone else; a sales agent owns the leads they create.
            AssignedAgentId = form.CanAssign ? form.AssignedAgentId : actorId,
            Notes = form.Notes,
            StatusChangedAt = DateTime.UtcNow,
            CreatedById = actorId
        };
        _db.Leads.Add(lead);
        await _db.SaveChangesAsync(ct);

        foreach (var unitId in form.SelectedUnitIds.Distinct())
        {
            // One row per (lead, unit): the database has a unique index on the pair.
            if (await _db.Units.AnyAsync(u => u.Id == unitId, ct) &&
                !await _db.LeadInterests.AnyAsync(i => i.LeadId == lead.Id && i.UnitId == unitId, ct))
                _db.LeadInterests.Add(new LeadInterest { LeadId = lead.Id, UnitId = unitId });
        }

        AddActivity(lead.Id, LeadActivityType.Created, $"Lead created from {lead.Source}",
            "Manual lead created by " + actorName, actorId, actorName);
        if (!string.IsNullOrEmpty(lead.AssignedAgentId))
            AddActivity(lead.Id, LeadActivityType.Assigned, "Lead assigned", $"Assigned to an agent by {actorName}", actorId, actorName);

        await _db.SaveChangesAsync(ct);

        if (!string.IsNullOrEmpty(lead.AssignedAgentId))
            await _notifications.NotifyUserAsync(lead.AssignedAgentId, "Lead assigned",
                $"{lead.FullName} was assigned to you.", $"/Leads/Details/{lead.Id}");
        else
            await _notifications.NotifyRoleAsync(Domain.Common.Roles.Manager, "New lead",
                $"{lead.FullName} was created without an agent.", "/Leads?Status=New");

        return lead;
    }

    public async Task<ServiceResult> UpdateAsync(LeadFormViewModel form, string? actorId, string actorName, CancellationToken ct = default)
    {
        var lead = await _db.Leads.Include(l => l.Interests).FirstOrDefaultAsync(l => l.Id == form.Id, ct);
        if (lead is null) return ServiceResult.Fail("Lead not found.");

        lead.FullName = form.FullName.Trim();
        lead.Phone = form.Phone.Trim();
        lead.Email = string.IsNullOrWhiteSpace(form.Email) ? null : form.Email.Trim();
        lead.Source = form.Source;
        lead.Notes = form.Notes;
        if (form.CanAssign) lead.AssignedAgentId = form.AssignedAgentId;

        var wanted = form.SelectedUnitIds.Distinct().ToList();
        foreach (var interest in lead.Interests.Where(i => !wanted.Contains(i.UnitId)).ToList())
            _db.LeadInterests.Remove(interest);
        foreach (var unitId in wanted.Where(id => lead.Interests.All(i => i.UnitId != id)))
        {
            if (!await _db.LeadInterests.AnyAsync(i => i.LeadId == lead.Id && i.UnitId == unitId, ct))
                _db.LeadInterests.Add(new LeadInterest { LeadId = lead.Id, UnitId = unitId });
        }

        AddActivity(lead.Id, LeadActivityType.Note, "Lead details updated", $"Updated by {actorName}", actorId, actorName);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> ChangeStatusAsync(int leadId, LeadStatus newStatus, int? lostReasonId,
        string? lostNotes, string? actorId, string actorName, CancellationToken ct = default)
    {
        var lead = await _db.Leads.FirstOrDefaultAsync(l => l.Id == leadId, ct);
        if (lead is null) return ServiceResult.Fail("Lead not found.");
        if (lead.Status == newStatus) return ServiceResult.Fail("The lead already has this status.");

        // BR-08 / FR-31: a lead cannot be set to Lost without a lost reason.
        if (newStatus == LeadStatus.Lost && !lostReasonId.HasValue)
            return ServiceResult.Fail("Choose a lost reason before marking the lead as lost.");

        // A reason the admin deactivated is no longer offered; an old form cannot put it back.
        if (newStatus == LeadStatus.Lost && lostReasonId.HasValue)
        {
            var stillOffered = await _db.LostReasons.AnyAsync(r => r.Id == lostReasonId.Value && r.IsActive, ct);
            if (!stillOffered) return ServiceResult.Fail("That lost reason is no longer available. Choose another one.");
        }

        var oldStatus = lead.Status;
        lead.Status = newStatus;
        lead.StatusChangedAt = DateTime.UtcNow;

        if (newStatus == LeadStatus.Lost)
        {
            lead.LostReasonId = lostReasonId;
            lead.LostReasonNotes = lostNotes;
        }
        else if (oldStatus == LeadStatus.Lost)
        {
            lead.LostReasonId = null;
            lead.LostReasonNotes = null;
        }

        AddActivity(lead.Id, LeadActivityType.StatusChanged, $"Status changed from {oldStatus.Label()} to {newStatus.Label()}",
            string.IsNullOrWhiteSpace(lostNotes) ? null : lostNotes, actorId, actorName, oldStatus, newStatus);
        await _db.SaveChangesAsync(ct);

        if (!string.IsNullOrEmpty(lead.AssignedAgentId) && lead.AssignedAgentId != actorId)
            await _notifications.NotifyUserAsync(lead.AssignedAgentId, "Lead status changed",
                $"{lead.FullName} is now {newStatus.Label()}.", $"/Leads/Details/{lead.Id}");

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> AssignAsync(int leadId, string? agentId, string? actorId, string actorName, CancellationToken ct = default)
    {
        var lead = await _db.Leads.FirstOrDefaultAsync(l => l.Id == leadId, ct);
        if (lead is null) return ServiceResult.Fail("Lead not found.");

        if (!string.IsNullOrEmpty(agentId))
        {
            var agent = await _db.Users.FirstOrDefaultAsync(u => u.Id == agentId, ct);
            if (agent is null || !agent.IsActive) return ServiceResult.Fail("The selected agent is not available.");
        }

        var previous = lead.AssignedAgentId;
        lead.AssignedAgentId = string.IsNullOrEmpty(agentId) ? null : agentId;
        AddActivity(lead.Id, LeadActivityType.Assigned,
            string.IsNullOrEmpty(agentId) ? "Lead unassigned" : "Lead assigned to a new agent",
            previous == lead.AssignedAgentId ? null : $"Changed by {actorName}", actorId, actorName);
        await _db.SaveChangesAsync(ct);

        if (!string.IsNullOrEmpty(lead.AssignedAgentId))
            await _notifications.NotifyUserAsync(lead.AssignedAgentId, "Lead assigned",
                $"{lead.FullName} was assigned to you.", $"/Leads/Details/{lead.Id}");

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> AddFollowUpAsync(FollowUpInputViewModel input, string? actorId, string actorName, CancellationToken ct = default)
    {
        var lead = await _db.Leads.FirstOrDefaultAsync(l => l.Id == input.LeadId, ct);
        if (lead is null) return ServiceResult.Fail("Lead not found.");

        _db.FollowUps.Add(new FollowUp
        {
            LeadId = lead.Id,
            Type = input.Type,
            DueDate = input.DueDate!.Value,
            Notes = input.Notes.Trim(),
            NextFollowUpDate = input.NextFollowUpDate,
            IsCompleted = input.DueDate.Value <= DateOnly.FromDateTime(DateTime.UtcNow),
            CompletedAt = input.DueDate.Value <= DateOnly.FromDateTime(DateTime.UtcNow) ? DateTime.UtcNow : null,
            CreatedById = actorId
        });

        AddActivity(lead.Id, LeadActivityType.FollowUp, $"{input.Type} follow-up logged", input.Notes, actorId, actorName);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> AddNoteAsync(int leadId, string note, string? actorId, string actorName, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(note)) return ServiceResult.Fail("Write a note first.");
        var exists = await _db.Leads.AnyAsync(l => l.Id == leadId, ct);
        if (!exists) return ServiceResult.Fail("Lead not found.");

        AddActivity(leadId, LeadActivityType.Note, "Note added", note.Trim(), actorId, actorName);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    /// <summary>
    /// BR-10 / FR-25: booking a visit or showing interest creates a lead, or updates the existing
    /// lead for the same customer.
    /// </summary>
    public async Task<Lead> EnsureLeadForCustomerAsync(ApplicationUser customer, LeadSource source, int? unitId,
        string? note, CancellationToken ct = default)
    {
        var lead = await _db.Leads
            .Include(l => l.Interests)
            .FirstOrDefaultAsync(l => l.CustomerId == customer.Id, ct);

        if (lead is null && !string.IsNullOrEmpty(customer.PhoneNumber))
            lead = await _db.Leads.Include(l => l.Interests)
                .FirstOrDefaultAsync(l => l.Phone == customer.PhoneNumber, ct);

        if (lead is null && !string.IsNullOrEmpty(customer.Email))
            lead = await _db.Leads.Include(l => l.Interests)
                .FirstOrDefaultAsync(l => l.Email == customer.Email, ct);

        if (lead is null)
        {
            lead = new Lead
            {
                FullName = customer.FullName,
                Phone = customer.PhoneNumber ?? string.Empty,
                Email = customer.Email,
                Source = source,
                Status = LeadStatus.New,
                CustomerId = customer.Id,
                Notes = note,
                StatusChangedAt = DateTime.UtcNow,
                CreatedById = customer.Id
            };
            _db.Leads.Add(lead);
            await _db.SaveChangesAsync(ct);
            AddActivity(lead.Id, LeadActivityType.Created, "Lead created automatically",
                "Created when the customer showed interest or booked a visit.", customer.Id, customer.FullName);
        }
        else
        {
            lead.CustomerId ??= customer.Id;
            lead.FullName = string.IsNullOrWhiteSpace(lead.FullName) ? customer.FullName : lead.FullName;
            lead.Email ??= customer.Email;
        }

        if (unitId.HasValue && lead.Interests.All(i => i.UnitId != unitId.Value) &&
            !await _db.LeadInterests.AnyAsync(i => i.LeadId == lead.Id && i.UnitId == unitId.Value, ct))
        {
            _db.LeadInterests.Add(new LeadInterest { LeadId = lead.Id, UnitId = unitId.Value });
            AddActivity(lead.Id, LeadActivityType.Interest, "Unit interest recorded",
                note ?? "The customer showed interest in a unit.", customer.Id, customer.FullName);
        }

        await _db.SaveChangesAsync(ct);
        return lead;
    }

    /// <summary>FR-29: link manual leads to the customer account created with the same phone or email.</summary>
    public async Task<int> LinkUnlinkedLeadsAsync(ApplicationUser customer, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(customer.PhoneNumber) && string.IsNullOrEmpty(customer.Email)) return 0;

        var candidates = await _db.Leads
            .Where(l => l.CustomerId == null &&
                        ((customer.PhoneNumber != null && l.Phone == customer.PhoneNumber) ||
                         (customer.Email != null && l.Email == customer.Email)))
            .ToListAsync(ct);

        foreach (var lead in candidates)
        {
            lead.CustomerId = customer.Id;
            AddActivity(lead.Id, LeadActivityType.Note, "Linked to a customer account",
                $"{customer.FullName} registered with the same phone or email.", customer.Id, customer.FullName);
        }

        if (candidates.Count > 0) await _db.SaveChangesAsync(ct);
        return candidates.Count;
    }

    public async Task SoftDeleteAsync(int leadId, string? actorId, string actorName, CancellationToken ct = default)
    {
        var lead = await _db.Leads.FirstOrDefaultAsync(l => l.Id == leadId, ct);
        if (lead is null) return;

        lead.SoftDelete();
        lead.UpdatedById = actorId;
        AddActivity(lead.Id, LeadActivityType.Note, "Lead deleted",
            $"Soft deleted by {actorName}. History is kept.", actorId, actorName);
        await _db.SaveChangesAsync(ct);
    }

    public Task<List<FollowUp>> FollowUpsDueAsync(string agentId, DateOnly date, CancellationToken ct = default) =>
        _db.FollowUps.AsNoTracking()
            .Include(f => f.Lead)
            .Where(f => f.Lead!.AssignedAgentId == agentId && f.NextFollowUpDate != null && f.NextFollowUpDate <= date)
            .OrderBy(f => f.NextFollowUpDate)
            .ToListAsync(ct);

    private void AddActivity(int leadId, LeadActivityType type, string title, string? description,
        string? actorId, string actorName, LeadStatus? oldStatus = null, LeadStatus? newStatus = null)
    {
        _db.LeadActivities.Add(new LeadActivity
        {
            LeadId = leadId,
            Type = type,
            Title = title,
            Description = description,
            OldStatus = oldStatus,
            NewStatus = newStatus,
            CreatedAt = DateTime.UtcNow,
            CreatedById = actorId,
            CreatedByName = actorName
        });
    }
}
