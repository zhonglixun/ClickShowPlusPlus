using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace ClickShow.Utility
{
    internal static class UpdateDownload
    {
        private static readonly HttpClient Client = new(new HttpClientHandler { AllowAutoRedirect = false });

        internal static bool IsAssetLocation(Uri uri) =>
            uri is { IsAbsoluteUri: true, Scheme: "https", IsDefaultPort: true }
            && uri.UserInfo.Length == 0
            && (uri.IdnHost is "release-assets.githubusercontent.com"
                or "objects.githubusercontent.com" or "github-releases.githubusercontent.com"
                || (uri.IdnHost == "github.com" && uri.AbsolutePath.StartsWith(
                    "/zhonglixun/ClickShowPlusPlus/releases/download/", StringComparison.Ordinal)));

        internal static async Task<HttpResponseMessage> OpenAsync(UpdatePackageInfo package, CancellationToken token)
        {
            if (!package.HasAsset) throw new InvalidDataException("Invalid update metadata.");
            var url = new Uri(package.AssetUrl);
            for (int hop = 0; hop <= 4 && IsAssetLocation(url); hop++)
            {
                var response = await Client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, token)
                    .ConfigureAwait(false);
                if (response.StatusCode == HttpStatusCode.OK)
                {
                    if (response.Content.Headers.ContentLength is not long size || size == package.AssetSize)
                        return response;
                    response.Dispose();
                    throw new InvalidDataException("Unexpected update size.");
                }
                using (response)
                {
                    if ((int)response.StatusCode is < 300 or >= 400 || response.Headers.Location == null)
                        throw new HttpRequestException("Update download failed.", null, response.StatusCode);
                    url = new Uri(url, response.Headers.Location);
                }
            }
            throw new InvalidDataException("Invalid update redirect.");
        }

        internal static async Task VerifyAsync(UpdatePackageInfo package, Stream content, CancellationToken token)
        {
            if (!package.HasAsset || content.Length != package.AssetSize)
                throw new InvalidDataException("Unexpected update size.");
            var hash = await SHA256.HashDataAsync(content, token).ConfigureAwait(false);
            if (!Convert.ToHexString(hash).Equals(package.AssetSha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Checksum mismatch.");
        }
    }
}
