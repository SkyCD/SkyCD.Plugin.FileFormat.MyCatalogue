using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.FileFormats;
using SkyCD.SDK.Services;
using SkyCD.Plugin.FileFormat.MyCatalogue.Exceptions;
using SkyCD.Plugin.FileFormat.MyCatalogue.Parsing;

namespace SkyCD.Plugin.FileFormat.MyCatalogue;

public sealed class MyCataloguePlugin(IPluginTemporaryFileService temporaryFiles) : IFileFormatPluginCapability, IContentAwareFileFormatCapability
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
                using var workspace = temporaryFiles.CreateDirectory();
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

    public async Task<FileFormatReadResult> ReadAsync(FileFormatReadRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (request.Source.CanSeek) request.Source.Position = 0;
            using var workspace = temporaryFiles.CreateDirectory();
            await CopyCatalogAsync(request.Source, workspace, cancellationToken).ConfigureAwait(false);
            var databasePath = workspace.GetFilePath(DatabaseFileName);
            request.Progress?.Report(10);
            var rows = await Task.Run(() => MyCatalogueReader.Read(databasePath, request.Progress, cancellationToken),
                cancellationToken).ConfigureAwait(false);
            request.Progress?.Report(100);
            return new FileFormatReadResult { Success = true, Payload = rows };
        }
        catch (OperationCanceledException) { throw; }
        catch (MyCatalogueImportException exception)
        {
            return new FileFormatReadResult { Success = false, Error = exception.Message };
        }
        catch (Exception)
        {
            return new FileFormatReadResult
            {
                Success = false,
                Error = "Invalid or unsupported MyCatalogue catalog: the database could not be read."
            };
        }
    }

    public Task<FileFormatWriteResult> WriteAsync(FileFormatWriteRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(new FileFormatWriteResult { Success = false, Error = "MyCatalogue import is read-only." });

    private static async Task CopyCatalogAsync(
        Stream source, IPluginTemporaryDirectoryLease workspace, CancellationToken cancellationToken)
    {
        if (source.CanSeek && source.Length - source.Position > MaxDatabaseBytes)
        {
            throw LimitExceeded();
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
                throw LimitExceeded();
            }

            await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
        }
    }

    private static MyCatalogueImportException LimitExceeded() =>
        new("the database exceeds the 2 GiB limit.");
}
