using System;
using System.Collections.Generic;
using SkyCD.SDK.Localization;

namespace SkyCD.Plugin.FileFormat.MyCatalogue.Exceptions;

public sealed class MyCatalogueSizeLimitException(long limitBytes)
    : InvalidOperationException($"Invalid or unsupported MyCatalogue catalog: the database exceeds the {limitBytes / (1024d * 1024 * 1024)} GiB limit."),
        IExceptionTranslationArguments
{
    public IReadOnlyList<object> TranslationArguments { get; } = [limitBytes / (1024d * 1024 * 1024)];
}
