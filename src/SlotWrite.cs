using System;
using System.IO;
using System.Security.Cryptography;

namespace Sailwind.ReturnToMenu
{
    // One transaction for one requested native save. No deserialization, format conversion,
    // timestamp inference, or replacing the primary before the game finishes serializing.
    internal sealed class SlotWrite : IDisposable
    {
        private readonly string target, stage, previous;
        private readonly Func<int, string> backup;
        private readonly string original;
        private FileStream output;
        private string receipt;
        private bool backupRequested, issued, committed;
        internal string BackupWarning { get; private set; }
        internal SlotWrite(string slotPath, Func<int,string> getBackup)
        {
            target = Path.GetFullPath(slotPath);
            backup = getBackup;
            var id = Guid.NewGuid().ToString("N");
            stage = target + ".return-" + id + ".tmp";
            previous = target + ".return-" + id + ".previous";
            original = DigestIfPresent(target);
        }

        private static string Digest(Stream s)
        {
            using (var h = SHA256.Create()) return Convert.ToBase64String(h.ComputeHash(s));
        }
        private static string DigestIfPresent(string path)
        {
            try { using (var f = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read)) return Digest(f); }
            catch (FileNotFoundException) { return null; }
        }
        internal static bool SamePath(string a, string b) =>
            string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), Path.DirectorySeparatorChar == '\\' ?
                StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
        internal void ScheduleBackups()
        {
            if (backupRequested) throw new IOException("Unexpected second backup request.");
            backupRequested = true;
        }
        internal FileStream Open(string path)
        {
            if (!backupRequested || issued || !SamePath(path, target))
                throw new IOException("The native save changed its slot or output path.");
            output = new FileStream(stage, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None,
                                            65536, FileOptions.WriteThrough);
            issued = true; return output;
        }
        internal void Seal(Stream stream)
        {
            if (output == null || !ReferenceEquals(stream, output) || receipt != null || output.Length == 0)
                throw new IOException("No complete native save was produced.");
            output.Flush(true);
            output.Position = 0;
            receipt = Digest(output);
            output.Dispose();
            output = null;
        }
        internal void Publish(string currentPath)
        {
            if (committed || receipt == null || output != null || !SamePath(currentPath,target) ||
                receipt != DigestIfPresent(stage) || original != DigestIfPresent(target))
                throw new IOException("The slot changed or the new save could not be verified.");
            // File.Replace is same-volume atomic. Keep the previous primary even if verification
            // or backup rotation fails after this call.
            if (original == null) File.Move(stage, target);
            else File.Replace(stage, target, previous);
            committed = true;
            VerifyPublished();
            // The primary is now verified. A failed rotation must not prompt a second save.
            try { RotateBackups(); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException ||
                                      e is System.Security.SecurityException || e is NotSupportedException)
            {
                BackupWarning = "Save verified, but backup rotation failed. " + e.Message;
                if (original != null) BackupWarning += " Previous save: " + previous;
            }
        }
        internal void VerifyPublished()
        {
            if (!committed || receipt != DigestIfPresent(target))
                throw new IOException("The published save did not match this request.");
        }
        private void RotateBackups()
        {
            // Shift exactly like vanilla, including gaps and a slot whose primary did not exist.
            // Roll only after durable publication. Backup #5 expires; other inputs are moved once.
            for (int i=5; i>1; --i)
            {
                string source=backup(i-1), dest=backup(i);
                if (File.Exists(source))
                {
                    if (File.Exists(dest)) File.Replace(source,dest,null);
                    else File.Move(source,dest);
                }
                else if (File.Exists(dest)) File.Delete(dest);
            }
            if (original!=null) File.Move(previous,backup(1));
        }
        public void Dispose()
        {
            output?.Dispose(); output=null;
            // Delete only the unique staging file created by this request, not the live slot.
            if (issued && File.Exists(stage)) File.Delete(stage);
        }
    }
}
