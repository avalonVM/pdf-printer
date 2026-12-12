using System;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;
using clawSoft.clawPDF.Shared.Helper;
using clawSoft.clawPDF.Utilities;

namespace clawSoft.clawPDF.SetupHelper.Driver
{
    internal static class ProfileQueueCommand
    {
        internal const string InstallerState = @"SOFTWARE\PdfPrinter\Installer";

        internal static int Run(CommandLineParser args)
        {
            using (var state = Registry.LocalMachine.OpenSubKey(InstallerState))
                if (!Equals(state?.GetValue("OwnsPrinters"), 1))
                    return 4;

            try
            {
                var mode = args.GetArgument("ProfileQueue");
                if (!args.HasArgument("Entries") || (mode != "save" && mode != "remove"))
                    return 2;
                var entries = args.GetArgument("Entries").Split(';').Select(ParseEntry).ToArray();
                if (entries.Length > 100 || entries.Any(entry => entry == null) ||
                    entries.Select(entry => entry.Item1).Distinct(StringComparer.OrdinalIgnoreCase).Count() != entries.Length ||
                    (mode == "remove" && entries.Length != 1))
                    return 2;

                int result = 0;
                foreach (var entry in entries)
                {
                    int status = Change(entry.Item1, entry.Item2, mode == "remove");
                    if (status != 0)
                        result = status;
                }
                return result;
            }
            catch (Exception ex) when (ex is FormatException || ex is Win32Exception ||
                                       ex is UnauthorizedAccessException || ex is ArgumentException)
            {
                return 4;
            }
        }

        private static Tuple<string, string> ParseEntry(string entry)
        {
            var pair = entry.Split(',');
            if (pair.Length != 2 || !PrinterHelper.IsProfileId(pair[0]))
                return null;
            var name = new UTF8Encoding(false, true).GetString(Convert.FromBase64String(pair[1]));
            return PrinterHelper.IsQueueName(name) ? Tuple.Create(pair[0], name) : null;
        }

        private static int Change(string id, string name, bool remove)
        {
            var queues = new PrinterHelper().GetProfileQueues();
            var current = queues.Where(queue => string.Equals(queue.Value, id, StringComparison.OrdinalIgnoreCase))
                .Select(queue => queue.Key).ToArray();
            if (current.Length > 1)
                return 3;
            if (current.Length == 0)
            {
                if (remove)
                    return 0;
                if (clawPDFInstaller.IsPrinterInstalled(name))
                    return 3;
                return new clawPDFInstaller().AddCustomclawPDFPrinter(name, PrinterHelper.ProfileCommentPrefix + id) ? 0 : 4;
            }

            if (!remove && string.Equals(current[0], name, StringComparison.Ordinal))
                return 0;
            if (!remove && !string.Equals(current[0], name, StringComparison.OrdinalIgnoreCase) &&
                clawPDFInstaller.IsPrinterInstalled(name))
                return 3;
            return Modify(current[0], id, name, remove);
        }

        private static int Modify(string current, string id, string name, bool remove)
        {
            var handle = IntPtr.Zero;
            if (NativeMethods.OpenPrinter(current, ref handle, new PRINTER_DEFAULTS { DesiredAccess = 0x0000000C }) == 0)
                return 4;
            try
            {
                NativeMethods.GetPrinter(handle, 2, IntPtr.Zero, 0, out var bytes);
                if (bytes == 0 || bytes > 1048576)
                    return 4;
                var buffer = Marshal.AllocHGlobal((int)bytes);
                try
                {
                    if (!NativeMethods.GetPrinter(handle, 2, buffer, bytes, out _))
                        return 4;
                    var queue = Marshal.PtrToStructure<PRINTER_INFO_2>(buffer);
                    var actual = PrinterHelper.ProfileIdForQueue(queue.pPrinterName, queue.pDriverName,
                        queue.pPortName, queue.pComment);
                    if (!string.Equals(actual, id, StringComparison.OrdinalIgnoreCase) || queue.cJobs != 0)
                        return 3;
                    if (remove)
                        return NativeMethods.DeletePrinter(handle) ? 0 : 4;
                    queue.pPrinterName = name;
                    queue.pComment = PrinterHelper.ProfileCommentPrefix + id;
                    queue.pSecurityDescriptor = IntPtr.Zero;
                    return NativeMethods.SetPrinter(handle, 2, ref queue, 0) ? 0 : 4;
                }
                finally { Marshal.FreeHGlobal(buffer); }
            }
            finally { NativeMethods.ClosePrinter(handle); }
        }
    }
}
