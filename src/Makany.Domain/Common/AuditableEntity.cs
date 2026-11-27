namespace Makany.Domain.Common;

/// <summary>Base type for records that keep created/updated audit information (NFR-10).</summary>
public abstract class AuditableEntity
{
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public string? CreatedById { get; set; }
    public string? UpdatedById { get; set; }
}

/// <summary>Records that are never hard-deleted; history is preserved (BR-12, FR-15).</summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; set; }
    DateTime? DeletedAt { get; set; }
}

public static class SoftDeleteExtensions
{
    public static void SoftDelete(this ISoftDeletable entity)
    {
        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;
    }
}
