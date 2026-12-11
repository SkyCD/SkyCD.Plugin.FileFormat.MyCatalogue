using System;

namespace SkyCD.Plugin.FileFormat.MyCatalogue.Exceptions;

public sealed class MyCatalogueReadException(Exception innerException)
    : InvalidOperationException("Invalid or unsupported MyCatalogue catalog: the database could not be read.", innerException);
