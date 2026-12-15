using SkyCD.SDK.Services;
using System;
using SkyCD.SDK.Capabilities;
using SkyCD.SDK.Localization;

namespace SkyCD.Plugin.FileFormat.MyCatalogue;

public sealed class MyCatalogueTranslations : IPluginCapability
{
    public MyCatalogueTranslations(ITranslationService registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.RegisterCatalog(new EmbeddedTranslationCatalog(typeof(MyCatalogueTranslations).Assembly,
            "SkyCD.Plugin.FileFormat.MyCatalogue.Translations."));
    }
}
