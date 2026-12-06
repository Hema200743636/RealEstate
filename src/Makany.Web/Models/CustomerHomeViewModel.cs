using Makany.Web.Services;

namespace Makany.Web.Models;

/// <summary>The customer home page: a short welcome and shortcuts to the customer features.</summary>
public class CustomerHomeViewModel
{
    public string FullName { get; set; } = string.Empty;
    public int FavoritesCount { get; set; }
    public int CompareCount { get; set; }
    public int UpcomingVisits { get; set; }
    public int PendingRatings { get; set; }
}
