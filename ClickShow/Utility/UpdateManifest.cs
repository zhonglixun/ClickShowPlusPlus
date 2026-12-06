using System;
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

        public bool HasAsset =>
            !string.IsNullOrWhiteSpace(AssetUrl)
            && !string.IsNullOrWhiteSpace(AssetName);
    }

    public static class UpdateManifest
    {
        public const string DefaultReleasePage =
            "https://github.com/zhonglixun/ClickShowPlusPlus/releases";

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
            if (!Version.TryParse(versionText, out var version))
            {
                throw new InvalidDataException("The update manifest contains an invalid version.");
            }

            var releasePage = TryGetString(root, "page");
            if (string.IsNullOrWhiteSpace(releasePage))
            {
                releasePage = DefaultReleasePage;
            }

            string assetUrl = null;
            string assetName = null;
            string assetSha256 = null;
            long assetSize = 0;
            if (root.TryGetProperty("assets", out var assets)
                && assets.ValueKind == JsonValueKind.Array)
            {
                foreach (var asset in assets.EnumerateArray())
                {
                    if (asset.ValueKind != JsonValueKind.Object)
                    {
                        continue;
                    }

                    var name = TryGetString(asset, "name");
                    if (string.IsNullOrWhiteSpace(name)
                        || !name.Contains("Setup", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    var isLiteAsset = name.Contains("-lite", StringComparison.OrdinalIgnoreCase);
                    if (isLiteAsset != isLite)
                    {
                        continue;
                    }

                    assetUrl = TryGetString(asset, "url");
                    assetName = name;
                    assetSha256 = NormalizeDigest(TryGetString(asset, "sha256"));
                    if (asset.TryGetProperty("size", out var sizeElement)
                        && sizeElement.TryGetInt64(out var size)
                        && size >= 0)
                    {
                        assetSize = size;
                    }
                    break;
                }
            }

            return new UpdatePackageInfo
            {
                Version = version,
                Tag = "v" + versionText,
                ReleasePage = releasePage,
                AssetUrl = assetUrl,
                AssetName = assetName,
                AssetSha256 = assetSha256,
                AssetSize = assetSize
            };
        }

        public static string NormalizeDigest(string digest)
        {
            if (string.IsNullOrWhiteSpace(digest))
            {
                return null;
            }

            const string prefix = "sha256:";
            var value = digest.Trim();
            return value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                ? value.Substring(prefix.Length)
                : value;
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
