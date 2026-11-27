using Microsoft.AspNetCore.WebUtilities;

namespace Makany.Web.ViewModels.Common;

/// <summary>Builds page links that keep the current query string.</summary>
public class PaginationModel
{
    public int Page { get; init; }
    public int TotalPages { get; init; }
    public string BasePath { get; init; } = string.Empty;
    public Dictionary<string, string?> Query { get; init; } = new();

    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;

    public string Link(int page)
    {
        var query = new Dictionary<string, string?>(Query) { ["page"] = page.ToString() };
        return QueryHelpers.AddQueryString(BasePath, query);
    }
}
