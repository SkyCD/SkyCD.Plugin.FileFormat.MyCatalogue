using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.FileFormats;
using SkyCD.SDK.Capabilities.Catalog;
using SkyCD.Plugin.FileFormat.MyCatalogue.Exceptions;
using SkyCD.TestSupport;
using UCanAccess.File;
using Xunit;

namespace SkyCD.Plugin.FileFormat.MyCatalogue.Tests;

public sealed class MyCataloguePluginTests
{
    [Fact]
    public async Task ReadAsync_PreservesGroupsEvenWithoutDisks()
    {
        using var workspace = new TestWorkspace();
        var directory = workspace.CreateDirectory("catalog");
        try
        {
            var path = Path.Combine(directory, "catalog.mdb");
            MyCatalogueFixture.Create(path, "groups-only");
            var documents = await new MyCataloguePlugin(TestTemporaryFiles.Instance).ReadAsync(path).Records.ToArrayAsync();
            Assert.Equal(3, documents.Length);
            Assert.All(documents, document => Assert.Equal(CatalogRecordKind.Folder, document.Kind));
            Assert.Equal("group:mycatalogue:1", documents.Single(document => document.Id == "group:mycatalogue:2").ParentId);
            Assert.Contains(documents, document => document.Name == "Empty group");
        }
        finally { workspace.Dispose(); }
    }

    [Theory]
    [InlineData("group-cycle", "cycle")]
    [InlineData("item-cycle", "cycle")]
    [InlineData("missing-group", "missing group")]
    [InlineData("missing-parent", "missing parent")]
    [InlineData("file-parent", "not a directory")]
    [InlineData("cross-disk", "same disk")]
    [InlineData("negative-size", "Items.Bytes")]
    [InlineData("duplicate-id", "duplicate item")]
    [InlineData("null-id", "Items.ID_Item")]
    [InlineData("null-parent", "Items.Item_ID")]
    [InlineData("missing-crc", "Items.CRC32")]
    [InlineData("missing-column", "Groups.GroupName")]
    [InlineData("version", "version 1.2")]
    public async Task ReadAsync_RejectsInvalidRelationshipsAndValues(string variant, string message)
    {
        using var workspace = new TestWorkspace();
        var directory = workspace.CreateDirectory("catalog");
        try
        {
            var path = Path.Combine(directory, "catalog.mdb");
            MyCatalogueFixture.Create(path, variant);
            var result = await Assert.ThrowsAsync<MyCatalogueImportException>(async () =>
                await new MyCataloguePlugin(TestTemporaryFiles.Instance).ReadAsync(path).Records.ToArrayAsync());
            Assert.Contains(message, result.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally { workspace.Dispose(); }
    }

    [Fact]
    public async Task DetectionAndRead_RejectTruncatedUnrelatedAndUnsupportedCatalogs()
    {
        using var workspace = new TestWorkspace();
        var directory = workspace.CreateDirectory("catalog");
        try
        {
            var path = Path.Combine(directory, "catalog.mdb");
            MyCatalogueFixture.Create(path);
            var bytes = await File.ReadAllBytesAsync(path);
            var unrelated = Path.Combine(directory, "unrelated.mdb");
            using (var database = UCanAccess.File.Database.Create(unrelated, version: "2003"))
                database.CreateTable("ItemList", [new ColumnBuilder("Name", DataType.Text).WithLength(100)]);
            var plugin = new MyCataloguePlugin(TestTemporaryFiles.Instance);
            foreach (var invalid in new[] { bytes[..128], "not a database"u8.ToArray(), await File.ReadAllBytesAsync(unrelated) })
            {
                using var stream = new MemoryStream(invalid);
                Assert.False(plugin.CanHandleContent(stream));
                var invalidPath = Path.Combine(directory, "invalid.mdb");
                await File.WriteAllBytesAsync(invalidPath, invalid);
                var result = await Assert.ThrowsAnyAsync<InvalidOperationException>(async () =>
                    await plugin.ReadAsync(invalidPath).Records.ToArrayAsync());
                Assert.Contains("MyCatalogue", result.Message, StringComparison.OrdinalIgnoreCase);
            }
            var unsupported = Path.Combine(directory, "unsupported.mdb");
            MyCatalogueFixture.Create(unsupported, "version");
            await using var unsupportedStream = File.OpenRead(unsupported);
            Assert.False(plugin.CanHandleContent(unsupportedStream));
        }
        finally { workspace.Dispose(); }
    }

    [Fact]
    public async Task ReadAsync_RejectsDatabaseOverSizeLimit()
    {
        using var workspace = new TestWorkspace();
        var path = Path.Combine(workspace.Root, "oversized.mdb");
        await using (var stream = File.Create(path))
        {
            stream.SetLength(2L * 1024 * 1024 * 1024 + 1);
            Assert.False(new MyCataloguePlugin(TestTemporaryFiles.Instance).CanHandleContent(stream));
        }

        var plugin = new MyCataloguePlugin(TestTemporaryFiles.Instance);
        var failure = await Assert.ThrowsAsync<MyCatalogueSizeLimitException>(async () =>
            await plugin.ReadAsync(path).Records.ToArrayAsync());
        Assert.Contains("2 GiB", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReadAsync_CancellationDuringImportIsPropagated()
    {
        using var workspace = new TestWorkspace();
        var path = Path.Combine(workspace.Root, "catalog.mdb");
        MyCatalogueFixture.Create(path);
        using var cancellation = new CancellationTokenSource();
        var plugin = new MyCataloguePlugin(TestTemporaryFiles.Instance);
        await using var records = plugin.ReadAsync(path, cancellation.Token).Records.GetAsyncEnumerator();
        Assert.True(await records.MoveNextAsync());

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await records.MoveNextAsync());
        Assert.Single(Directory.GetFiles(workspace.Root));
    }

    [Fact]
    public void ReadOnlyCapabilityDoesNotExposeAWriter()
    {
        var plugin = new MyCataloguePlugin(TestTemporaryFiles.Instance);
        Assert.IsAssignableFrom<IFileReader>(plugin);
        Assert.False(plugin.SupportedFormat.CanWrite);
        Assert.False(typeof(IFileWriter).IsAssignableFrom(typeof(MyCataloguePlugin)));
    }
}
