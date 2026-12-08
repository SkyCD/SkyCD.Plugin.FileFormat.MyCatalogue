using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.FileFormats;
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
            await using var source = File.OpenRead(path);
            var result = await new MyCataloguePlugin(TestTemporaryFiles.Instance).ReadAsync(Request(source));
            Assert.True(result.Success, result.Error);
            var documents = Assert.IsAssignableFrom<IReadOnlyList<Dictionary<string, object?>>>(result.Payload);
            Assert.Equal(3, documents.Count);
            Assert.All(documents, document => Assert.Equal("folder", document["kind"]));
            Assert.Equal("group:mycatalogue:1", documents.Single(document => document["nodeId"] as string == "group:mycatalogue:2")["parentId"]);
            Assert.Contains(documents, document => document["name"] as string == "Empty group");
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
            await using var source = File.OpenRead(path);
            var result = await new MyCataloguePlugin(TestTemporaryFiles.Instance).ReadAsync(Request(source));
            Assert.False(result.Success);
            Assert.Contains(message, result.Error, StringComparison.OrdinalIgnoreCase);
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
                var result = await plugin.ReadAsync(Request(stream));
                Assert.False(result.Success);
                Assert.Contains("MyCatalogue", result.Error, StringComparison.OrdinalIgnoreCase);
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
        using var source = new OversizedStream();
        var plugin = new MyCataloguePlugin(TestTemporaryFiles.Instance);
        Assert.False(plugin.CanHandleContent(source));
        var result = await plugin.ReadAsync(Request(source));
        Assert.False(result.Success);
        Assert.Contains("2 GiB", result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReadAsync_CancellationDuringImportIsPropagated()
    {
        using var workspace = new TestWorkspace();
        var directory = workspace.CreateDirectory("catalog");
        try
        {
            var path = Path.Combine(directory, "catalog.mdb");
            MyCatalogueFixture.Create(path);
            using var cancellation = new CancellationTokenSource();
            await using var source = File.OpenRead(path);
            var request = new FileFormatReadRequest
            {
                FormatId = "mycatalogue-mdb",
                Source = source,
                Progress = new CancelProgress(cancellation)
            };
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new MyCataloguePlugin(TestTemporaryFiles.Instance).ReadAsync(request, cancellation.Token));
            Assert.Single(Directory.GetFiles(directory));
        }
        finally { workspace.Dispose(); }
    }

    [Fact]
    public async Task WriteAsync_IsReadOnly()
    {
        using var target = new MemoryStream();
        var result = await new MyCataloguePlugin(TestTemporaryFiles.Instance).WriteAsync(new FileFormatWriteRequest
        {
            FormatId = "mycatalogue-mdb",
            Target = target,
            Payload = new object()
        });
        Assert.False(result.Success);
        Assert.Contains("read-only", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    private static FileFormatReadRequest Request(Stream source) => new()
    {
        FormatId = "mycatalogue-mdb",
        FileName = "catalog.mdb",
        Source = source
    };

    private sealed class OversizedStream : MemoryStream
    {
        public override long Length => 2L * 1024 * 1024 * 1024 + 1;
    }

    private sealed class CancelProgress(CancellationTokenSource source) : IProgress<int>
    {
        public void Report(int value)
        {
            if (value >= 25) source.Cancel();
        }
    }
}
