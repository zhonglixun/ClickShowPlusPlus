using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text.Json;

namespace ClickShow.Utility
{
    public sealed class UpdatePackageInfo
    {
        public Version Version { get; init; }

        public string Tag { get; init; }

        public string ReleasePage { get; init; }

        public string AssetUrl { get; init; }

        public string AssetName { get; init; }

        public string AssetSha256 { get; init; }

        public long AssetSize { get; init; }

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
                        AssetSize = size
                    };
                    if (candidate.HasAsset)
                    {
                        return candidate;
                    }
                }
            }

            // Keep the version and trusted page, but never expose a rejected URL to the UI.
            return new UpdatePackageInfo { Version = version, Tag = tag, ReleasePage = releasePage };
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
