using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using clawSoft.clawPDF.Cloud;
using clawSoft.clawPDF.Core.Settings;
using clawSoft.clawPDF.Helper;
using clawSoft.clawPDF.Shared.Helper;
using clawSoft.clawPDF.Updates;
using Forms = System.Windows.Forms;

namespace clawSoft.clawPDF.Views
{
    internal partial class MainWindow
    {
        private readonly PrinterHelper _printers = new PrinterHelper();
        private bool _changingPrinters;
        private bool _closingForUpdate;
        public MainWindow() => InitializeComponent();

        private clawPDFSettings Settings => SettingsHelper.Settings;

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            VersionText.Text = "Version " + UpdateCoordinator.CurrentVersion;
            RefreshProfiles(Settings.GetLastUsedProfile()?.Guid);
            await UpdateCoordinator.CheckAsync(this, false);
        }

        private void RefreshProfiles(string selectedGuid)
        {
            SettingsHelper.RefreshPrinterMappings(Settings);
            var profiles = Settings.ConversionProfiles.ToArray();
            Profiles.ItemsSource = profiles;
            Profiles.SelectedItem = profiles.FirstOrDefault(profile => profile.Guid == selectedGuid) ??
                                    profiles.FirstOrDefault();
        }

        private void SelectProfile(object sender, SelectionChangedEventArgs e)
        {
            if (Profiles == null || ProfileName == null)
                return;
            var profile = Profiles.SelectedItem as ConversionProfile;
            ProfileHeading.Text = profile?.Name ?? "Neues Profil";
            ProfileName.Text = profile?.Name ?? "";
            Folder.Text = profile?.SaveDialog.SetDirectory == true ? profile.SaveDialog.Folder : "";
            OpenPdf.IsChecked = profile?.OpenViewer ?? true;
            UploadOnly.IsChecked = profile?.SaveDialog.UploadOnly ?? false;
            var cloud = NextcloudTarget.Read(profile?.SaveDialog.NextcloudProtected);
            CloudUrl.Text = cloud?.Folder.AbsoluteUri ?? "";
            CloudUser.Text = cloud?.User ?? "";
            CloudPassword.Clear();
            DeleteButton.IsEnabled = profile != null && Settings.ConversionProfiles.Count > 1;
            StatusText.Text = "";
            ShowPrinterStatus(profile);
        }

        private void NewProfile(object sender, RoutedEventArgs e)
        {
            Profiles.SelectedIndex = -1;
            ProfileName.Focus();
        }

        private void UpdateStorageMode(object sender, RoutedEventArgs e)
        {
            LocalFolderPanel.IsEnabled = UploadOnly.IsChecked != true;
            OpenPdf.Visibility = UploadOnly.IsChecked == true ? Visibility.Collapsed : Visibility.Visible;
        }

        private void PickFolder(object sender, RoutedEventArgs e)
        {
            using (var dialog = new Forms.FolderBrowserDialog { SelectedPath = Folder.Text })
                if (dialog.ShowDialog() == Forms.DialogResult.OK)
                    Folder.Text = dialog.SelectedPath;
        }

