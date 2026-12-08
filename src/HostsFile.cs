using System;
using System.IO;
using System.Text;

namespace InstagramPause
{
    internal static class HostsRules
    {
        private const string Begin = "# BEGIN InstagramPause managed block";
        private const string End = "# END InstagramPause managed block";
        private static readonly string[] Domains = {
            "instagram.com", "www.instagram.com", "m.instagram.com", "i.instagram.com",
            "api.instagram.com", "graph.instagram.com", "edge-chat.instagram.com",
            "about.instagram.com", "help.instagram.com", "l.instagram.com"
        };
        private static string Block()
        {
            StringBuilder result = new StringBuilder("\r\n" + Begin + "\r\n");
            foreach (string domain in Domains) {
                result.Append("0.0.0.0 " + domain + "\r\n");
                result.Append(":: " + domain + "\r\n");
            }
            return result.Append(End + "\r\n").ToString();
        }
        internal static string SetBlocked(string text, bool blocked)
        {
            string block = Block();
            string clean = text;
            while (clean.Contains(Begin) || clean.Contains(End)) {
                int index = clean.IndexOf(block, StringComparison.Ordinal);
                if (index < 0)
                    throw new InvalidDataException("Instagram Pause's hosts entries were edited externally. No changes were made. Restore or remove the section between the InstagramPause markers in the Windows hosts file, then try again.");
                clean = clean.Remove(index, block.Length);
            }
            return blocked ? clean + block : clean;
        }
    }

    internal sealed class HostsFile
    {
        private readonly string path;
        internal HostsFile(string path) { this.path = path; }
        internal void SetBlocked(bool blocked)
        {
            // Latin-1 is a byte-preserving transport, including an existing UTF-8 BOM.
            Encoding encoding = Encoding.GetEncoding(28591);
            using (FileStream stream = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read)) {
                if (stream.Length > 4 * 1024 * 1024) throw new IOException("The hosts file is unusually large. No changes were made.");
                byte[] original = new byte[(int)stream.Length];
                int read = 0;
                while (read < original.Length) {
                    int count = stream.Read(original, read, original.Length - read);
                    if (count == 0) throw new EndOfStreamException();
                    read += count;
                }
                if (Array.IndexOf(original, (byte)0) >= 0)
                    throw new InvalidDataException("The hosts file uses an unsupported encoding. No changes were made.");
                string before = encoding.GetString(original);
                string after = HostsRules.SetBlocked(before, blocked);
                if (before == after) return;
                string backup = path + ".InstagramPause.backup";
                if (!File.Exists(backup)) {
                    using (FileStream saved = new FileStream(backup, FileMode.CreateNew, FileAccess.Write, FileShare.Read)) {
                        saved.Write(original, 0, original.Length);
                        saved.Flush(true);
                    }
                }
                byte[] updated = encoding.GetBytes(after);
                try {
                    stream.Position = 0;
                    stream.Write(updated, 0, updated.Length);
                    stream.SetLength(updated.Length);
                    stream.Flush(true);
                } catch {
                    // Best effort rollback while the exclusive write handle is still ours.
                    try {
                        stream.Position = 0;
                        stream.Write(original, 0, original.Length);
                        stream.SetLength(original.Length);
                        stream.Flush(true);
                    } catch { }
                    throw;
                }
            }
        }
    }
}
