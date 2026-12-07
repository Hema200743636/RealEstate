using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using Makany.Domain.Entities;
using Makany.Domain.Enums;
using Makany.Web.Resources;
using Makany.Web.ViewModels.Common;

namespace Makany.Web.ViewModels.Admin;

public class ProjectFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "The {0} field is required."), StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "The {0} field is required."), StringLength(120), Display(Name = "Location")]
    public string Location { get; set; } = string.Empty;

    [StringLength(200)]
    public string? Address { get; set; }

    [StringLength(2000)]
    public string? Description { get; set; }

    [Display(Name = "Delivery date"), DataType(DataType.Date)]
    public DateOnly? DeliveryDate { get; set; }
}

public class BuildingFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "The {0} field is required."), Display(Name = "Project")]
    public int ProjectId { get; set; }

    [Required(ErrorMessage = "The {0} field is required."), StringLength(80)]
    public string Name { get; set; } = string.Empty;

    public List<SelectListItem> Projects { get; set; } = new();
}

public class FloorFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "The {0} field is required."), Display(Name = "Building")]
    public int BuildingId { get; set; }

    [Range(0, 200), Display(Name = "Floor number")]
    public int Number { get; set; }

    [StringLength(80)]
    public string? Name { get; set; }

    public List<SelectListItem> Buildings { get; set; } = new();
}

public class UnitFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "The {0} field is required."), Display(Name = "Floor")]
    public int FloorId { get; set; }

    [Required(ErrorMessage = "The {0} field is required."), StringLength(30), Display(Name = "Unit number")]
    public string UnitNumber { get; set; } = string.Empty;

    [Display(Name = "Unit type")]
    public UnitType UnitType { get; set; } = UnitType.Apartment;

    [Display(Name = "Finishing")]
    public FinishingType FinishingType { get; set; } = FinishingType.Finished;

    [Display(Name = "Status")]
    public UnitStatus Status { get; set; } = UnitStatus.Available;

    [Range(0, 1_000_000_000)]
    public decimal Price { get; set; }

    [Range(0, 100_000), Display(Name = "Area (m²)")]
    public decimal Area { get; set; }

    [Range(0, 20)]
    public int Bedrooms { get; set; }

    [Range(0, 20)]
    public int Bathrooms { get; set; }

    [Display(Name = "Delivery date"), DataType(DataType.Date)]
    public DateOnly? DeliveryDate { get; set; }

    [StringLength(2000)]
    public string? Description { get; set; }

    public List<SelectListItem> Floors { get; set; } = new();
    public int? FilterProjectId { get; set; }
}

public class PaymentPlanFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "The {0} field is required."), Display(Name = "Unit")]
    public int UnitId { get; set; }

    [Required(ErrorMessage = "The {0} field is required."), StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [Range(0, 100, ErrorMessageResourceType = typeof(ValidationMessages),
        ErrorMessageResourceName = nameof(ValidationMessages.DownPaymentRange)), Display(Name = "Down payment %")]
    public decimal DownPaymentPercent { get; set; } = 10;

    [Range(1, 30, ErrorMessageResourceType = typeof(ValidationMessages),
        ErrorMessageResourceName = nameof(ValidationMessages.YearsRange))]
    public int Years { get; set; } = 8;

    [Display(Name = "Installment frequency")]
    public InstallmentFrequency Frequency { get; set; } = InstallmentFrequency.Monthly;

    [Range(0, 100, ErrorMessageResourceType = typeof(ValidationMessages),
        ErrorMessageResourceName = nameof(ValidationMessages.InterestRange)), Display(Name = "Annual interest rate %")]
    public decimal AnnualInterestRate { get; set; }

    public string? UnitName { get; set; }
    public List<SelectListItem> Units { get; set; } = new();
}

public class MediaFormViewModel
{
    public int Id { get; set; }

    [Display(Name = "Unit")]
    public int? UnitId { get; set; }

    [Display(Name = "Project")]
    public int? ProjectId { get; set; }

    [Display(Name = "Media type")]
    public MediaType MediaType { get; set; } = MediaType.Image;

    [StringLength(500), Display(Name = "URL (leave empty when uploading a file)")]
    public string? Url { get; set; }

    [StringLength(120), Display(Name = "Title / room name")]
    public string? Title { get; set; }

    [Display(Name = "Cover image")]
    public bool IsCover { get; set; }

    [Display(Name = "Order")]
    public int SortOrder { get; set; }

    [Display(Name = "File")]
    public IFormFile? File { get; set; }

    public List<SelectListItem> Units { get; set; } = new();
    public List<SelectListItem> Projects { get; set; } = new();
    public string? OwnerLabel { get; set; }
}

public class MediaListViewModel
{
    public List<UnitMedia> Items { get; set; } = new();
    public int? ProjectId { get; set; }
    public int? UnitId { get; set; }
    public List<SelectListItem> Projects { get; set; } = new();
    public List<SelectListItem> Units { get; set; } = new();
    public string? OwnerLabel { get; set; }
}

public class UserFormViewModel
{
    public string? Id { get; set; }

    [Required(ErrorMessage = "The {0} field is required."), StringLength(120), Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "The {0} field is required."), EmailAddress, Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "The {0} field is required."), Phone, StringLength(30), Display(Name = "Phone number")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "The {0} field is required."), Display(Name = "Role")]
    public string Role { get; set; } = string.Empty;

    [StringLength(100, MinimumLength = 6), DataType(DataType.Password), Display(Name = "Temporary password")]
    public string? Password { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public List<SelectListItem> Roles { get; set; } = new();
}

public class UserListViewModel
{
    public List<UserRowViewModel> Users { get; set; } = new();
    public string? Search { get; set; }
    public string? Role { get; set; }
    public List<SelectListItem> Roles { get; set; } = new();
    public int ActiveCount { get; set; }
    public int InactiveCount { get; set; }
}

public class UserRowViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new();
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public int LeadCount { get; set; }
    public double? AverageRating { get; set; }
}

public class LostReasonFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "The {0} field is required."), StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Order")]
    public int SortOrder { get; set; }
}

public class AdminUnitListViewModel
{
    public PagedList<Unit> Units { get; set; } = new(Array.Empty<Unit>(), 0, 1, 20);
    public string? Search { get; set; }
    public int? ProjectId { get; set; }
    public UnitStatus? Status { get; set; }
    public List<SelectListItem> Projects { get; set; } = new();
}
