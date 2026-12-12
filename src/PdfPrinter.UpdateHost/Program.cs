using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Windows.Forms;
using clawSoft.clawPDF.Updates;

namespace PdfPrinter.UpdateHost
{
    internal static class Program
    {
        private const string Title = "PDF Drucker – Programmupdate";

        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length != 6 ||
                !int.TryParse(args[0], NumberStyles.None, CultureInfo.InvariantCulture, out var processId) ||
                !long.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out var startTicks) ||
                !Version.TryParse(args[2], out var current) || !Version.TryParse(args[3], out var target) ||
                target <= current ||
                !long.TryParse(args[4], NumberStyles.None, CultureInfo.InvariantCulture, out var size))
                return 1;

            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "update.msi");
            var signature = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "update.sig");
            try
            {
                WaitForApplication(processId, startTicks);
                if (!MsiUpdate.IsInstalledVersion(current))
                    throw new InvalidDataException("Die installierte Version hat sich geändert. Suche erneut nach Updates.");

                // Allow read access by Windows Installer and block changes until it finishes.
                using (MsiUpdate.OpenVerifiedPackage(path, target, size, args[5], File.ReadAllBytes(signature),
                           MsiUpdate.ReadPublisherPin()))
                {
                    var result = Install(path);
                    ShowResult(result);
                    return result;
                }
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException ||
                                       ex is UnauthorizedAccessException || ex is CryptographicException ||
                                       ex is TimeoutException || ex is InvalidOperationException ||
                                       ex is Win32Exception || ex is System.Security.SecurityException)
            {
                var win32 = ex as Win32Exception;
                if (win32?.NativeErrorCode == 1223)
                    ShowResult(1602);
                else
                    MessageBox.Show(ex is InvalidDataException || ex is TimeoutException ? ex.Message :
                        "Windows Installer konnte das Update nicht starten.", Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
            finally
            {
                DeleteFile(path);
                DeleteFile(signature);
            }
        }

        private static void WaitForApplication(int processId, long startTicks)
        {
            try
            {
                using (var parent = Process.GetProcessById(processId))
                {
                    if (parent.StartTime.ToUniversalTime().Ticks == startTicks &&
                        !parent.WaitForExit((int)TimeSpan.FromMinutes(5).TotalMilliseconds))
                        throw new TimeoutException("PDF Drucker läuft noch. Schließe offene Druckaufträge und starte das Update erneut.");
                }
            }
            catch (ArgumentException) { } // The original process has already ended.
            catch (InvalidOperationException) { } // It ended between lookup and opening its handle.
        }

        private static int Install(string path)
        {
            var installer = Path.Combine(Environment.SystemDirectory, "msiexec.exe");
            using (var process = Process.Start(new ProcessStartInfo(installer, "/i \"" + path + "\" /norestart")
            {
                UseShellExecute = true,
                Verb = "runas"
            }))
            {
                if (process == null)
                    throw new InvalidOperationException("Windows Installer konnte nicht gestartet werden.");
                process.WaitForExit();
                return process.ExitCode;
            }
        }

        private static void ShowResult(int result)
        {
            var icon = MessageBoxIcon.Information;
            string message;
            switch (result)
            {
                case 0:
                    message = "Das Update wurde installiert. Du kannst PDF Drucker wieder öffnen.";
                    break;
                case 1641:
                case 3010:
                    message = "Das Update wurde installiert. Starte Windows neu, um es abzuschließen.";
                    break;
                case 1602:
                    message = "Die Installation wurde abgebrochen. Du kannst PDF Drucker wieder öffnen.";
                    break;
                case 1618:
                    message = "Windows Installer führt bereits eine Installation aus. Versuche es danach erneut.";
                    break;
                default:
                    icon = MessageBoxIcon.Error;
                    message = "Das Update konnte nicht installiert werden. Windows-Installer-Fehlercode " + result + ".";
                    break;
            }
            MessageBox.Show(message, Title, MessageBoxButtons.OK, icon);
        }

        private static void DeleteFile(string path)
        {
            try { File.Delete(path); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
