using System.Text;
using pdfforge.DataStorage;

// Custom Code starts here
// START_CUSTOM_SECTION:INCLUDES
// END_CUSTOM_SECTION:INCLUDES
// Custom Code ends here. Do not edit below

// ! This file is generated automatically.
// ! Do not edit it outside the sections for custom code.
// ! These changes will be deleted during the next generation run

namespace clawSoft.clawPDF.Core.Settings
{
    /// <summary>
    ///     Settings to control the behaviour of the save dialog
    /// </summary>
    public class SaveDialog
    {
        public SaveDialog()
        {
            Init();
        }

        /// <summary>
        ///     Folder in which the save dialog will be opened (if SetDirectory is true)
        /// </summary>
        public string Folder { get; set; }

        /// <summary>
        ///     If true, the save dialog will open in the given folder instead of the last used folder.
        /// </summary>
        public bool SetDirectory { get; set; }
        public string NextcloudProtected { get; set; }
        public bool UploadOnly { get; set; }

        private void Init()
        {
            Folder = "";
            SetDirectory = false;
            NextcloudProtected = "";
        }

        public void ReadValues(Data data, string path)
        {
            try { NextcloudProtected = data.GetValue(path + "NextcloudProtected") ?? ""; }
            catch { NextcloudProtected = ""; }
            try { UploadOnly = bool.TryParse(data.GetValue(path + "UploadOnly"), out var enabled) && enabled; }
            catch { UploadOnly = false; }
            try
            {
                Folder = Data.UnescapeString(data.GetValue(@"" + path + @"Folder"));
            }
            catch
            {
                Folder = "";
            }

            try
            {
                SetDirectory = bool.Parse(data.GetValue(@"" + path + @"SetDirectory"));
            }
            catch
            {
                SetDirectory = false;
            }
        }

        public void StoreValues(Data data, string path)
        {
            data.SetValue(@"" + path + @"Folder", Data.EscapeString(Folder));
            data.SetValue(@"" + path + @"SetDirectory", SetDirectory.ToString());
            data.SetValue(path + "NextcloudProtected", NextcloudProtected);
            data.SetValue(path + "UploadOnly", UploadOnly.ToString());
        }

        public SaveDialog Copy()
        {
            var copy = new SaveDialog();

            copy.Folder = Folder;
            copy.SetDirectory = SetDirectory;
            copy.NextcloudProtected = NextcloudProtected;
            copy.UploadOnly = UploadOnly;

            return copy;
        }

        public override bool Equals(object o)
        {
            if (!(o is SaveDialog)) return false;
            var v = o as SaveDialog;

            if (!Folder.Equals(v.Folder)) return false;
            if (!SetDirectory.Equals(v.SetDirectory)) return false;

            return NextcloudProtected == v.NextcloudProtected && UploadOnly == v.UploadOnly;
        }

        public override string ToString()
        {
            var sb = new StringBuilder();

            sb.AppendLine("Folder=" + Folder);
            sb.AppendLine("SetDirectory=" + SetDirectory);

            return sb.ToString();
        }

        public override int GetHashCode()
        {
            // ReSharper disable once BaseObjectGetHashCodeCallInGetHashCode
            return base.GetHashCode();
        }

        // Custom Code starts here
        // START_CUSTOM_SECTION:GENERAL
        // END_CUSTOM_SECTION:GENERAL
        // Custom Code ends here. Do not edit below
    }
}
