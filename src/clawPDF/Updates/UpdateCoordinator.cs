using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using clawSoft.clawPDF.Views;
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

        internal static async Task CheckAsync(MainWindow owner, bool manual)
        {
            if (Interlocked.CompareExchange(ref _busy, 1, 0) != 0)
                return;

            string staging = null;
            try
            {
                var current = CurrentVersion;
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
                            "Der PDF-Drucker schließt sich vor der Installation. Windows kann eine Administratorbestätigung verlangen.",
                            Title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
                        return;

                    var updateDirectory = GitHubUpdateSource.StagingRoot;
                    DeleteExpiredHelpers(updateDirectory);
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
                    progress.SetResourceReference(Window.FontFamilyProperty, "PdfFont");
                    progress.FontSize = 14;
                    progress.Icon = owner.Icon;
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
                            status.Text = "Update wird geprüft …";
                            cancel.IsEnabled = false;
                            await Task.Run(() =>
                            {
                                using (MsiUpdate.OpenVerifiedPackage(path, package.Version, package.Size, package.Sha256,
                                           File.ReadAllBytes(signaturePath), MsiUpdate.ReadPublisherPin())) { }
                            });
                        }
                        finally
                        {
                            finished = true;
                            owner.IsEnabled = ownerWasEnabled;
                            progress.Close();
                        }
                    }

                    if (!owner.CanCloseForUpdate)
                    {
                        Show(owner, "Warte, bis die Druckereinrichtung abgeschlossen ist, und starte das Update erneut.");
                        return;
                    }

                    StartInstallerHelper(staging, current, package);
                    staging = null; // The helper now owns the staged files.
                    owner.CloseForUpdate();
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
                    if (ex is OperationCanceledException)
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
                        DeleteStaging(staging);
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
                Interlocked.Exchange(ref _busy, 0);
            }
        }

        private static void StartInstallerHelper(string staging, Version current, UpdatePackage package)
        {
            const string helperName = "PdfPrinter.UpdateHost.exe";
            var helper = Path.Combine(staging, helperName);
            File.Copy(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, helperName), helper);
            using (var parent = Process.GetCurrentProcess())
            {
                var arguments = string.Join(" ", parent.Id.ToString(CultureInfo.InvariantCulture),
                    parent.StartTime.ToUniversalTime().Ticks.ToString(CultureInfo.InvariantCulture),
                    current.ToString(3), package.Version.ToString(3),
                    package.Size.ToString(CultureInfo.InvariantCulture), package.Sha256);
                using (var process = Process.Start(new ProcessStartInfo(helper, arguments) { UseShellExecute = false }))
                {
                    if (process == null)
                        throw new InvalidOperationException("Der Update-Helfer konnte nicht gestartet werden.");
                }
            }
        }

        private static void DeleteExpiredHelpers(string root)
        {
            if (!Directory.Exists(root))
                return;
            try
            {
                foreach (var staging in Directory.EnumerateDirectories(root))
                {
                    if (!Guid.TryParseExact(Path.GetFileName(staging), "N", out _) ||
                        (File.GetAttributes(staging) & FileAttributes.ReparsePoint) != 0 ||
                        Directory.GetLastWriteTimeUtc(staging) >= DateTime.UtcNow.AddDays(-1))
                        continue;
                    try { DeleteStaging(staging); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static void DeleteStaging(string staging)
        {
            File.Delete(Path.Combine(staging, "PdfPrinter.UpdateHost.exe"));
            File.Delete(Path.Combine(staging, "update.msi"));
            File.Delete(Path.Combine(staging, "update.sig"));
            Directory.Delete(staging);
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
