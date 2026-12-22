using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class UpdateDownloadTests
    {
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
