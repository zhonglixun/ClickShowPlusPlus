using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace ClickShow.Utility
{
    public enum UpdateDemoKind
    {
        None,
        Ripple,
        Hold,
        Scroll,
        Hover,
        Trail
    }

    public sealed class UpdateHighlight
    {
        public string Title { get; init; }

        public string Description { get; init; }

        public UpdateDemoKind Demo { get; init; }

        public bool HasDescription => !string.IsNullOrWhiteSpace(Description);

        public bool HasDemo => Demo != UpdateDemoKind.None;
    }

    public sealed class UpdateHighlightContent
    {
        public string Title { get; init; }

        public string Summary { get; init; }

        public IReadOnlyList<UpdateHighlight> Items { get; init; } = Array.Empty<UpdateHighlight>();

        public bool HasItems => Items.Count > 0;
    }

    public sealed class UpdateHighlights
    {
        private readonly IReadOnlyDictionary<string, UpdateHighlightContent> _languages;

        internal UpdateHighlights(IReadOnlyDictionary<string, UpdateHighlightContent> languages)
        {
            _languages = languages;
        }

        public bool HasAny => _languages.Count > 0;

        internal bool HasLanguage(string language) =>
            !string.IsNullOrWhiteSpace(language) && _languages.ContainsKey(language);

        public UpdateHighlightContent Resolve(string language)
        {
            if (_languages.Count == 0)
            {
                return null;
            }

            if (!string.IsNullOrWhiteSpace(language)
                && _languages.TryGetValue(language, out var exact))
            {
                return exact;
            }

            if (!string.IsNullOrWhiteSpace(language))
            {
                var prefix = language.Split('-')[0];
                foreach (var pair in _languages)
                {
                    if (pair.Key.StartsWith(prefix + "-", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(pair.Key, prefix, StringComparison.OrdinalIgnoreCase))
                    {
                        return pair.Value;
                    }
                }
            }

            if (_languages.TryGetValue("en-US", out var english))
            {
                return english;
            }

            if (_languages.TryGetValue("zh-CN", out var chinese))
            {
                return chinese;
            }

            return _languages.Values.FirstOrDefault();
        }
    }

    public sealed class UpdatePackageInfo
    {
        public Version Version { get; init; }

        public string Tag { get; init; }

        public string ReleasePage { get; init; }

        public string AssetUrl { get; init; }

        public string AssetName { get; init; }

        public string AssetSha256 { get; init; }

        public long AssetSize { get; init; }

        public UpdateHighlights WhatsNew { get; init; }

        // Bind eligibility to the requested distribution, never the suffix supplied by the manifest.
        internal bool? RequestedLite { get; init; }

        public bool HasAsset =>
            RequestedLite is bool lite
            && Version != null
            && Tag == "v" + Version
            && AssetName == $"ClickShow-Setup-{Version}{(lite ? "-lite" : "")}.exe"
            && AssetUrl == $"{UpdateManifest.DefaultReleasePage}/download/{Tag}/{AssetName}"
            && AssetSize > 0
            && UpdateManifest.IsSha256(AssetSha256);
    }

    public static class UpdateManifest
    {
        public const string DefaultReleasePage =
            "https://github.com/zhonglixun/ClickShowPlusPlus/releases";

        [UnconditionalSuppressMessage("SingleFile", "IL3000",
            Justification = "An empty assembly location identifies an assembly inside the bundle.")]
        public static bool IsLiteBuild() =>
            IsLiteLayout(typeof(UpdateManifest).Assembly.Location, typeof(object).Assembly.Location);

        internal static bool IsLiteLayout(string appLocation, string coreLibraryLocation)
        {
            // Both releases bundle ClickShow. Only Lite loads CoreLib from the shared framework.
            // A loose ClickShow.dll (including Debug and test hosts) is not evidence of Lite.
            if (appLocation != string.Empty || string.IsNullOrEmpty(coreLibraryLocation))
            {
                return false;
            }

            var runtimeDirectory = Path.GetDirectoryName(coreLibraryLocation);
            var frameworkDirectory = Path.GetDirectoryName(runtimeDirectory);
            return string.Equals(Path.GetFileName(frameworkDirectory), "Microsoft.NETCore.App",
                StringComparison.OrdinalIgnoreCase);
        }

        public static UpdatePackageInfo Parse(string json, bool isLite)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new InvalidDataException("The update manifest is empty.");
            }

            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("version", out var versionElement)
                || versionElement.ValueKind != JsonValueKind.String)
            {
                throw new InvalidDataException("The update manifest does not contain a version.");
            }

            var versionText = (versionElement.GetString() ?? string.Empty).Trim();
            if (versionText.StartsWith("v", StringComparison.OrdinalIgnoreCase))
            {
                versionText = versionText.Substring(1);
            }
            if (!Version.TryParse(versionText, out var version) || versionText != version.ToString())
            {
                throw new InvalidDataException("The update manifest contains an invalid version.");
            }

            var tag = "v" + version;
            var tagPage = $"{DefaultReleasePage}/tag/{tag}";
            var releasePage = TryGetString(root, "page") == tagPage ? tagPage : DefaultReleasePage;
            var whatsNew = ParseWhatsNew(root);

            if (root.TryGetProperty("assets", out var assets)
                && assets.ValueKind == JsonValueKind.Array)
            {
                foreach (var asset in assets.EnumerateArray())
                {
                    if (asset.ValueKind != JsonValueKind.Object
                        || !asset.TryGetProperty("size", out var sizeElement)
                        || sizeElement.ValueKind != JsonValueKind.Number
                        || !sizeElement.TryGetInt64(out var size))
                    {
                        continue;
                    }

                    var candidate = new UpdatePackageInfo
                    {
                        Version = version,
                        Tag = tag,
                        ReleasePage = releasePage,
                        RequestedLite = isLite,
                        AssetName = TryGetString(asset, "name"),
                        AssetUrl = TryGetString(asset, "url"),
                        AssetSha256 = NormalizeDigest(TryGetString(asset, "sha256")),
                        AssetSize = size,
                        WhatsNew = whatsNew
                    };
                    if (candidate.HasAsset)
                    {
                        return candidate;
                    }
                }
            }

            // Keep the version and trusted page, but never expose a rejected URL to the UI.
            return new UpdatePackageInfo
            {
                Version = version,
                Tag = tag,
                ReleasePage = releasePage,
                WhatsNew = whatsNew
            };
        }

        private static UpdateHighlights ParseWhatsNew(JsonElement root)
        {
            if (!root.TryGetProperty("whatsNew", out var whatsNew)
                || whatsNew.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var languages = new Dictionary<string, UpdateHighlightContent>(
                StringComparer.OrdinalIgnoreCase);
            foreach (var property in whatsNew.EnumerateObject())
            {
                if (languages.Count >= Languages.Supported.Length)
                {
                    break;
                }

                var language = Languages.Supported.FirstOrDefault(code =>
                    string.Equals(code, property.Name, StringComparison.OrdinalIgnoreCase));
                if (language == null || property.Value.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                var content = ParseHighlightContent(property.Value);
                if (content != null)
                {
                    languages[language] = content;
                }
            }

            return languages.Count == 0 ? null : new UpdateHighlights(languages);
        }

        private static UpdateHighlightContent ParseHighlightContent(JsonElement value)
        {
            if (!value.TryGetProperty("highlights", out var array)
                || array.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var items = new List<UpdateHighlight>();
            foreach (var item in array.EnumerateArray())
            {
                if (items.Count >= 6)
                {
                    break;
                }

                if (item.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                var title = CleanText(TryGetString(item, "title"), 80);
                if (string.IsNullOrEmpty(title))
                {
                    continue;
                }

                items.Add(new UpdateHighlight
                {
                    Title = title,
                    Description = CleanText(TryGetString(item, "description"), 260),
                    Demo = ParseDemo(TryGetString(item, "demo"))
                });
            }

            return items.Count == 0
                ? null
                : new UpdateHighlightContent
                {
                    Title = CleanText(TryGetString(value, "title"), 80),
                    Summary = CleanText(TryGetString(value, "summary"), 220),
                    Items = items
                };
        }

        private static UpdateDemoKind ParseDemo(string value)
        {
            return value?.Trim().ToLowerInvariant() switch
            {
                "ripple" or "click" => UpdateDemoKind.Ripple,
                "hold" => UpdateDemoKind.Hold,
                "scroll" => UpdateDemoKind.Scroll,
                "hover" or "dot" => UpdateDemoKind.Hover,
                "trail" => UpdateDemoKind.Trail,
                _ => UpdateDemoKind.None
            };
        }

        private static string CleanText(string value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "";
            }

            var builder = new StringBuilder(Math.Min(value.Length, maxLength));
            var pendingSpace = false;
            foreach (var character in value.Trim())
            {
                if (char.IsControl(character) || char.IsWhiteSpace(character))
                {
                    pendingSpace = builder.Length > 0;
                    continue;
                }

                if (pendingSpace && builder.Length < maxLength)
                {
                    builder.Append(' ');
                }
                pendingSpace = false;
                if (builder.Length >= maxLength)
                {
                    break;
                }
                builder.Append(character);
            }

            if (builder.Length > 0 && char.IsHighSurrogate(builder[^1]))
            {
                builder.Length--;
            }
            return builder.ToString().Trim();
        }

        public static string NormalizeDigest(string digest)
        {
            if (string.IsNullOrWhiteSpace(digest))
            {
                return null;
            }

            const string prefix = "sha256:";
            var value = digest.Trim();
            if (value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                value = value.Substring(prefix.Length);
            }
            return IsSha256(value) ? value : null;
        }

        internal static bool IsSha256(string value)
        {
            if (value?.Length != 64)
            {
                return false;
            }

            foreach (var character in value)
            {
                if (!char.IsAsciiHexDigit(character))
                {
                    return false;
                }
            }
            return true;
        }

        private static string TryGetString(JsonElement element, string propertyName)
        {
            return element.TryGetProperty(propertyName, out var value)
                   && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
        }
    }
}
