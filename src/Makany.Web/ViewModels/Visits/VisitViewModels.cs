using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using Makany.Domain.Entities;
using Makany.Domain.Enums;

namespace Makany.Web.ViewModels.Visits;

public class VisitBookingViewModel
{
    [Required(ErrorMessage = "The {0} field is required."), Display(Name = "Project")]
    public int ProjectId { get; set; }

    [Display(Name = "Unit (optional)")]
    public int? UnitId { get; set; }

    [Required(ErrorMessage = "The {0} field is required."), Display(Name = "Visit date")]
    [DataType(DataType.Date)]
    public DateOnly VisitDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1));

    [Required(ErrorMessage = "The {0} field is required."), Display(Name = "Visit time")]
    [DataType(DataType.Time)]
    public TimeOnly VisitTime { get; set; } = new(11, 0);

    [StringLength(1000), Display(Name = "Notes (optional)")]
    public string? Notes { get; set; }

    public List<SelectListItem> Projects { get; set; } = new();
    public List<SelectListItem> Units { get; set; } = new();
    public string? ProjectName { get; set; }
    public string? UnitName { get; set; }
}

public class VisitListViewModel
{
    public List<SiteVisit> Visits { get; set; } = new();
    public bool IsStaff { get; set; }
    public VisitStatus? Status { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public int UpcomingCount { get; set; }
    public int TodayCount { get; set; }
}

public class VisitStatusInputViewModel
{
    public int VisitId { get; set; }
    public VisitStatus Status { get; set; }
    [StringLength(300)]
    public string? Reason { get; set; }
}
