using System.ComponentModel.DataAnnotations;
using Makany.Domain.Common;
using Makany.Domain.Enums;

namespace Makany.Domain.Entities;

/// <summary>Top of the property hierarchy: Project &gt; Building &gt; Floor &gt; Unit.</summary>
public class Project : AuditableEntity, ISoftDeletable
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;

    /// <summary>City / district used by the search "location" filter.</summary>
    [Required, StringLength(120)]
    public string Location { get; set; } = string.Empty;

    [StringLength(200)]
    public string? Address { get; set; }

    [StringLength(2000)]
    public string? Description { get; set; }

    public DateOnly? DeliveryDate { get; set; }

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public ICollection<Building> Buildings { get; set; } = new List<Building>();
    public ICollection<UnitMedia> Media { get; set; } = new List<UnitMedia>();
}

public class Building : AuditableEntity, ISoftDeletable
{
    public int Id { get; set; }

    public int ProjectId { get; set; }
    public Project? Project { get; set; }

    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public ICollection<Floor> Floors { get; set; } = new List<Floor>();
}

public class Floor : AuditableEntity, ISoftDeletable
{
    public int Id { get; set; }

    public int BuildingId { get; set; }
    public Building? Building { get; set; }

    /// <summary>Floor number as displayed (0 = ground floor).</summary>
    public int Number { get; set; }

    [StringLength(80)]
    public string? Name { get; set; }

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public ICollection<Unit> Units { get; set; } = new List<Unit>();
}

public class Unit : AuditableEntity, ISoftDeletable
{
    public int Id { get; set; }

    public int FloorId { get; set; }
    public Floor? Floor { get; set; }

    [Required, StringLength(30)]
    public string UnitNumber { get; set; } = string.Empty;

    public UnitType UnitType { get; set; } = UnitType.Apartment;
    public FinishingType FinishingType { get; set; } = FinishingType.Finished;

    /// <summary>Available / Reserved / Sold. Only Manager and Admin may change it (FR-14, BR-07).</summary>
    public UnitStatus Status { get; set; } = UnitStatus.Available;

    [Range(0, 1_000_000_000)]
    public decimal Price { get; set; }

    [Range(0, 100_000)]
    public decimal Area { get; set; }

    [Range(0, 20)]
    public int Bedrooms { get; set; }

    [Range(0, 20)]
    public int Bathrooms { get; set; }

    public DateOnly? DeliveryDate { get; set; }

    [StringLength(2000)]
    public string? Description { get; set; }

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public ICollection<PaymentPlan> PaymentPlans { get; set; } = new List<PaymentPlan>();
    public ICollection<UnitMedia> Media { get; set; } = new List<UnitMedia>();

    public string DisplayName => $"{UnitType} {UnitNumber}";
}

/// <summary>Payment option of a unit (FR-13). Informational only (BR-13).</summary>
public class PaymentPlan : AuditableEntity
{
    public int Id { get; set; }

    public int UnitId { get; set; }
    public Unit? Unit { get; set; }

    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [Range(0, 100)]
    public decimal DownPaymentPercent { get; set; }

    [Range(1, 30)]
    public int Years { get; set; }

    public InstallmentFrequency Frequency { get; set; } = InstallmentFrequency.Monthly;

    /// <summary>Annual interest rate in percent; 0 keeps the plan interest-free.</summary>
    [Range(0, 100)]
    public decimal AnnualInterestRate { get; set; }

    public int PeriodsPerYear => Frequency switch
    {
        InstallmentFrequency.Monthly => 12,
        InstallmentFrequency.Quarterly => 4,
        _ => 1
    };
}

/// <summary>Images, videos, floor plans and 360° tours for a unit or a project (FR-44..FR-46, Admin only in this build).</summary>
public class UnitMedia : AuditableEntity
{
    public int Id { get; set; }

    public int? UnitId { get; set; }
    public Unit? Unit { get; set; }

    public int? ProjectId { get; set; }
    public Project? Project { get; set; }

    public MediaType MediaType { get; set; } = MediaType.Image;

    [Required, StringLength(500)]
    public string Url { get; set; } = string.Empty;

    /// <summary>Caption; for 360° scenes it is the room name shown on the floor plan.</summary>
    [StringLength(120)]
    public string? Title { get; set; }

    public bool IsCover { get; set; }

    public int SortOrder { get; set; }

    public long? FileSizeBytes { get; set; }
}
