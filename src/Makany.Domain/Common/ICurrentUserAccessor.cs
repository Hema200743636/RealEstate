namespace Makany.Domain.Common;

/// <summary>Supplies the acting user to the data layer so audit columns can be filled automatically (NFR-10).</summary>
public interface ICurrentUserAccessor
{
    string? UserId { get; }
}