        private async void SaveProfile(object sender, RoutedEventArgs e)
        {
            var selected = Profiles.SelectedItem as ConversionProfile;
            var name = ProfileName.Text.Trim();
            var folder = Folder.Text.Trim();
            if (!PrinterHelper.IsQueueName(name) || Settings.ConversionProfiles.Any(profile => profile != selected &&
                    string.Equals(profile.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                StatusText.Text = "Wähle einen eindeutigen Druckernamen ohne Komma, Schrägstrich oder Anführungszeichen.";
                ProfileName.Focus();
                return;
            }
            if (UploadOnly.IsChecked == true && string.IsNullOrWhiteSpace(CloudUrl.Text))
            {
                StatusText.Text = "Gib für „Nur hochladen“ einen Nextcloud-Link ein.";
                CloudUrl.Focus();
                return;
            }
            if (UploadOnly.IsChecked != true && folder.Length > 0 && !Directory.Exists(folder))
            {
                StatusText.Text = "Wähle einen vorhandenen Ordner oder lass das Feld leer.";
                Folder.Focus();
                return;
            }

            var draft = Settings.Copy();
            var profileToSave = selected == null
                ? SettingsHelper.CreateLocalProfile(name)
                : draft.GetProfileByGuid(selected.Guid);
            if (selected == null)
                draft.ConversionProfiles.Add(profileToSave);
            profileToSave.Name = name;
            profileToSave.SaveDialog.Folder = folder;
            profileToSave.SaveDialog.SetDirectory = folder.Length > 0;
            profileToSave.OpenViewer = OpenPdf.IsChecked == true;
            profileToSave.SaveDialog.UploadOnly = UploadOnly.IsChecked == true;
            if (!TrySetCloudDestination(profileToSave))
                return;
            if (!HasPrinterNamed(profileToSave, _printers.GetProfileQueues()) &&
                !await ChangePrinters("save", new[] { profileToSave }))
                return;
            SettingsHelper.RefreshPrinterMappings(draft);
            if (SaveSettings(draft))
            {
                RefreshProfiles(profileToSave.Guid);
                StatusText.Text = "Profil und Windows-Drucker gespeichert.";
            }
        }

        private bool TrySetCloudDestination(ConversionProfile profile)
        {
            if (string.IsNullOrWhiteSpace(CloudUrl.Text))
            {
                profile.SaveDialog.NextcloudProtected = "";
                return true;
            }

            if (!NextcloudTarget.TryParseFolder(CloudUrl.Text, out var address))
            {
                StatusText.Text = "Gib einen HTTPS-Freigabelink für „Nur Upload“ oder einen WebDAV-Ordnerlink ein.";
                return false;
            }

            var isUploadLink = NextcloudTarget.IsShareLink(address);
            var user = isUploadLink ? "" : CloudUser.Text.Trim();
            if (!isUploadLink && !NextcloudTarget.ValidUser(user))
            {
                StatusText.Text = "Gib den Benutzernamen für den WebDAV-Ordner ein.";
                return false;
            }
            var previous = NextcloudTarget.Read(profile.SaveDialog.NextcloudProtected);
            var password = isUploadLink ? "" : CloudPassword.Password;
            if (!isUploadLink && string.IsNullOrWhiteSpace(password))
            {
                if (previous != null && previous.Folder.AbsoluteUri == address.AbsoluteUri && previous.User == user)
                    return true;
                StatusText.Text = "Gib ein App-Passwort für dieses Nextcloud-Ziel ein.";
                return false;
            }

            try
            {
                profile.SaveDialog.NextcloudProtected = new NextcloudTarget(address, user, password).Protect();
                return true;
            }
            catch (CryptographicException)
            {
                StatusText.Text = "Windows konnte den Nextcloud-Zugang nicht geschützt speichern.";
                return false;
            }
        }

        private void OnCloudUrlChanged(object sender, TextChangedEventArgs e)
        {
            if (CloudCredentials == null)
                return;
            CloudCredentials.Visibility = NextcloudTarget.TryParseFolder(CloudUrl.Text, out var address) &&
                                          !NextcloudTarget.IsShareLink(address)
                ? Visibility.Visible : Visibility.Collapsed;
        }

        private async void DeleteProfile(object sender, RoutedEventArgs e)
        {
            var profile = Profiles.SelectedItem as ConversionProfile;
            if (profile == null || Settings.ConversionProfiles.Count <= 1 ||
                MessageBox.Show(this, "Profil und Windows-Drucker „" + profile.Name + "“ löschen?", "Druckprofil",
                    MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
                return;

            if (_printers.GetProfileQueues().Values.Any(id => SameId(id, profile.Guid)) &&
                !await ChangePrinters("remove", new[] { profile }))
                return;
            var draft = Settings.Copy();
            draft.ConversionProfiles.Remove(draft.GetProfileByGuid(profile.Guid));
            var next = draft.ConversionProfiles[0];
            SettingsHelper.RefreshPrinterMappings(draft);
            if (draft.ApplicationSettings.LastUsedProfileGuid == profile.Guid)
                draft.ApplicationSettings.LastUsedProfileGuid = next.Guid;
            if (SaveSettings(draft))
            {
                RefreshProfiles(next.Guid);
                StatusText.Text = "Profil und Windows-Drucker gelöscht.";
            }
        }

        private static bool SameId(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        private static bool HasPrinterNamed(ConversionProfile profile, IDictionary<string, string> queues) =>
            queues.Any(queue => queue.Key == profile.Name && SameId(queue.Value, profile.Guid));

        private void ShowPrinterStatus(ConversionProfile profile)
        {
            var queues = _printers.GetProfileQueues();
            var printer = profile == null ? null : queues.FirstOrDefault(queue => SameId(queue.Value, profile.Guid)).Key;
            QueueStatusText.Text = profile == null ? "Drucker entsteht beim Speichern"
                : printer == null ? "Windows-Drucker fehlt" : "● Windows-Drucker aktiv";
            QueueStatusText.ToolTip = printer;
            QueueStatusText.SetResourceReference(TextBlock.ForegroundProperty, printer == null ? "PdfMuted" : "PdfSuccess");
            SyncButton.IsEnabled = Settings.ConversionProfiles.Any(item => !HasPrinterNamed(item, queues));
        }

        private async void SyncPrinters(object sender, RoutedEventArgs e)
        {
            var queues = _printers.GetProfileQueues();
            var profiles = Settings.ConversionProfiles.Where(profile => !HasPrinterNamed(profile, queues)).ToArray();
            for (var index = 0; index < profiles.Length; index += 50)
                if (!await ChangePrinters("save", profiles.Skip(index).Take(50)))
                    return;
            SettingsHelper.RefreshPrinterMappings(Settings);
            if (SaveSettings(Settings))
                StatusText.Text = "Windows-Drucker eingerichtet.";
        }

        private async Task<bool> ChangePrinters(string action, IEnumerable<ConversionProfile> profiles)
        {
            var entry = string.Join(";", profiles.Select(profile =>
                profile.Guid + "," + Convert.ToBase64String(Encoding.UTF8.GetBytes(profile.Name))));
            var helper = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SetupHelper.exe");
            _changingPrinters = true;
            ProfileEditor.IsEnabled = false;
            StatusText.Text = "Windows-Drucker werden aktualisiert …";
            try
            {
                var exit = await Task.Run(() =>
                {
                    using (var process = Process.Start(new ProcessStartInfo(helper,
                        "/ProfileQueue=" + action + " /Entries=" + entry)
                    {
                        UseShellExecute = true,
                        Verb = "runas",
                        WindowStyle = ProcessWindowStyle.Hidden
                    }))
                    {
                        if (process == null)
                            return 4;
                        process.WaitForExit();
                        return process.ExitCode;
                    }
                });
                if (exit == 0)
                    return true;
                StatusText.Text = exit == 3
                    ? "Der Druckername ist bereits belegt oder es laufen noch Druckaufträge."
                    : "Windows konnte den Drucker nicht ändern. Prüfe den Namen und die Druckwarteschlange.";
                return false;
            }
            catch (Win32Exception ex)
            {
                StatusText.Text = ex.NativeErrorCode == 1223 ? "Änderung abgebrochen." : "Windows konnte die Druckerverwaltung nicht starten.";
                return false;
            }
            finally
            {
                ProfileEditor.IsEnabled = true;
                _changingPrinters = false;
                ShowPrinterStatus(Profiles.SelectedItem as ConversionProfile);
            }
        }

        private void OnClosing(object sender, CancelEventArgs e) => e.Cancel = _changingPrinters;

        private bool SaveSettings(clawPDFSettings draft)
        {
            var previous = Settings;
            try
            {
                SettingsHelper.ApplySettings(draft);
                SettingsHelper.SaveSettings();
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                                       ex is System.Security.SecurityException)
            {
                SettingsHelper.ApplySettings(previous);
                StatusText.Text = "Die Einstellungen konnten nicht gespeichert werden.";
                return false;
            }
        }

        private async void CheckUpdates(object sender, RoutedEventArgs e) =>
            await UpdateCoordinator.CheckAsync(this, true);

        private void UninstallProgram(object sender, RoutedEventArgs e)
        {
            var productCode = MsiUpdate.FindInstalledProduct(UpdateCoordinator.CurrentVersion);
            if (productCode == null)
            {
                MessageBox.Show(this, "Diese Programmdatei gehört zu keiner registrierten Installation.", "Deinstallation");
                return;
            }

            if (MessageBox.Show(this, "PDF Drucker von diesem Rechner entfernen?", "Deinstallation",
                    MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
                return;
            try
            {
                var executable = Path.Combine(Environment.SystemDirectory, "msiexec.exe");
                using (var installer = Process.Start(new ProcessStartInfo(executable, "/x " + productCode + " /norestart")
                {
                    UseShellExecute = true,
                    Verb = "runas"
                }))
                {
                    if (installer != null)
                        Close();
                }
            }
            catch (Win32Exception ex)
            {
                if (ex.NativeErrorCode != 1223)
                    MessageBox.Show(this, "Windows Installer konnte nicht gestartet werden.", "Deinstallation");
            }
        }

        private void ShowLicenses(object sender, RoutedEventArgs e) =>
            new AboutWindow { Owner = this }.ShowDialog();

        public static bool? ShowDialogTopMost() => TopMostHelper.ShowDialogTopMost(new MainWindow(), true);

        internal bool CanCloseForUpdate => !_changingPrinters;

        internal void CloseForUpdate()
        {
            _closingForUpdate = true;
            Close();
        }

        private void OnClosed(object sender, EventArgs e)
        {
            if (!_closingForUpdate)
                Environment.Exit(0);
        }
    }
}
