using System;
using System.IO;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class UpdateManifestTests
    {
        private const string Manifest = """
        {
          "version": "2.7.0",
          "page": "https://example.invalid/releases/v2.7.0",
          "assets": [
            { "name": "ClickShow-Setup-2.7.0.exe", "url": "https://example.invalid/full.exe", "sha256": "ABCDEF", "size": 123 },
            { "name": "ClickShow-Setup-2.7.0-lite.exe", "url": "https://example.invalid/lite.exe", "sha256": "sha256:123456", "size": 456 }
          ]
        }
        """;

        [Fact]
        public void Parse_SelectsAssetMatchingCurrentDistribution()
        {
            var full = UpdateManifest.Parse(Manifest, isLite: false);
            var lite = UpdateManifest.Parse(Manifest, isLite: true);

            Assert.Equal(new Version(2, 7, 0), full.Version);
            Assert.Equal("v2.7.0", full.Tag);
            Assert.Equal("ClickShow-Setup-2.7.0.exe", full.AssetName);
            Assert.Equal("ABCDEF", full.AssetSha256);
            Assert.Equal(123, full.AssetSize);
            Assert.Equal("ClickShow-Setup-2.7.0-lite.exe", lite.AssetName);
            Assert.Equal("123456", lite.AssetSha256);
            Assert.Equal(456, lite.AssetSize);
        }

        [Fact]
        public void Parse_DoesNotOfferTheWrongDistributionAsset()
        {
            const string onlyLite = """
            {
              "version": "2.7.0",
              "assets": [
                { "name": "ClickShow-Setup-2.7.0-lite.exe", "url": "https://example.invalid/lite.exe" }
              ]
            }
            """;
            var full = UpdateManifest.Parse(onlyLite, isLite: false);

            Assert.False(full.HasAsset);
            Assert.Equal(UpdateManifest.DefaultReleasePage, full.ReleasePage);
        }

        [Fact]
        public void Parse_RejectsMissingOrInvalidVersion()
        {
            Assert.Throws<InvalidDataException>(() =>
                UpdateManifest.Parse("{\"assets\":[]}", isLite: false));
            Assert.Throws<InvalidDataException>(() =>
                UpdateManifest.Parse("{\"version\":\"chrome\"}", isLite: false));
        }

        [Fact]
        public void RepositoryManifest_IsValidAndContainsBothSetupFlavors()
        {
            var root = TestPaths.RepositoryRoot;
            var json = File.ReadAllText(Path.Combine(root, "docs", "latest.json"));
            var version = File.ReadAllText(Path.Combine(root, "version.txt")).Trim();
            var full = UpdateManifest.Parse(json, isLite: false);
            var lite = UpdateManifest.Parse(json, isLite: true);

            Assert.Equal(new Version(version), full.Version);
            Assert.True(full.HasAsset);
            Assert.True(lite.HasAsset);
            Assert.NotEqual(full.AssetName, lite.AssetName);
            Assert.Matches("^[0-9A-Fa-f]{64}$", full.AssetSha256);
            Assert.Matches("^[0-9A-Fa-f]{64}$", lite.AssetSha256);
            Assert.True(full.AssetSize > 0);
            Assert.True(lite.AssetSize > 0);
        }
    }
}
