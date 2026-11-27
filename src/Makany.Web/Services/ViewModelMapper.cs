using Makany.Domain.Entities;
using Makany.Web.ViewModels.Units;

namespace Makany.Web.Services;

public static class ViewModelMapper
{
    public static UnitCardViewModel ToCard(this Unit unit, IReadOnlySet<int>? favoriteIds = null, IReadOnlyCollection<int>? compareIds = null)
    {
        var media = unit.Media?.ToList() ?? new List<UnitMedia>();
        return new UnitCardViewModel
        {
            Id = unit.Id,
            UnitNumber = unit.UnitNumber,
            UnitType = unit.UnitType,
            FinishingType = unit.FinishingType,
            Status = unit.Status,
            Price = unit.Price,
            Area = unit.Area,
            Bedrooms = unit.Bedrooms,
            Bathrooms = unit.Bathrooms,
            DeliveryDate = unit.DeliveryDate,
            ProjectName = unit.Floor?.Building?.Project?.Name ?? string.Empty,
            Location = unit.Floor?.Building?.Project?.Location ?? string.Empty,
            CoverImageUrl = media.FirstOrDefault(m => m.IsCover)?.Url ?? media.FirstOrDefault(m => m.MediaType == Domain.Enums.MediaType.Image)?.Url,
            IsFavorite = favoriteIds?.Contains(unit.Id) == true,
            IsCompared = compareIds?.Contains(unit.Id) == true
        };
    }
}
