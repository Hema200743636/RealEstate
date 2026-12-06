using System.ComponentModel.DataAnnotations;
using Makany.Domain.Entities;
using Makany.Domain.Enums;
using Makany.Web.ViewModels.Common;

namespace Makany.Web.ViewModels.Units;

public class UnitSearchViewModel
{
    // ---- filters (FR-16, FR-17) ----
    [Display(Name = "Search")]
    public string? Search { get; set; }

    [Display(Name = "Location")]
    public string? Location { get; set; }

    [Display(Name = "Min price")]
    public decimal? MinPrice { get; set; }

    [Display(Name = "Max price")]
    public decimal? MaxPrice { get; set; }

    [Display(Name = "Min area")]
    public decimal? MinArea { get; set; }

    [Display(Name = "Max area")]
    public decimal? MaxArea { get; set; }

    [Display(Name = "Bedrooms")]
    public int? Bedrooms { get; set; }

    [Display(Name = "Unit type")]
    public UnitType? UnitType { get; set; }

    [Display(Name = "Finishing")]
    public FinishingType? FinishingType { get; set; }

    [Display(Name = "Delivery before")]
    public DateOnly? DeliveryBefore { get; set; }

    [Display(Name = "Status")]
    public UnitStatus? Status { get; set; } = UnitStatus.Available;

    [Display(Name = "Sort by")]
    public string Sort { get; set; } = "newest";

    public int Page { get; set; } = 1;

    public PagedList<UnitCardViewModel> Results { get; set; } = new(Array.Empty<UnitCardViewModel>(), 0, 1, 9);

    public List<string> Locations { get; set; } = new();
    public List<int> CompareIds { get; set; } = new();
    public HashSet<int> FavoriteUnitIds { get; set; } = new();
    public bool CanFavorite { get; set; }

    public bool HasFilters =>
        !string.IsNullOrWhiteSpace(Location) || MinPrice.HasValue || MaxPrice.HasValue || MinArea.HasValue ||
        MaxArea.HasValue || Bedrooms.HasValue || UnitType.HasValue || FinishingType.HasValue ||
        DeliveryBefore.HasValue || Status != UnitStatus.Available;
}

public class UnitCardViewModel
{
    public int Id { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public UnitType UnitType { get; set; }
    public FinishingType FinishingType { get; set; }
    public UnitStatus Status { get; set; }
    public decimal Price { get; set; }
    public decimal Area { get; set; }
    public int Bedrooms { get; set; }
    public int Bathrooms { get; set; }
    public DateOnly? DeliveryDate { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string? CoverImageUrl { get; set; }
    public bool IsFavorite { get; set; }
    public bool IsCompared { get; set; }
}

public class UnitDetailsViewModel
{
    public Unit Unit { get; set; } = new();
    public string ProjectName { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string BuildingName { get; set; } = string.Empty;
    public string FloorName { get; set; } = string.Empty;
    public int ProjectId { get; set; }

    public List<UnitMedia> Images { get; set; } = new();
    public UnitMedia? FloorPlan { get; set; }
    public List<UnitMedia> Videos { get; set; } = new();
    public string? CoverImageUrl { get; set; }

    public bool IsFavorite { get; set; }
    public bool IsCompared { get; set; }
    public bool CanFavorite { get; set; }
    public bool CanBookVisit { get; set; }
    public List<UnitCardViewModel> SimilarUnits { get; set; } = new();
    public List<PaymentPlan> PaymentPlans => Unit.PaymentPlans.ToList();
}

public class CompareViewModel
{
    public List<Unit> Units { get; set; } = new();
    public List<UnitCardViewModel> Cards { get; set; } = new();
    public bool CanAddMore => Units.Count < 4;
}

public class CalculatorInput
{
    [Range(0, 1_000_000_000), Display(Name = "Unit price")]
    public decimal Price { get; set; }

    [Range(0, 100), Display(Name = "Down payment %")]
    public decimal DownPaymentPercent { get; set; } = 10;

    [Range(1, 30), Display(Name = "Years")]
    public int Years { get; set; } = 8;

    [Display(Name = "Installment frequency")]
    public InstallmentFrequency Frequency { get; set; } = InstallmentFrequency.Monthly;

    [Range(0, 100), Display(Name = "Annual interest rate % (0 = interest free)")]
    public decimal AnnualInterestRate { get; set; }
}

public class CalculatorResult
{
    public decimal Price { get; set; }
    public decimal DownPayment { get; set; }
    public decimal FinancedAmount { get; set; }
    public decimal InstallmentAmount { get; set; }
    public int NumberOfInstallments { get; set; }
    public InstallmentFrequency Frequency { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal RemainingBalance { get; set; }
    public decimal AnnualInterestRate { get; set; }
    public string FrequencyLabel => Frequency switch
    {
        InstallmentFrequency.Monthly => "monthly",
        InstallmentFrequency.Quarterly => "quarterly",
        _ => "yearly"
    };
}

/// <summary>Customer favorites list (FR-21).</summary>
public class FavoritesViewModel
{
    public List<UnitCardViewModel> Cards { get; set; } = new();
}
