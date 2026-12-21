using SkyCD.SDK.Localization;
using System;
using SkyCD.SDK.Plugins;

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
