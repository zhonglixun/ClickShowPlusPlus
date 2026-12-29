using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class UpdateManifestTests
    {
        private const string Releases = "https://github.com/zhonglixun/ClickShowPlusPlus/releases";
        private const string TagPage = Releases + "/tag/v2.7.1";
        private const string Download = Releases + "/download/v2.7.1/";
        private const string Full = "ClickShow-Setup-2.7.1.exe";
        private const string Lite = "ClickShow-Setup-2.7.1-lite.exe";
        private const string Hash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
        private const string SharedCore = @"D:\dotnet\shared\Microsoft.NETCore.App\8.0.12\System.Private.CoreLib.dll";

        private static JsonObject Setup(string name = Full) => new()
        {
            ["name"] = name,
            ["url"] = Download + name,
            ["sha256"] = Hash,
            ["size"] = 123
        };

        private static string Manifest(params JsonObject[] assets) =>
            JsonSerializer.Serialize(new { version = "v2.7.1", page = TagPage, assets });

        private static void AssertPageOnly(UpdatePackageInfo package, string page = TagPage)
        {
            Assert.False(package.HasAsset);
            Assert.Equal(new Version(2, 7, 1), package.Version);
            Assert.Equal("v2.7.1", package.Tag);
            Assert.Equal(page, package.ReleasePage);
            Assert.Null(package.AssetName);
            Assert.Null(package.AssetUrl);
            Assert.Null(package.AssetSha256);
            Assert.Equal(0, package.AssetSize);
        }

        [Fact]
        public void Parse_SelectsAssetMatchingCurrentDistribution()
        {
            var liteSetup = Setup(Lite);
            liteSetup["sha256"] = "sha256:" + Hash.ToUpperInvariant();
            liteSetup["size"] = 456;
            var json = Manifest(Setup(), liteSetup);
            var full = UpdateManifest.Parse(json, isLite: false);
            var lite = UpdateManifest.Parse(json, isLite: true);

            Assert.True(full.HasAsset);
            Assert.Equal(new Version(2, 7, 1), full.Version);
            Assert.Equal("v2.7.1", full.Tag);
            Assert.Equal(TagPage, full.ReleasePage);
            Assert.Equal(Full, full.AssetName);
            Assert.Equal(Download + Full, full.AssetUrl);
            Assert.Equal(Hash, full.AssetSha256);
            Assert.Equal(123, full.AssetSize);
            Assert.True(lite.HasAsset);
            Assert.Equal(Lite, lite.AssetName);
            Assert.Equal(Download + Lite, lite.AssetUrl);
            Assert.Equal(Hash.ToUpperInvariant(), lite.AssetSha256);
            Assert.Equal(456, lite.AssetSize);
        }

        [Fact]
        public void Parse_DoesNotOfferTheWrongDistributionAsset()
        {
            AssertPageOnly(UpdateManifest.Parse(Manifest(Setup(Lite)), isLite: false));
            AssertPageOnly(UpdateManifest.Parse(Manifest(Setup()), isLite: true));
        }

        [Fact]
        public void HasAsset_RequiresBindingToTheRequestedDistribution()
        {
            var package = new UpdatePackageInfo
            {
                Version = new Version(2, 7, 1),
                Tag = "v2.7.1",
                ReleasePage = TagPage,
                AssetName = Lite,
                AssetUrl = Download + Lite,
                AssetSha256 = Hash,
                AssetSize = 123
            };
            Assert.False(package.HasAsset);
        }

        [Fact]
        public void Parse_MissingPageAndAssetsUsesOfficialReleases()
        {
            AssertPageOnly(UpdateManifest.Parse("{\"version\":\"2.7.1\"}", isLite: true), Releases);
        }

        [Fact]
        public void Parse_ReadsLocalizedHighlightsWithoutChangingAssetValidation()
        {
            var json = JsonSerializer.Serialize(new
            {
                version = "2.7.1",
                page = TagPage,
                assets = new[] { Setup() },
                whatsNew = new Dictionary<string, object>
                {
                    ["zh-CN"] = new
                    {
                        title = " 凝光\n新体验 ",
                        summary = "这一版值得关注的改进",
                        highlights = new[]
                        {
                            new { title = "按住反馈", description = "新增凝光按住环", demo = "hold" },
                            new { title = "性能优化", description = "启动更快", demo = (string)null }
                        }
                    },
                    ["en-US"] = new
                    {
                        title = "Glow",
                        highlights = new[]
                        {
                            new { title = "Hold feedback", description = "A new hold ring" }
                        }
                    }
                }
            });

            var package = UpdateManifest.Parse(json, isLite: false);
            Assert.True(package.HasAsset);
            Assert.NotNull(package.WhatsNew);
            Assert.True(package.WhatsNew.HasAny);

            var zh = package.WhatsNew.Resolve("zh-CN");
            Assert.Equal("凝光 新体验", zh.Title);
            Assert.Equal("这一版值得关注的改进", zh.Summary);
            Assert.Equal(2, zh.Items.Count);
            Assert.Equal("按住反馈", zh.Items[0].Title);
            Assert.True(zh.Items[0].HasDescription);
            Assert.Equal(UpdateDemoKind.Hold, zh.Items[0].Demo);
            Assert.True(zh.Items[0].HasDemo);
            Assert.Equal(UpdateDemoKind.None, zh.Items[1].Demo);
            Assert.False(zh.Items[1].HasDemo);

            Assert.Equal("Glow", package.WhatsNew.Resolve("fr-FR").Title);
            Assert.Equal("Hold feedback", package.WhatsNew.Resolve("ja-JP").Items[0].Title);
        }

        [Fact]
        public void Parse_IgnoresEmptyOrUnsupportedHighlightsAndCapsItems()
        {
            var json = JsonSerializer.Serialize(new
            {
                version = "2.7.1",
                whatsNew = new Dictionary<string, object>
                {
                    ["zh-CN"] = new { highlights = Array.Empty<object>() },
                    ["xx-XX"] = new
                    {
                        highlights = new[] { new { title = "unsupported" } }
                    },
                    ["en-US"] = new
                    {
                        highlights = new[]
                        {
                            new { title = "one", demo = "unknown" },
                            new { title = "two", demo = (string)null },
                            new { title = "three", demo = (string)null },
                            new { title = "four", demo = (string)null },
                            new { title = "five", demo = (string)null },
                            new { title = "six", demo = (string)null },
                            new { title = "seven", demo = (string)null }
                        }
                    }
                }
            });

            var package = UpdateManifest.Parse(json, isLite: false);
            Assert.NotNull(package.WhatsNew);
            var content = package.WhatsNew.Resolve("zh-CN");
            Assert.Equal("one", content.Items[0].Title);
            Assert.Equal(6, content.Items.Count);
            Assert.Null(UpdateManifest.Parse(
                "{\"version\":\"2.7.1\",\"whatsNew\":{\"zh-CN\":{\"highlights\":[]}}}",
                isLite: false).WhatsNew);
        }

        [Theory]
        [InlineData("ripple", UpdateDemoKind.Ripple)]
        [InlineData("click", UpdateDemoKind.Ripple)]
        [InlineData("hold", UpdateDemoKind.Hold)]
        [InlineData("scroll", UpdateDemoKind.Scroll)]
        [InlineData("hover", UpdateDemoKind.Hover)]
        [InlineData("trail", UpdateDemoKind.Trail)]
        [InlineData("unknown", UpdateDemoKind.None)]
        public void Parse_MapsOnlyKnownVisualDemos(string demo, UpdateDemoKind expected)
        {
            var json = JsonSerializer.Serialize(new
            {
                version = "2.7.1",
                whatsNew = new Dictionary<string, object>
                {
                    ["en-US"] = new
                    {
                        highlights = new[] { new { title = "Visual change", demo } }
                    }
                }
            });

            var package = UpdateManifest.Parse(json, isLite: false);
            Assert.Equal(expected, package.WhatsNew.Resolve("en-US").Items[0].Demo);
        }

        [Theory]
        [InlineData("ClickShow-Setup-2.7.0.exe")]
        [InlineData("ClickShow-Setup-2.7.1.exe.cmd")]
        [InlineData("ClickShow-Setup-2.7.1-lite-extra.exe")]
        [InlineData("ClickShowPlusPlus-Portable-2.7.1.zip")]
        [InlineData("../" + Full)]
        [InlineData("Other-Setup-2.7.1.exe")]
        public void Parse_RequiresExactSetupNameEvenWhenUrlMatchesName(string name)
        {
            AssertPageOnly(UpdateManifest.Parse(Manifest(Setup(name)), isLite: false));
        }

        [Theory]
        [InlineData("http://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v2.7.1/" + Full)]
        [InlineData("https://github.com.example.org/zhonglixun/ClickShowPlusPlus/releases/download/v2.7.1/" + Full)]
        [InlineData("https://github.com@evil.example/zhonglixun/ClickShowPlusPlus/releases/download/v2.7.1/" + Full)]
        [InlineData("https://github.com/other/ClickShowPlusPlus/releases/download/v2.7.1/" + Full)]
        [InlineData(Releases + "/download/v2.7.0/" + Full)]
        [InlineData(Download + Lite)]
        [InlineData(Download + "../v2.7.1/" + Full)]
        [InlineData(Download + "%2f" + Full)]
        [InlineData(Download + Full + "?download=1")]
        [InlineData(Download + Full + "#fragment")]
        [InlineData("file:///C:/setup.exe")]
        public void Parse_RequiresCanonicalOfficialDownloadUrl(string url)
        {
            var asset = Setup();
            asset["url"] = url;
            AssertPageOnly(UpdateManifest.Parse(Manifest(asset), isLite: false));
        }

        [Theory]
        [InlineData("name")]
        [InlineData("url")]
        [InlineData("size")]
        [InlineData("sha256")]
        public void Parse_RequiresAllAssetFields(string field)
        {
            var asset = Setup();
            asset.Remove(field);
            AssertPageOnly(UpdateManifest.Parse(Manifest(asset), isLite: false));
        }

        [Theory]
        [InlineData("sha256", "ABCDEF")]
        [InlineData("sha256", Hash + "0")]
        [InlineData("sha256", "sha512:" + Hash)]
        [InlineData("sha256", "sha256:sha256:" + Hash)]
        [InlineData("sha256", "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdeg")]
        [InlineData("size", 0)]
        [InlineData("size", -1)]
        [InlineData("size", 1.25)]
        [InlineData("size", "123")]
        [InlineData("size", null)]
        public void Parse_RequiresSha256AndPositiveIntegerSize(string field, object value)
        {
            var asset = Setup();
            asset[field] = JsonSerializer.SerializeToNode(value);
            AssertPageOnly(UpdateManifest.Parse(Manifest(asset), isLite: false));
        }

        [Fact]
        public void Parse_SkipsInvalidCandidatesWithoutMixingFields()
        {
            var missingSize = Setup();
            missingSize.Remove("size");
            var missingHash = Setup();
            missingHash.Remove("sha256");
            AssertPageOnly(UpdateManifest.Parse(Manifest(missingSize, missingHash), isLite: false));
            Assert.True(UpdateManifest.Parse(Manifest(missingSize, missingHash, Setup()), isLite: false).HasAsset);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("file:///C:/setup.exe")]
        [InlineData("https://example.invalid/releases/v2.7.1")]
        [InlineData(Releases + "/tag/v2.7.0")]
        [InlineData(TagPage + "/../../issues")]
        [InlineData(Download + Full)]
        public void Parse_FallsBackToOfficialReleasesForUntrustedPage(string page)
        {
            var json = JsonSerializer.Serialize(new { version = "2.7.1", page });
            AssertPageOnly(UpdateManifest.Parse(json, isLite: false), Releases);
        }

        [Theory]
        [InlineData("{\"assets\":[]}")]
        [InlineData("{\"version\":\"chrome\"}")]
        [InlineData("{\"version\":\"2.7.1/../2.7.0\"}")]
        [InlineData("{\"version\":\"2.07.1\"}")]
        public void Parse_RejectsMissingOrInvalidVersion(string json)
        {
            Assert.Throws<InvalidDataException>(() => UpdateManifest.Parse(json, isLite: false));
        }

        [Theory]
        [InlineData("", SharedCore, true)]
        [InlineData("", "", false)]
        [InlineData("", null, false)]
        [InlineData("", @"D:\ClickShow\System.Private.CoreLib.dll", false)]
        [InlineData(@"D:\Debug\ClickShow.dll", SharedCore, false)]
        [InlineData(@"D:\ClickShow\ClickShow.dll", @"D:\ClickShow\System.Private.CoreLib.dll", false)]
        public void IsLiteLayout_RequiresBundledAppAndSharedRuntime(string app, string core, bool expected)
        {
            Assert.Equal(expected, UpdateManifest.IsLiteLayout(app, core));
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
            Assert.Equal($"{Releases}/tag/v{version}", full.ReleasePage);
            Assert.Equal($"ClickShow-Setup-{version}.exe", full.AssetName);
            Assert.Equal($"ClickShow-Setup-{version}-lite.exe", lite.AssetName);
            Assert.Matches("^[0-9A-Fa-f]{64}$", full.AssetSha256);
            Assert.Matches("^[0-9A-Fa-f]{64}$", lite.AssetSha256);
            Assert.True(full.AssetSize > 0);
            Assert.True(lite.AssetSize > 0);
        }

        [Fact]
        public void RepositoryManifest_WhatsNewWhenPresentCoversEverySupportedLanguage()
        {
            var root = TestPaths.RepositoryRoot;
            var json = File.ReadAllText(Path.Combine(root, "docs", "latest.json"));
            var package = UpdateManifest.Parse(json, isLite: false);
            using var document = JsonDocument.Parse(json);

            // Omission is deliberate; a malformed object silently dropped by the client is not.
            if (!document.RootElement.TryGetProperty("whatsNew", out var news))
            {
                Assert.Null(package.WhatsNew);
                return;
            }

            Assert.NotNull(package.WhatsNew);
            var reference = news.GetProperty("zh-CN").GetProperty("highlights");
            Assert.InRange(reference.GetArrayLength(), 1, 6);
            foreach (var language in Languages.Supported)
            {
                var raw = news.GetProperty(language);
                var items = raw.GetProperty("highlights");
                Assert.True(package.WhatsNew.HasLanguage(language), language);
                var content = package.WhatsNew.Resolve(language);
                Assert.False(string.IsNullOrWhiteSpace(content.Title));
                Assert.Equal(raw.GetProperty("title").GetString(), content.Title);
                Assert.Equal(Optional(raw, "summary"), content.Summary);
                Assert.Equal(reference.GetArrayLength(), items.GetArrayLength());
                Assert.Equal(items.GetArrayLength(), content.Items.Count);
                for (int i = 0; i < content.Items.Count; i++)
                {
                    var item = content.Items[i];
                    Assert.Equal(items[i].GetProperty("title").GetString(), item.Title);
                    Assert.Equal(Optional(items[i], "description"), item.Description);
                    Assert.Equal(Optional(reference[i], "demo"), Optional(items[i], "demo"));
                    Assert.Equal(items[i].TryGetProperty("demo", out _), item.HasDemo);
                }
            }

            static string Optional(JsonElement obj, string key) =>
                obj.TryGetProperty(key, out var value) ? value.GetString() : "";
        }
    }
}
