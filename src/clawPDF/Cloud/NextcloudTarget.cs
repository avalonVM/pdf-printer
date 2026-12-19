using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace clawSoft.clawPDF.Cloud
{
    internal sealed class NextcloudTarget
    {
        private static readonly Regex SharePath = new Regex(
            @"\A(?<base>/.*)?/(?:index\.php/)?s/(?<token>[A-Za-z0-9_-]{1,128})/?\z",
            RegexOptions.CultureInvariant);
        private readonly string _password;

        internal NextcloudTarget(Uri folder, string user, string password)
        {
            Folder = folder;
            User = user;
            _password = password;
        }

        internal Uri Folder { get; }
        internal string User { get; }
        internal bool IsUploadShare => IsShareLink(Folder);
        internal string DisplayTarget => IsUploadShare ? Folder.Host + " · Nur Upload" :
            Folder.Host + Uri.UnescapeDataString(Folder.AbsolutePath);

        internal static bool IsShareLink(Uri address) =>
            address != null && SharePath.IsMatch(address.AbsolutePath);

        internal static bool TryParseFolder(string value, out Uri folder)
        {
            folder = null;
            if (string.IsNullOrWhiteSpace(value) || value.Length > 2048 ||
                !Uri.TryCreate(value.Trim(), UriKind.Absolute, out var address) ||
                address.Scheme != Uri.UriSchemeHttps || address.UserInfo.Length != 0 ||
                address.Query.Length != 0 || address.Fragment.Length != 0 ||
                (!IsShareLink(address) && !Regex.IsMatch(address.AbsolutePath, @"/remote\.php/dav/files/[^/]+(?:/|\z)",
                    RegexOptions.CultureInvariant)))
                return false;
            folder = new Uri(address.AbsoluteUri.TrimEnd('/') + (IsShareLink(address) ? "" : "/"));
            return true;
        }

        internal string Protect()
        {
            using (var buffer = new MemoryStream())
            using (var writer = new BinaryWriter(buffer, Encoding.UTF8, true))
            {
                writer.Write(Folder.AbsoluteUri);
                writer.Write(User);
                writer.Write(_password);
                writer.Flush();
                var clear = buffer.ToArray();
                try
                {
                    return Convert.ToBase64String(ProtectedData.Protect(clear, null, DataProtectionScope.CurrentUser));
                }
                finally
                {
                    Array.Clear(clear, 0, clear.Length);
                    Array.Clear(buffer.GetBuffer(), 0, (int)buffer.Length);
                }
            }
        }

        internal static NextcloudTarget Read(string protectedTarget)
        {
            if (string.IsNullOrEmpty(protectedTarget) || protectedTarget.Length > 16000)
                return null;
            byte[] clear = null;
            try
            {
                clear = ProtectedData.Unprotect(Convert.FromBase64String(protectedTarget), null, DataProtectionScope.CurrentUser);
                using (var reader = new BinaryReader(new MemoryStream(clear), Encoding.UTF8))
                {
                    if (!TryParseFolder(reader.ReadString(), out var folder))
                        return null;
                    var user = reader.ReadString();
                    var password = reader.ReadString();
                    return IsShareLink(folder) || (ValidUser(user) && !string.IsNullOrWhiteSpace(password))
                        ? new NextcloudTarget(folder, user, password) : null;
                }
            }
            catch (Exception ex) when (ex is CryptographicException || ex is IOException || ex is FormatException)
            {
                return null;
            }
            finally { if (clear != null) Array.Clear(clear, 0, clear.Length); }
        }

        internal static bool ValidUser(string user) =>
            !string.IsNullOrWhiteSpace(user) && user.Length <= 200 && !Regex.IsMatch(user, @"[:\x00-\x1F\x7F]");

        internal Task<string> UploadAsync(string file, string remoteName = null) =>
            UploadAsync(file, new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }, remoteName);

        private Uri UploadDirectory()
        {
            var share = SharePath.Match(Folder.AbsolutePath);
            if (!share.Success)
                return Folder;
            var root = share.Groups["base"].Value;
            const string routedPrefix = "/index.php";
            if (root.EndsWith(routedPrefix, StringComparison.Ordinal))
                root = root.Substring(0, root.Length - routedPrefix.Length);
            return new Uri(Folder.GetLeftPart(UriPartial.Authority) + root +
                "/public.php/dav/files/" + share.Groups["token"].Value + "/");
        }

        internal async Task<string> UploadAsync(string file, HttpMessageHandler handler, string remoteName = null)
        {
            try
            {
                using (var client = new HttpClient(handler) { Timeout = TimeSpan.FromMinutes(3) })
                using (var stream = File.OpenRead(file))
                using (var request = new HttpRequestMessage(HttpMethod.Put,
                    new Uri(UploadDirectory(), Uri.EscapeDataString(remoteName ?? Path.GetFileName(file)))))
                {
                    request.Headers.IfNoneMatch.Add(EntityTagHeaderValue.Any);
                    if (IsUploadShare)
                        request.Headers.Add("X-Requested-With", "XMLHttpRequest");
                    else
                        request.Headers.Authorization = new AuthenticationHeaderValue("Basic",
                            Convert.ToBase64String(Encoding.UTF8.GetBytes(User + ":" + _password)));
                    request.Content = new StreamContent(stream);
                    request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
                    using (var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false))
                    {
                        switch (response.StatusCode)
                        {
                            case HttpStatusCode.Created: return null;
                            case HttpStatusCode.Unauthorized: return IsUploadShare
                                ? "Nextcloud hat den Upload-Link abgelehnt. Prüfe, ob er aktiv und ohne Passwort erreichbar ist."
                                : "Nextcloud hat Benutzername oder App-Passwort abgelehnt.";
                            case HttpStatusCode.Forbidden: return "Für den Nextcloud-Ordner fehlt die Schreibberechtigung.";
                            case HttpStatusCode.NotFound: return IsUploadShare
                                ? "Nextcloud hat die Upload-Freigabe nicht gefunden. Prüfe den Link und ob dein Server öffentliche WebDAV-Uploads unterstützt."
                                : "Der Nextcloud-Ordner wurde nicht gefunden.";
                            case HttpStatusCode.Conflict: return "Der Nextcloud-Ordner wurde nicht gefunden.";
                            case HttpStatusCode.PreconditionFailed: return "In Nextcloud existiert bereits eine Datei mit diesem Namen.";
                            default: return "Nextcloud hat den Upload nicht bestätigt (HTTP " + (int)response.StatusCode + ").";
                        }
                    }
                }
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is IOException ||
                                       ex is UnauthorizedAccessException || ex is OperationCanceledException)
            {
                return "Die Übertragung konnte nicht bestätigt werden. Prüfe Verbindung und Zielordner.";
            }
        }
    }
}
