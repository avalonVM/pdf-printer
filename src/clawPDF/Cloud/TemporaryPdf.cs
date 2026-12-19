using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

namespace clawSoft.clawPDF.Cloud
{
    internal sealed class TemporaryPdf
    {
        private readonly string _remoteName;
        internal string FilePath { get; }

        internal TemporaryPdf(string remoteName)
        {
            _remoteName = remoteName;
            var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrEmpty(root))
                throw new IOException("Kein lokaler Anwendungsordner verfügbar.");
            var directory = Path.Combine(root, "PdfPrinter", "Uploads", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            FilePath = Path.Combine(directory, "Dokument.pdf");
        }

        internal async Task<string> UploadAsync(NextcloudTarget target, HttpMessageHandler handler = null)
        {
            var error = await (handler == null
                ? target.UploadAsync(FilePath, _remoteName)
                : target.UploadAsync(FilePath, handler, _remoteName)).ConfigureAwait(false);
            if (error != null)
                return error + Environment.NewLine + "Die PDF bleibt zur Wiederherstellung hier:" + Environment.NewLine + FilePath;

            try
            {
                File.Delete(FilePath);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return "Upload erfolgreich. Die temporäre PDF konnte nicht gelöscht werden:" + Environment.NewLine + FilePath;
            }

            try { Directory.Delete(Path.GetDirectoryName(FilePath)); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return null;
        }
    }
}
