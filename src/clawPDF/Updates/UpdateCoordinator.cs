using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;

namespace clawSoft.clawPDF.Updates
{
    internal static class UpdateCoordinator
    {
        private const string Title = "Programmupdate";
        private static int _busy;

        internal static Version CurrentVersion
        {
            get
            {
                var executable = typeof(UpdateCoordinator).Assembly.Location;
                var fileVersion = System.Diagnostics.FileVersionInfo.GetVersionInfo(executable);
                return new Version(fileVersion.FileMajorPart, fileVersion.FileMinorPart, fileVersion.FileBuildPart);
            }
        }

        internal static async Task CheckAsync(Window owner, bool manual)
        {
            if (Interlocked.CompareExchange(ref _busy, 1, 0) != 0)
                return;

            string staging = null;
            try
            {
                var current = CurrentVersion;
                var publisher = MsiUpdate.ReadPublisherPin();
                if (!Environment.Is64BitOperatingSystem || new Utilities.OsHelper().IsArm64() ||
                    !MsiUpdate.IsInstalledVersion(current))
                {
                    if (manual)
                        Show(owner, "Installiere PDF Drucker mit dem x64-Installationspaket, um Updates zu verwenden.");
                    return;
                }

                if (!manual && !StartDailyCheck())
                    return;

                using (var source = new GitHubUpdateSource())
                {
                    UpdatePackage package;
                    using (var checkTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(20)))
                        package = await source.FindAsync(current, checkTimeout.Token);
                    if (!owner.IsVisible)
                        return;
                    if (package == null)
                    {
                        if (manual)
                            Show(owner, "Es steht kein neueres veröffentlichtes Update zur Verfügung.");
                        return;
                    }

                    if (MessageBox.Show(owner,
                            "Version " + package.Version + " ist verfügbar. Jetzt herunterladen und installieren? " +
                            "Speichern Sie offene Arbeit. Windows kann eine Administratorbestätigung verlangen.",
                            Title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
                        return;

                    var updateDirectory = GitHubUpdateSource.StagingRoot;
                    staging = Path.Combine(updateDirectory, Guid.NewGuid().ToString("N"));
                    Directory.CreateDirectory(staging);
                    var path = Path.Combine(staging, "update.msi");
                    var signaturePath = Path.Combine(staging, "update.sig");
                    var progress = new Window
                    {
                        Owner = owner,
                        Title = Title,
                        WindowStartupLocation = WindowStartupLocation.CenterOwner,
                        SizeToContent = SizeToContent.WidthAndHeight,
                        ResizeMode = ResizeMode.NoResize,
                        ShowInTaskbar = false
                    };
                    progress.Resources.MergedDictionaries.Add(owner.Resources);
                    progress.SetResourceReference(Window.BackgroundProperty, "PdfSurface");
                    using (var downloadTimeout = new CancellationTokenSource(TimeSpan.FromMinutes(10)))
                    {
                        var status = new System.Windows.Controls.TextBlock { Text = "Update wird heruntergeladen …", Margin = new Thickness(0, 0, 0, 14) };
                        var cancel = new System.Windows.Controls.Button { Content = "Abbrechen", Padding = new Thickness(12, 4, 12, 4) };
                        cancel.Click += (sender, args) => downloadTimeout.Cancel();
                        var content = new System.Windows.Controls.StackPanel { Margin = new Thickness(24) };
                        content.Children.Add(status);
                        content.Children.Add(cancel);
                        progress.Content = content;
                        var finished = false;
                        progress.Closing += (sender, args) =>
                        {
                            args.Cancel = !finished;
                            if (!finished && cancel.IsEnabled)
                                downloadTimeout.Cancel();
                        };

                        bool ownerWasEnabled = owner.IsEnabled;
                        progress.Show();
                        owner.IsEnabled = false;
                        try
                        {
                            await source.DownloadAsync(package, path, downloadTimeout.Token);
                            await source.DownloadAsync(package.Signature, signaturePath, downloadTimeout.Token);
                            downloadTimeout.Token.ThrowIfCancellationRequested();
                            status.Text = "Paket wird geprüft. Anschließend öffnet sich Windows Installer.";
                            cancel.IsEnabled = false;
                            var result = await Task.Run(() => MsiUpdate.VerifyAndInstall(path, package,
                                File.ReadAllBytes(signaturePath), publisher));
                            switch (result)
                            {
                                case 0:
                                    Show(progress, "Update installiert. Öffnen Sie das Programm anschließend erneut.");
                                    break;
                                case 1641:
                                case 3010:
                                    Show(progress, "Update installiert. Starten Sie Windows neu, um es abzuschließen.");
                                    break;
                                case 1602:
                                    Show(progress, "Die Installation wurde abgebrochen.");
                                    break;
                                case 1618:
                                    Show(progress, "Windows Installer führt bereits eine Installation aus. Versuchen Sie es später erneut.");
                                    break;
                                default:
                                    Show(progress, "Windows Installer konnte das Update nicht abschließen. Fehlercode " + result + ".");
                                    break;
                            }
                        }
                        finally
                        {
                            finished = true;
                            owner.IsEnabled = ownerWasEnabled;
                            progress.Close();
                        }
                    }
                }
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is IOException || ex is InvalidDataException ||
                                       ex is UnauthorizedAccessException || ex is CryptographicException ||
                                       ex is SerializationException || ex is Win32Exception ||
                                       ex is OperationCanceledException || ex is InvalidOperationException ||
                                       ex is ArgumentException || ex is System.Security.SecurityException)
            {
                if (owner.IsVisible && (manual || staging != null))
                {
                    var win32 = ex as Win32Exception;
                    if (win32?.NativeErrorCode == 1223)
                        Show(owner, "Die Administratorbestätigung wurde abgebrochen.");
                    else if (ex is OperationCanceledException)
                        Show(owner, "Der Updatevorgang wurde abgebrochen oder das Zeitlimit erreicht.");
                    else if (ex is InvalidDataException)
                        Show(owner, ex.Message);
                    else
                        Show(owner, "Das Update konnte nicht abgeschlossen werden. Prüfen Sie die Verbindung oder wenden Sie sich an die Administration.");
                }
            }
            finally
            {
                if (staging != null)
                {
                    try
                    {
                        File.Delete(Path.Combine(staging, "update.msi"));
                        File.Delete(Path.Combine(staging, "update.sig"));
                        Directory.Delete(staging);
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
                Interlocked.Exchange(ref _busy, 0);
            }
        }

        private static bool StartDailyCheck()
        {
            using (var key = Registry.CurrentUser.CreateSubKey(MsiUpdate.PolicyKey))
            {
                var now = DateTime.UtcNow;
                DateTime last;
                if (DateTime.TryParseExact(key.GetValue("LastCheckUtc") as string, "O", CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind, out last) && last <= now && now - last < TimeSpan.FromDays(1))
                    return false;
                key.SetValue("LastCheckUtc", now.ToString("O", CultureInfo.InvariantCulture));
                return true;
            }
        }

        private static void Show(Window owner, string message)
        {
            MessageBox.Show(owner, message, Title, MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
