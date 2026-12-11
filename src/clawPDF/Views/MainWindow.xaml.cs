using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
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
            ProfileName.Text = profile?.Name ?? "";
            Folder.Text = profile?.SaveDialog.SetDirectory == true ? profile.SaveDialog.Folder : "";
            OpenPdf.IsChecked = profile?.OpenViewer ?? true;
            var cloud = NextcloudTarget.Read(profile?.SaveDialog.NextcloudProtected);
            CloudUrl.Text = cloud?.Folder.AbsoluteUri ?? "";
            CloudUser.Text = cloud?.User ?? "";
            CloudPassword.Clear();
            CloudSettings.IsExpanded = cloud != null;
            DeleteButton.IsEnabled = profile != null && Settings.ConversionProfiles.Count > 1;
            StatusText.Text = "";
        }

        private void NewProfile(object sender, RoutedEventArgs e)
        {
            Profiles.SelectedIndex = -1;
            ProfileName.Focus();
        }

        private void PickFolder(object sender, RoutedEventArgs e)
        {
            using (var dialog = new Forms.FolderBrowserDialog { SelectedPath = Folder.Text })
                if (dialog.ShowDialog() == Forms.DialogResult.OK)
                    Folder.Text = dialog.SelectedPath;
        }

        private void SaveProfile(object sender, RoutedEventArgs e)
        {
            var selected = Profiles.SelectedItem as ConversionProfile;
            var name = ProfileName.Text.Trim();
            var folder = Folder.Text.Trim();
            if (name.Length == 0 || Settings.ConversionProfiles.Any(profile => profile != selected &&
                    string.Equals(profile.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                StatusText.Text = "Wähle einen eindeutigen Profilnamen.";
                ProfileName.Focus();
                return;
            }
            if (folder.Length > 0 && !Directory.Exists(folder))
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
            if (!TrySetCloudDestination(profileToSave))
                return;
            if (SaveSettings(draft))
            {
                RefreshProfiles(profileToSave.Guid);
                StatusText.Text = "Profil gespeichert.";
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

        private void DeleteProfile(object sender, RoutedEventArgs e)
        {
            var profile = Profiles.SelectedItem as ConversionProfile;
            if (profile == null || Settings.ConversionProfiles.Count <= 1 ||
                MessageBox.Show(this, "„" + profile.Name + "“ löschen?", "Druckprofil",
                    MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
                return;

            var draft = Settings.Copy();
            draft.ConversionProfiles.Remove(draft.GetProfileByGuid(profile.Guid));
            var next = draft.ConversionProfiles[0];
            foreach (var mapping in draft.ApplicationSettings.PrinterMappings.Where(item => item.ProfileGuid == profile.Guid))
                mapping.ProfileGuid = next.Guid;
            if (draft.ApplicationSettings.LastUsedProfileGuid == profile.Guid)
                draft.ApplicationSettings.LastUsedProfileGuid = next.Guid;
            if (SaveSettings(draft))
            {
                RefreshProfiles(next.Guid);
                StatusText.Text = "Profil gelöscht.";
            }
        }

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

        private void OnClosed(object sender, EventArgs e) => Environment.Exit(0);
    }
}
