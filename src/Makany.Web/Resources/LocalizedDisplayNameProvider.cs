using System.ComponentModel.DataAnnotations;
using System.Linq;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.Extensions.Localization;

namespace Makany.Web.Resources;

/// <summary>
/// Localizes form labels of model properties that have no [Display] attribute, by looking the
/// property name up in SharedResource. Properties with a [Display] name are handled by the
/// data-annotations localizer, so this leaves them alone.
/// </summary>
public class LocalizedDisplayNameProvider : IDisplayMetadataProvider
{
    private readonly IStringLocalizer<SharedResource> _localizer;

    public LocalizedDisplayNameProvider(IStringLocalizer<SharedResource> localizer) => _localizer = localizer;

    public void CreateDisplayMetadata(DisplayMetadataProviderContext context)
    {
        var name = context.Key.Name;
        if (string.IsNullOrEmpty(name)) return;
        if (context.Attributes.OfType<DisplayAttribute>().Any()) return;

        // Resolve on every render, not here: MVC builds this metadata once and caches it for the
        // process, so a lookup made now would freeze the label to whichever language came first.
        context.DisplayMetadata.DisplayName = () =>
        {
            var localized = _localizer[name];
            return localized.ResourceNotFound ? name : localized.Value;
        };
    }
}
