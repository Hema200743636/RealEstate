using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Makany.Data;
using Makany.Domain.Entities;
using Makany.Domain.Enums;
using Makany.Web.Services;
using Makany.Web.ViewModels.Admin;
using Makany.Web.Resources;

namespace Makany.Web.Areas.Admin.Controllers;

/// <summary>
/// FR-44 to FR-46 with the Marketing role removed: media management is an Admin capability.
/// Uploads are validated for type and size (FR-45); cover image and ordering are supported (FR-46).
/// </summary>
[Area("Admin")]
[Authorize(Policy = Policies.AdminOnly)]
public class MediaController : Controller
{
    private readonly MakanyDbContext _db;
    private readonly IMediaStorage _storage;

    public MediaController(MakanyDbContext db, IMediaStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    public async Task<IActionResult> Index(int? projectId, int? unitId, CancellationToken ct)
    {
        var query = _db.UnitMedia.AsNoTracking()
            .Include(m => m.Project)
            .Include(m => m.Unit!).ThenInclude(u => u.Floor!).ThenInclude(f => f.Building!).ThenInclude(b => b.Project)
            .AsQueryable();

        // Media follows its parent: deleting a project or unit hides the media with it.
        query = query.Where(m => (m.UnitId == null || _db.Units.Any(u => u.Id == m.UnitId))
                              && (m.ProjectId == null || _db.Projects.Any(p => p.Id == m.ProjectId)));

        if (unitId.HasValue) query = query.Where(m => m.UnitId == unitId.Value);
        else if (projectId.HasValue) query = query.Where(m => m.ProjectId == projectId.Value);

        var vm = new MediaListViewModel
        {
            Items = await query.OrderBy(m => m.UnitId).ThenBy(m => m.SortOrder).Take(300).ToListAsync(ct),
            ProjectId = projectId,
            UnitId = unitId,
            Projects = await _db.Projects.AsNoTracking().OrderBy(p => p.Name)
                .Select(p => new SelectListItem(p.Name, p.Id.ToString())).ToListAsync(ct),
            Units = await _db.Units.AsNoTracking()
                .Include(u => u.Floor!).ThenInclude(f => f.Building!).ThenInclude(b => b.Project)
                .OrderBy(u => u.UnitNumber).Take(300)
                .Select(u => new SelectListItem($"{u.Floor!.Building!.Project!.Name} - {u.UnitNumber}", u.Id.ToString()))
                .ToListAsync(ct)
        };

        if (unitId.HasValue)
            vm.OwnerLabel = vm.Units.FirstOrDefault(u => u.Value == unitId.Value.ToString())?.Text;
        else if (projectId.HasValue)
            vm.OwnerLabel = vm.Projects.FirstOrDefault(p => p.Value == projectId.Value.ToString())?.Text;

        return View(vm);
    }

    public async Task<IActionResult> Upload(int? unitId, int? projectId, CancellationToken ct) =>
        View(await BuildFormAsync(new MediaFormViewModel { UnitId = unitId, ProjectId = projectId }, ct));

    /// <summary>A typed link has to be an http(s) address or a site path such as /img/x.svg.</summary>
    private void CheckUrl(MediaFormViewModel model)
    {
        var url = model.Url?.Trim();
        if (string.IsNullOrEmpty(url)) return;
        var ok = (url.StartsWith('/') && !url.StartsWith("//") && !url.Contains(' ')) ||
                 (Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                  (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps));
        if (!ok)
            ModelState.AddModelError(nameof(model.Url), Strings.Get("Enter a valid link that starts with http:// or https://."));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(MediaFormViewModel model, CancellationToken ct)
    {
        if (model.UnitId is null && model.ProjectId is null)
            ModelState.AddModelError(string.Empty, Strings.Get("Choose a unit or a project for this media."));

        if (string.IsNullOrWhiteSpace(model.Url) && model.File is null)
            ModelState.AddModelError(string.Empty, Strings.Get("Upload a file or enter a URL."));
        CheckUrl(model);

        if (!ModelState.IsValid)
            return View(await BuildFormAsync(model, ct));

        var url = model.Url?.Trim();
        if (model.File is not null)
        {
            var folder = model.UnitId.HasValue ? $"units/{model.UnitId}" : $"projects/{model.ProjectId}";
            var saved = await _storage.SaveAsync(model.File, folder);
            if (!saved.Ok)
            {
                ModelState.AddModelError(nameof(model.File), saved.Error!);
                return View(await BuildFormAsync(model, ct));
            }
            url = saved.Url;
        }

        if (model.IsCover)
            await ClearCoverAsync(model.UnitId, model.ProjectId, ct);

        _db.UnitMedia.Add(new UnitMedia
        {
            UnitId = model.UnitId,
            ProjectId = model.ProjectId,
            MediaType = model.MediaType,
            Url = url!,
            Title = model.Title,
            IsCover = model.IsCover,
            SortOrder = model.SortOrder,
            FileSizeBytes = model.File?.Length
        });
        await _db.SaveChangesAsync(ct);

        TempData["Success"] = Strings.Get("Media added.");
        return RedirectToAction(nameof(Index), new { unitId = model.UnitId, projectId = model.ProjectId });
    }

    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var media = await _db.UnitMedia.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id, ct);
        if (media is null) return NotFound();

        var model = new MediaFormViewModel
        {
            Id = media.Id,
            UnitId = media.UnitId,
            ProjectId = media.ProjectId,
            MediaType = media.MediaType,
            Url = media.Url,
            Title = media.Title,
            IsCover = media.IsCover,
            SortOrder = media.SortOrder
        };
        return View(await BuildFormAsync(model, ct));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(MediaFormViewModel model, CancellationToken ct)
    {
        CheckUrl(model);
        if (!ModelState.IsValid)
            return View(await BuildFormAsync(model, ct));

        var media = await _db.UnitMedia.FirstOrDefaultAsync(m => m.Id == model.Id, ct);
        if (media is null) return NotFound();

        if (model.IsCover && !media.IsCover)
            await ClearCoverAsync(media.UnitId, media.ProjectId, ct);

        if (model.File is not null)
        {
            var saved = await _storage.SaveAsync(model.File,
                media.UnitId.HasValue ? $"units/{media.UnitId}" : $"projects/{media.ProjectId}");
            if (!saved.Ok)
            {
                ModelState.AddModelError(nameof(model.File), saved.Error!);
                return View(await BuildFormAsync(model, ct));
            }
            media.Url = saved.Url!;
            media.FileSizeBytes = model.File.Length;
        }
        else if (!string.IsNullOrWhiteSpace(model.Url))
        {
            media.Url = model.Url.Trim();
        }

        media.MediaType = model.MediaType;
        media.Title = model.Title;
        media.IsCover = model.IsCover;
        media.SortOrder = model.SortOrder;

        await _db.SaveChangesAsync(ct);
        TempData["Success"] = Strings.Get("Media updated.");
        return RedirectToAction(nameof(Index), new { unitId = media.UnitId, projectId = media.ProjectId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetCover(int id, CancellationToken ct)
    {
        var media = await _db.UnitMedia.FirstOrDefaultAsync(m => m.Id == id, ct);
        if (media is null) return NotFound();

        await ClearCoverAsync(media.UnitId, media.ProjectId, ct);
        media.IsCover = true;
        await _db.SaveChangesAsync(ct);
        TempData["Success"] = Strings.Get("Cover image set.");
        return RedirectToAction(nameof(Index), new { unitId = media.UnitId, projectId = media.ProjectId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Move(int id, int direction, CancellationToken ct)
    {
        var media = await _db.UnitMedia.FirstOrDefaultAsync(m => m.Id == id, ct);
        if (media is null) return NotFound();

        media.SortOrder += direction < 0 ? -1 : 1;
        await _db.SaveChangesAsync(ct);
        return RedirectToAction(nameof(Index), new { unitId = media.UnitId, projectId = media.ProjectId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var media = await _db.UnitMedia.FirstOrDefaultAsync(m => m.Id == id, ct);
        if (media is null) return NotFound();

        _db.UnitMedia.Remove(media);
        await _db.SaveChangesAsync(ct);
        _storage.Delete(media.Url);
        TempData["Success"] = Strings.Get("Media deleted.");
        return RedirectToAction(nameof(Index), new { unitId = media.UnitId, projectId = media.ProjectId });
    }

    private async Task ClearCoverAsync(int? unitId, int? projectId, CancellationToken ct)
    {
        var existing = await _db.UnitMedia
            .Where(m => m.IsCover && m.UnitId == unitId && m.ProjectId == projectId)
            .ToListAsync(ct);
        foreach (var item in existing) item.IsCover = false;
    }

    private async Task<MediaFormViewModel> BuildFormAsync(MediaFormViewModel model, CancellationToken ct)
    {
        model.Projects = await _db.Projects.AsNoTracking().OrderBy(p => p.Name)
            .Select(p => new SelectListItem(p.Name, p.Id.ToString())).ToListAsync(ct);
        model.Units = await _db.Units.AsNoTracking()
            .Include(u => u.Floor!).ThenInclude(f => f.Building!).ThenInclude(b => b.Project)
            .OrderBy(u => u.UnitNumber).Take(300)
            .Select(u => new SelectListItem($"{u.Floor!.Building!.Project!.Name} - {u.UnitNumber}", u.Id.ToString()))
            .ToListAsync(ct);
        return model;
    }
}
