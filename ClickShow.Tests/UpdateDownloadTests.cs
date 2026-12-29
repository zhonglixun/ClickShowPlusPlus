using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class UpdateDownloadTests
    {
        [Fact]
        public async Task StreamingReportsBytesActuallyWrittenAndStopsOnCancellation()
        {
            var data = new byte[200000];
            new Random(17).NextBytes(data);
            using var input = new MemoryStream(data);
            using var output = new MemoryStream();
            var progress = new List<int>();
            await UpdateDownload.CopyAsync(input, output, data.Length, (bytes, percent) =>
            {
                Assert.Equal(output.Length, bytes);
                Assert.Equal(bytes * 100 / data.Length, percent);
                progress.Add(percent);
            }, default);
            Assert.Equal(data, output.ToArray());
            Assert.True(progress.Count > 1);
            Assert.Equal(100, progress[^1]);

            using var cancel = new CancellationTokenSource();
            input.Position = 0;
            output.SetLength(0);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                UpdateDownload.CopyAsync(input, output, data.Length, (_, _) => cancel.Cancel(), cancel.Token));
            Assert.InRange(output.Length, 1, data.Length - 1);
        }

        [Theory]
        [InlineData(2)]
        [InlineData(0)]
        [InlineData(4)]
        public async Task StreamingRejectsWrongLengthsBeforeWritingPastManifestSize(int declared)
        {
            using var input = new MemoryStream(new byte[3]);
            using var output = new MemoryStream();
            await Assert.ThrowsAsync<InvalidDataException>(() =>
                UpdateDownload.CopyAsync(input, output, declared, null, default));
            Assert.True(output.Length <= declared);
        }

        [Theory]
        [InlineData("https://release-assets.githubusercontent.com/asset?token=example", true)]
        [InlineData("https://release-assets.githubusercontent.com.example.org/asset", false)]
        [InlineData("https://example.org@objects.githubusercontent.com/file", false)]
        [InlineData("http://release-assets.githubusercontent.com/file", false)]
        [InlineData("https://github.com/other/repo/releases/download/file", false)]
        public void RedirectsStayOnKnownOrigins(string url, bool allowed)
        {
            Assert.Equal(allowed, UpdateDownload.IsAssetLocation(new Uri(url)));
        }

        [Fact]
        public async Task RejectsTruncatedOrChangedContent()
        {
            var data = new byte[] { 2, 7, 1 };
            var digest = Convert.ToHexString(SHA256.HashData(data));
            var package = UpdateManifest.Parse($$"""
                {"version":"2.7.1","assets":[
                    {"name":"ClickShow-Setup-2.7.1.exe","size":3,"sha256":"{{digest}}",
                     "url":"https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v2.7.1/ClickShow-Setup-2.7.1.exe"}]}
                """, false);
            await UpdateDownload.VerifyAsync(package, new MemoryStream(data), default);
            await Assert.ThrowsAsync<InvalidDataException>(() =>
                UpdateDownload.VerifyAsync(package, new MemoryStream(new byte[2]), default));
            await Assert.ThrowsAsync<InvalidDataException>(() =>
                UpdateDownload.VerifyAsync(package, new MemoryStream(new byte[3]), default));
        }
    }
}
