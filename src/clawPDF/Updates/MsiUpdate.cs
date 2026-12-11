using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace clawSoft.clawPDF.Updates
{
    internal static class MsiUpdate
    {
        internal const string UpgradeCode = "{565F294E-ED17-4B29-AB39-503B79078677}";
        internal const string PolicyKey = @"SOFTWARE\PdfPrinter\Updates";

        internal static string ReadPublisherPin()
        {
            using (var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
            using (var key = machine.OpenSubKey(PolicyKey))
            {
                var pin = key?.GetValue("PublisherCertificateSha256") as string;
                return Regex.IsMatch(pin ?? "", @"\A[a-f0-9]{64}\z", RegexOptions.IgnoreCase) ? pin : null;
            }
        }

        internal static bool IsInstalledVersion(Version current) => FindInstalledProduct(current) != null;

        internal static string FindInstalledProduct(Version current)
        {
            var code = new StringBuilder(39);
            for (uint index = 0; MsiEnumRelatedProducts(UpgradeCode, 0, index, code) == 0; index++)
            {
                var version = new StringBuilder(32);
                uint length = (uint)version.Capacity;
                if (Guid.TryParse(code.ToString(), out var id) && MsiQueryProductState(code.ToString()) == 5 &&
                    MsiGetProductInfo(code.ToString(), "VersionString", version, ref length) == 0 &&
                    version.ToString() == current.ToString(3))
                    return id.ToString("B");
            }
            return null;
        }

        internal static int VerifyAndInstall(string path, UpdatePackage package, byte[] signature, string publisherPin)
        {
            // Hold the verified file open for reading until Windows Installer finishes.
            using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var sha = SHA256.Create())
            {
                if (file.Length != package.Size || !MatchesHex(sha.ComputeHash(file), package.Sha256))
                    throw new InvalidDataException("Die Prüfsumme des Installationspakets stimmt nicht.");
                file.Position = 0;
                if (!ProjectReleaseSignature.Verify(file, signature))
                    throw new InvalidDataException("Die Projektsignatur des Installationspakets ist ungültig.");
                if (publisherPin != null)
                {
                    VerifyAuthenticode(path, file.SafeFileHandle.DangerousGetHandle());
                    using (var signer = new X509Certificate2(X509Certificate.CreateFromSignedFile(path)))
                    {
                        if (!MatchesHex(sha.ComputeHash(signer.RawData), publisherPin))
                            throw new InvalidDataException("Das Installationspaket stammt nicht vom eingerichteten Herausgeber.");
                    }
                }

                VerifyPackageIdentity(path, package.Version);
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
        }

        private static bool MatchesHex(byte[] value, string expected)
        {
            return string.Equals(BitConverter.ToString(value).Replace("-", ""), expected, StringComparison.OrdinalIgnoreCase);
        }

        private static void VerifyPackageIdentity(string path, Version version)
        {
            uint database;
            if (MsiOpenDatabase(path, IntPtr.Zero, out database) != 0)
                throw new InvalidDataException("Das Windows-Installer-Paket konnte nicht gelesen werden.");
            try
            {
                if (!string.Equals(ReadProperty(database, "UpgradeCode"), UpgradeCode, StringComparison.OrdinalIgnoreCase) ||
                    ReadProperty(database, "ProductVersion") != version.ToString(3) ||
                    ReadProperty(database, "ALLUSERS") != "1")
                    throw new InvalidDataException("Produktkennung, Installationsbereich oder Version des MSI passen nicht.");
            }
            finally { MsiCloseHandle(database); }
        }

        private static string ReadProperty(uint database, string property)
        {
            uint view;
            if (MsiDatabaseOpenView(database, "SELECT `Value` FROM `Property` WHERE `Property` = '" + property + "'", out view) != 0)
                throw new InvalidDataException("Die Paketdaten konnten nicht gelesen werden.");
            try
            {
                uint record;
                if (MsiViewExecute(view, 0) != 0 || MsiViewFetch(view, out record) != 0)
                    throw new InvalidDataException("Im Paket fehlt eine erforderliche Eigenschaft.");
                try
                {
                    var value = new StringBuilder(128);
                    uint length = (uint)value.Capacity;
                    if (MsiRecordGetString(record, 1, value, ref length) != 0)
                        throw new InvalidDataException("Eine Paketeigenschaft ist ungültig.");
                    return value.ToString();
                }
                finally { MsiCloseHandle(record); }
            }
            finally { MsiCloseHandle(view); }
        }

        private static void VerifyAuthenticode(string path, IntPtr handle)
        {
            var action = new Guid("00AAC56B-CD44-11D0-8CC2-00C04FC295EE");
            var file = new TrustFile
            {
                Size = (uint)Marshal.SizeOf(typeof(TrustFile)),
                Path = path,
                File = handle
            };
            var pointer = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(TrustFile)));
            try
            {
                Marshal.StructureToPtr(file, pointer, false);
                var trust = new TrustData
                {
                    Size = (uint)Marshal.SizeOf(typeof(TrustData)),
                    UI = 2, // WTD_UI_NONE
                    RevocationChecks = 1, // WTD_REVOKE_WHOLECHAIN
                    UnionChoice = 1, // WTD_CHOICE_FILE
                    FileInfo = pointer,
                    StateAction = 1, // WTD_STATEACTION_VERIFY
                    ProviderFlags = 0x80 // WTD_REVOCATION_CHECK_CHAIN_EXCLUDE_ROOT
                };
                try
                {
                    if (WinVerifyTrust(new IntPtr(-1), ref action, ref trust) != 0)
                        throw new InvalidDataException("Windows konnte die Signatur des Installationspakets nicht bestätigen.");
                }
                finally
                {
                    trust.StateAction = 2; // WTD_STATEACTION_CLOSE
                    WinVerifyTrust(new IntPtr(-1), ref action, ref trust);
                }
            }
            finally
            {
                Marshal.DestroyStructure(pointer, typeof(TrustFile));
                Marshal.FreeHGlobal(pointer);
            }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct TrustFile
        {
            public uint Size;
            [MarshalAs(UnmanagedType.LPWStr)] public string Path;
            public IntPtr File;
            public IntPtr KnownSubject;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct TrustData
        {
            public uint Size;
            public IntPtr PolicyCallback, SipClient;
            public uint UI, RevocationChecks, UnionChoice;
            public IntPtr FileInfo;
            public uint StateAction;
            public IntPtr StateData, UrlReference;
            public uint ProviderFlags, UIContext;
            public IntPtr SignatureSettings;
        }

        [DllImport("wintrust.dll", ExactSpelling = true)]
        private static extern int WinVerifyTrust(IntPtr window, ref Guid action, ref TrustData data);

        [DllImport("msi.dll", CharSet = CharSet.Unicode)]
        private static extern uint MsiEnumRelatedProducts(string upgradeCode, uint reserved, uint index, StringBuilder productCode);
        [DllImport("msi.dll", CharSet = CharSet.Unicode)]
        private static extern int MsiQueryProductState(string productCode);
        [DllImport("msi.dll", CharSet = CharSet.Unicode)]
        private static extern uint MsiGetProductInfo(string productCode, string property, StringBuilder value, ref uint length);
        [DllImport("msi.dll", CharSet = CharSet.Unicode)]
        private static extern uint MsiOpenDatabase(string path, IntPtr mode, out uint database);
        [DllImport("msi.dll", CharSet = CharSet.Unicode)]
        private static extern uint MsiDatabaseOpenView(uint database, string query, out uint view);
        [DllImport("msi.dll")]
        private static extern uint MsiViewExecute(uint view, uint record);
        [DllImport("msi.dll")]
        private static extern uint MsiViewFetch(uint view, out uint record);
        [DllImport("msi.dll", CharSet = CharSet.Unicode)]
        private static extern uint MsiRecordGetString(uint record, uint field, StringBuilder value, ref uint length);
        [DllImport("msi.dll")]
        private static extern uint MsiCloseHandle(uint handle);
    }
}
