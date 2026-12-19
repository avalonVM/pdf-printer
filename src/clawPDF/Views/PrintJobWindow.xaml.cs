using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using clawSoft.clawPDF.Cloud;
using clawSoft.clawPDF.Core.Settings;
using clawSoft.clawPDF.ViewModels;

namespace clawSoft.clawPDF.Views
{
    internal partial class PrintJobWindow
    {
        internal string OutputFileName { get; private set; }
        internal NextcloudTarget CloudDestination { get; private set; }

        public PrintJobWindow() => InitializeComponent();

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            RefreshDestination(null, null);
            FileName.Focus();
        }

        private void RefreshDestination(object sender, SelectionChangedEventArgs e)
        {
            if (TargetText == null)
                return;
            var profile = ProfileCombo.SelectedItem as ConversionProfile;
            var uploadOnly = profile?.SaveDialog.UploadOnly == true;
            var configured = uploadOnly || !string.IsNullOrEmpty(profile?.SaveDialog.NextcloudProtected);
            var endpoint = NextcloudTarget.Read(profile?.SaveDialog.NextcloudProtected);
            TargetText.Text = endpoint != null
                ? "Nextcloud-Ziel: " + endpoint.DisplayTarget +
                  (uploadOnly ? "\nNach erfolgreichem Upload wird die temporäre PDF gelöscht." : "")
                : configured ? "Der Nextcloud-Zugang ist ungültig. Prüfe das Profil in den Einstellungen." : "";
            TargetText.Visibility = configured ? Visibility.Visible : Visibility.Collapsed;
            SaveButton.Content = uploadOnly ? "Nur hochladen" : configured ? "Speichern und übertragen" : "Weiter zum Speicherort";
        }

        private void Save(object sender, RoutedEventArgs e)
        {
            var name = FileName.Text.Trim();
            if (name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                name = name.Substring(0, name.Length - 4);
            if (name.Length == 0 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                name.EndsWith(".") || name.EndsWith(" ") ||
                Regex.IsMatch(name, @"\A(CON|PRN|AUX|NUL|COM[1-9¹²³]|LPT[1-9¹²³])(?:\.|\z)", RegexOptions.IgnoreCase))
            {
                FileNameError.Text = "Gib einen gültigen Dateinamen ohne Pfad oder Sonderzeichen ein.";
                FileName.Focus();
                return;
            }

            var model = (PrintJobViewModel)DataContext;
            if (model.SelectedProfile == null)
            {
                FileNameError.Text = "Wähle ein Druckprofil.";
                return;
            }

            CloudDestination = NextcloudTarget.Read(model.SelectedProfile.SaveDialog.NextcloudProtected);
            if (CloudDestination == null && (model.SelectedProfile.SaveDialog.UploadOnly ||
                !string.IsNullOrEmpty(model.SelectedProfile.SaveDialog.NextcloudProtected)))
            {
                FileNameError.Text = "Aktualisiere den Nextcloud-Zugang in den Einstellungen.";
                return;
            }
            OutputFileName = name + ".pdf";
            model.SaveCommand.Execute(null);
            DialogResult = true;
        }
    }
}
