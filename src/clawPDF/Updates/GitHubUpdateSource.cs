using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace clawSoft.clawPDF.Updates
{
    internal sealed class GitHubUpdateSource : IDisposable
    {
        private const string Repository = "https://api.github.com/repos/avalonVM/pdf-printer";
        private const string Api = Repository + "/releases/";
        private const long MaximumBytes = 512 * 1024 * 1024;
        private readonly HttpClient _client;

        internal GitHubUpdateSource() : this(new HttpClientHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false
        })
        {
        }

        internal GitHubUpdateSource(HttpMessageHandler handler)
        {
            _client = new HttpClient(handler);
            _client.DefaultRequestHeaders.UserAgent.ParseAdd("PdfPrinter-Update");
        }

        internal static string StagingRoot => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PdfPrinter", "Updates");

        internal async Task<UpdatePackage> FindAsync(Version current, CancellationToken token)
        {
            using (var response = await SendAsync(new Uri(Api + "latest"), "application/vnd.github+json", true, token).ConfigureAwait(false))
            {
                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    // Distinguish a release-free repository from an unavailable feed.
                    using (var repository = await SendAsync(new Uri(Repository), "application/vnd.github+json", true, token).ConfigureAwait(false))
                        repository.EnsureSuccessStatusCode();
                    return null;
                }
                response.EnsureSuccessStatusCode();
                using (var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                using (var limited = new MemoryStream())
                {
                    await CopyAsync(stream, limited, 1024 * 1024, token).ConfigureAwait(false);
                    limited.Position = 0;
                    var release = (Release)new DataContractJsonSerializer(typeof(Release)).ReadObject(limited);
                    Version version;
                    if (release == null || release.Draft || release.Prerelease ||
                        !TryParseTag(release.Tag, out version) || version <= current)
                        return null;

                    var name = "pdf-printer-" + version.ToString(3) + "-x64.msi";
                    var files = release.Assets ?? new Asset[0];
                    var installer = Array.Find(files, asset => IsValid(asset, name) && asset.Size <= MaximumBytes);
                    var signature = Array.Find(files, asset => IsValid(asset, name + ".sig") &&
                        asset.Size == ProjectReleaseSignature.SignatureBytes);
                    if (installer == null || signature == null)
                        throw new InvalidDataException("Für die neue Version fehlt ein vollständiges Installationspaket mit Projektsignatur.");
                    return new UpdatePackage(version, installer.Id, installer.Size, installer.Digest.Substring(7),
                        new UpdatePackage(version, signature.Id, signature.Size, signature.Digest.Substring(7)));
                }
            }
        }

        private static bool IsValid(Asset asset, string name) =>
            asset != null && asset.Name == name && asset.State == "uploaded" && asset.Id > 0 && asset.Size > 0 &&
            Regex.IsMatch(asset.Digest ?? "", @"\Asha256:[a-f0-9]{64}\z", RegexOptions.IgnoreCase);

        internal static bool TryParseTag(string tag, out Version version)
        {
            version = null;
            Version parsed;
            if (tag == null || !Regex.IsMatch(tag, @"\Av[0-9]{1,5}\.[0-9]{1,3}\.[0-9]{1,5}\z") ||
                !Version.TryParse(tag.Substring(1), out parsed) ||
                parsed.Major > 255 || parsed.Minor > 255 || parsed.Build > 65535 ||
                tag != "v" + parsed.ToString(3))
                return false;
            version = parsed;
            return true;
        }

        internal async Task DownloadAsync(UpdatePackage package, string path, CancellationToken token)
        {
            var address = new Uri(Api + "assets/" + package.AssetId.ToString(CultureInfo.InvariantCulture));
            using (var first = await SendAsync(address, "application/octet-stream", true, token).ConfigureAwait(false))
            {
                if (first.StatusCode == HttpStatusCode.Found)
                {
                    var redirect = first.Headers.Location;
                    if (!IsAssetRedirect(redirect))
                        throw new InvalidDataException("GitHub hat ein unbekanntes Downloadziel angegeben.");
                    using (var download = await SendAsync(redirect, "application/octet-stream", false, token).ConfigureAwait(false))
                        await WritePackageAsync(download, package, path, token).ConfigureAwait(false);
                }
                else
                {
                    await WritePackageAsync(first, package, path, token).ConfigureAwait(false);
                }
            }
        }

        internal static bool IsAssetRedirect(Uri uri)
        {
            return uri != null && uri.IsAbsoluteUri && uri.Scheme == Uri.UriSchemeHttps && uri.IsDefaultPort &&
                   uri.UserInfo.Length == 0 &&
                   (uri.Host == "release-assets.githubusercontent.com" || uri.Host == "objects.githubusercontent.com");
        }

        private async Task<HttpResponseMessage> SendAsync(Uri uri, string accept, bool githubApi, CancellationToken token)
        {
            using (var request = new HttpRequestMessage(HttpMethod.Get, uri))
            {
                request.Headers.Accept.ParseAdd(accept);
                if (githubApi)
                {
                    request.Headers.Add("X-GitHub-Api-Version", "2022-11-28");

                }
                return await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
            }
        }

        private static async Task WritePackageAsync(HttpResponseMessage response, UpdatePackage package, string path, CancellationToken token)
        {
            response.EnsureSuccessStatusCode();
            using (var source = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
            using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, true))
            {
                var bytes = await CopyAsync(source, output, package.Size, token).ConfigureAwait(false);
                if (bytes != package.Size)
                    throw new InvalidDataException("Der Download ist unvollständig.");
            }
        }

        private static async Task<long> CopyAsync(Stream input, Stream output, long limit, CancellationToken token)
        {
            var buffer = new byte[65536];
            long total = 0;
            int count;
            while ((count = await input.ReadAsync(buffer, 0, buffer.Length, token).ConfigureAwait(false)) > 0)
            {
                total += count;
                if (total > limit)
                    throw new InvalidDataException("Die empfangenen Daten sind größer als erwartet.");
                await output.WriteAsync(buffer, 0, count, token).ConfigureAwait(false);
            }
            return total;
        }

        public void Dispose() => _client.Dispose();

        [DataContract]
        private sealed class Release
        {
            [DataMember(Name = "tag_name")] public string Tag { get; set; }
            [DataMember(Name = "draft")] public bool Draft { get; set; }
            [DataMember(Name = "prerelease")] public bool Prerelease { get; set; }
            [DataMember(Name = "assets")] public Asset[] Assets { get; set; }
        }

        [DataContract]
        private sealed class Asset
        {
            [DataMember(Name = "id")] public long Id { get; set; }
            [DataMember(Name = "name")] public string Name { get; set; }
            [DataMember(Name = "size")] public long Size { get; set; }
            [DataMember(Name = "state")] public string State { get; set; }
            [DataMember(Name = "digest")] public string Digest { get; set; }
        }
    }

    internal sealed class UpdatePackage
    {
        internal UpdatePackage(Version version, long assetId, long size, string sha256, UpdatePackage signature = null)
        {
            Version = version;
            AssetId = assetId;
            Size = size;
            Sha256 = sha256;
            Signature = signature;
        }

        internal Version Version { get; }
        internal long AssetId { get; }
        internal long Size { get; }
        internal string Sha256 { get; }
        internal UpdatePackage Signature { get; }
    }
}
