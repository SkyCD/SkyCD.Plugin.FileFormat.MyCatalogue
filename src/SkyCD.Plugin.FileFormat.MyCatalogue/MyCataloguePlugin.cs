using System;
using SkyCD.SDK.Database.Catalog;
using SkyCD.SDK.Database.Catalog.Items;
using System.IO;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;

using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.FileFormats;
using SkyCD.SDK.FileFormats.Detection;
using SkyCD.SDK.FileFormats.Reading;
using SkyCD.Plugin.FileFormat.MyCatalogue.Exceptions;
using SkyCD.Plugin.FileFormat.MyCatalogue.Parsing;

using FsDirectory = SkyCD.IO.FileSystem.Directory;
using TemporaryDirectory = SkyCD.IO.FileSystem.TemporaryDirectory;

namespace SkyCD.Plugin.FileFormat.MyCatalogue;

public sealed class MyCataloguePlugin : IFileReaderCapability, IContentAwareFileFormatCapability
{
    private const string DatabaseFileName = "catalog.mdb";
    private const long MaxDatabaseBytes = 2L * 1024 * 1024 * 1024;

    public FileFormatDescriptor SupportedFormat => new("mycatalogue-mdb", "MyCatalogue catalog (*.mdb)",
        [".mdb"], ["application/x-msaccess"], CanRead: true, CanWrite: false);

    public bool CanHandleContent(Stream stream, string? fileName = null)
    {
        if (!stream.CanRead || !stream.CanSeek) return false;
        var position = stream.Position;
        try
        {
            stream.Position = 0;
            if (stream.Length > MaxDatabaseBytes) return false;
            if (stream is FileStream file)
            {
                MyCatalogueReader.Validate(file.Name);
            }
            else
            {
                using var workspace = FsDirectory.CreateTempDirectory("skycd-mycatalogue-");
                CopyCatalogAsync(stream, workspace, CancellationToken.None).GetAwaiter().GetResult();
                MyCatalogueReader.Validate(workspace.GetFilePath(DatabaseFileName));
            }
            return true;
        }
        catch
        {
            return false;
        }
        finally
        {
            stream.Position = position;
        }
    }

    public async Task ReadAsync(string sourcePath, ICatalog catalog, CancellationToken cancellationToken = default)
    {
        await catalog.Items.ReplaceAsync(ReadRecordsAsync(sourcePath, cancellationToken), cancellationToken);
    }

    private static async IAsyncEnumerable<CatalogItem> ReadRecordsAsync(string path,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var rows = await Task.Run(() => ReadRows(path, cancellationToken), cancellationToken).ConfigureAwait(false);
        foreach (var row in rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return new CatalogItem((string)row["nodeId"]!, (string)row["name"]!, row["kind"] switch
            {
                "media" => CatalogItemKind.Media,
                "folder" => CatalogItemKind.Folder,
                _ => CatalogItemKind.File
            })
            {
                ParentId = (string?)row["parentId"],
                Size = (long?)row.GetValueOrDefault("sizeBytes") ?? 0,
                Properties = new SkyCD.SDK.Database.Catalog.Properties.PropertiesCollection((Dictionary<string, object?>)row["properties"]!)
            };
        }
    }

    private static IReadOnlyList<Dictionary<string, object?>> ReadRows(string path, CancellationToken cancellationToken)
    {
        if (new FileInfo(path).Length > MaxDatabaseBytes)
        {
            throw new MyCatalogueSizeLimitException(MaxDatabaseBytes);
        }

        try
        {
            return MyCatalogueReader.Read(path, progress: null, cancellationToken);
        }
        catch (Exception exception) when (exception is not (OperationCanceledException or MyCatalogueImportException))
        {
            throw new MyCatalogueReadException(exception);
        }
    }

    private static async Task CopyCatalogAsync(
        Stream source, TemporaryDirectory workspace, CancellationToken cancellationToken)
    {
        if (source.CanSeek && source.Length - source.Position > MaxDatabaseBytes)
        {
            throw new MyCatalogueSizeLimitException(MaxDatabaseBytes);
        }

        await using var target = workspace.CreateFile(DatabaseFileName);
        var buffer = new byte[81920];
        long total = 0;
        int read;
        while ((read = await source.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) != 0)
        {
            total += read;
            if (total > MaxDatabaseBytes)
            {
                throw new MyCatalogueSizeLimitException(MaxDatabaseBytes);
            }

            await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
        }
    }

}
