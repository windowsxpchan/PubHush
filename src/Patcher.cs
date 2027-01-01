using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace PubHush
{
    public enum PatchState { Original, Patched }

    /// <summary>The file is not a Publisher build this tool understands. Nothing was changed.</summary>
    public class UnsupportedException : Exception
    {
        public UnsupportedException(string message) : base(message) { }
    }

    /// <summary>Publisher is running, so its file cannot be replaced.</summary>
    public class InUseException : Exception
    {
        public InUseException() : base("Publisher is still running. Close it and try again. If no window is open, wait a minute or end MSPUB.EXE in Task Manager.") { }
    }

    /// <summary>Where the "should the retirement message be shown?" function starts in the file.</summary>
    public class Target
    {
        public int Offset;
        public PatchState State;
    }

    public static class Patcher
    {
        // xor eax, eax / ret : "no, don't show it"
        static readonly byte[] Patch = { 0x33, 0xC0, 0xC3 };

        // Names of the settings that only the retirement check uses.
        static readonly string[] Markers =
        {
            "RemovalTUICutOffDateYear", "RemovalTUICutOffDateMonth", "RemovalTUICutOffDateDay", "RemovalTUICadence"
        };

        public static string BackupPath(string exe) { return exe + ".original"; }

        public static Target Inspect(string exe) { return Locate(File.ReadAllBytes(exe)); }

        /// <summary>
        /// Finds the check by what it does, not by a fixed position:
        /// one function must refer to all four settings, and have exactly one caller that uses its yes/no answer.
        /// </summary>
        public static Target Locate(byte[] b)
        {
            try { return LocateCore(b); }
            catch (IndexOutOfRangeException) { throw new UnsupportedException("This file is not a valid Windows program."); }
            catch (ArgumentException) { throw new UnsupportedException("This file is not a valid Windows program."); }
        }

        static Target LocateCore(byte[] b)
        {
            Pe pe = new Pe(b);

            var wanted = new Dictionary<long, int>();
            for (int m = 0; m < Markers.Length; m++)
            {
                int at = FindString(b, Markers[m]);
                if (at < 0) throw new UnsupportedException("This copy of Publisher does not contain the retirement message, or it is not Publisher.");
                wanted[pe.ToRva(at)] = m;
            }

            // Which functions refer to the settings?
            var found = new Dictionary<long, int>();
            foreach (Section s in pe.Sections)
            {
                if (!s.Executable) continue;
                long end = Math.Min((long)s.Raw + s.Size, b.Length) - 8;
                for (long i = s.Raw; i < end; i++)
                {
                    // lea reg64, [rip + disp32]
                    if ((b[i] & 0xFB) != 0x48 || b[i + 1] != 0x8D || (b[i + 2] & 0xC7) != 0x05) continue;
                    long rva = i - s.Raw + s.Rva;
                    int marker;
                    if (!wanted.TryGetValue(rva + 7 + BitConverter.ToInt32(b, (int)i + 3), out marker)) continue;
                    long start = pe.FunctionStart(rva);
                    if (start < 0) continue;
                    int mask;
                    found.TryGetValue(start, out mask);
                    found[start] = mask | (1 << marker);
                }
            }

            long function = -1;
            foreach (var f in found)
            {
                if (f.Value != (1 << Markers.Length) - 1) continue;
                if (function >= 0) throw Unknown();
                function = f.Key;
            }
            if (function < 0) throw Unknown();

            // Exactly one caller, which stores or tests the answer straight away.
            int callers = 0;
            foreach (Section s in pe.Sections)
            {
                if (!s.Executable) continue;
                long end = Math.Min((long)s.Raw + s.Size, b.Length) - 8;
                for (long i = s.Raw; i < end; i++)
                {
                    if (b[i] != 0xE8 && b[i] != 0xE9) continue;
                    if (i - s.Raw + s.Rva + 5 + BitConverter.ToInt32(b, (int)i + 1) != function) continue;
                    bool storesAnswer = b[i + 5] == 0x88 && b[i + 6] == 0x05; // mov [rip + x], al
                    bool testsAnswer = b[i + 5] == 0x84 && b[i + 6] == 0xC0;  // test al, al
                    if (b[i] != 0xE8 || !(storesAnswer || testsAnswer)) throw Unknown();
                    callers++;
                }
            }
            if (callers != 1) throw Unknown();

            int offset = pe.ToOffset(function);
            if (offset < 0) throw Unknown();
            if (StartsWith(b, offset, Patch)) return new Target { Offset = offset, State = PatchState.Patched };

            // mov [rsp + 8], rbx : how the unmodified function starts
            if (!StartsWith(b, offset, new byte[] { 0x48, 0x89, 0x5C })) throw Unknown();
            return new Target { Offset = offset, State = PatchState.Original };
        }

        /// <summary>Backs the file up as MSPUB.EXE.original and turns the message off.</summary>
        public static void Apply(string exe)
        {
            byte[] data = File.ReadAllBytes(exe);
            Target t = Locate(data);
            if (t.State == PatchState.Patched) return;
            EnsureClosed(exe);

            byte[] patched = (byte[])data.Clone();
            Patch.CopyTo(patched, t.Offset);

            string backup = BackupPath(exe);
            if (File.Exists(backup) && !Same(File.ReadAllBytes(backup), data))
            {
                // Left over from before an Office update. Keep it, but out of the way.
                File.Move(backup, backup + "." + DateTime.Now.ToString("yyyyMMddHHmmss"));
            }

            string temp = exe + ".new";
            try
            {
                File.WriteAllBytes(temp, patched);
                if (!Same(File.ReadAllBytes(temp), patched)) throw new IOException("The new file could not be verified. Nothing was changed.");
                File.Replace(temp, exe, backup, true); // swaps in one step and keeps the original as the backup
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }

        /// <summary>Puts the original file back, but only if it is the original of the version now installed.</summary>
        public static void Restore(string exe)
        {
            byte[] data = File.ReadAllBytes(exe);
            Target t = Locate(data);
            if (t.State == PatchState.Original) return;

            string backup = BackupPath(exe);
            if (!File.Exists(backup)) throw new IOException("There is no backup (MSPUB.EXE.original) to restore. Repair Office from Windows Settings instead.");
            byte[] original = File.ReadAllBytes(backup);
            byte[] check = (byte[])original.Clone();
            if (check.Length == data.Length) Patch.CopyTo(check, t.Offset);
            if (Locate(original).State != PatchState.Original || !Same(check, data))
                throw new IOException("The backup belongs to a different version of Publisher, so it was not used. Repair Office from Windows Settings instead.");

            EnsureClosed(exe);
            File.Replace(backup, exe, null, true);
        }

        static void EnsureClosed(string exe)
        {
            foreach (Process p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(exe)))
            {
                using (p)
                {
                    string path;
                    try { path = p.MainModule.FileName; }
                    catch (InvalidOperationException) { continue; }                      // it has just closed
                    catch (System.ComponentModel.Win32Exception) { throw new InUseException(); } // can't tell, so assume it is this one
                    if (string.Equals(path, Path.GetFullPath(exe), StringComparison.OrdinalIgnoreCase)) throw new InUseException();
                }
            }
        }

        static UnsupportedException Unknown()
        {
            return new UnsupportedException("This version of Publisher is laid out differently, so it was left alone.");
        }

        static int FindString(byte[] b, string text)
        {
            byte[] n = Encoding.ASCII.GetBytes("\0" + text + "\0");
            for (int i = 0; i <= b.Length - n.Length; i++)
                if (b[i + 1] == n[1] && StartsWith(b, i, n)) return i + 1;
            return -1;
        }

        static bool StartsWith(byte[] b, int at, byte[] n)
        {
            if (at < 0 || at + n.Length > b.Length) return false;
            for (int i = 0; i < n.Length; i++) if (b[at + i] != n[i]) return false;
            return true;
        }

        static bool Same(byte[] a, byte[] b) { return a.Length == b.Length && StartsWith(a, 0, b); }

        class Section
        {
            public uint Rva, Size, Raw;
            public bool Executable;
        }

        /// <summary>The few parts of the 64-bit Windows program format that are needed here.</summary>
        class Pe
        {
            readonly byte[] b;
            readonly uint pdataRva, pdataSize;
            public readonly List<Section> Sections = new List<Section>();

            public Pe(byte[] data)
            {
                b = data;
                if (b.Length < 1024 || b[0] != 'M' || b[1] != 'Z') throw new UnsupportedException("This file is not a Windows program.");
                int pe = BitConverter.ToInt32(b, 60);
                if (BitConverter.ToUInt32(b, pe) != 0x4550) throw new UnsupportedException("This file is not a Windows program.");
                if (BitConverter.ToUInt16(b, pe + 4) != 0x8664) throw new UnsupportedException("Only 64-bit Publisher is supported.");

                int count = BitConverter.ToUInt16(b, pe + 6);
                int table = pe + 24 + BitConverter.ToUInt16(b, pe + 20);
                pdataRva = BitConverter.ToUInt32(b, pe + 24 + 112 + 24);
                pdataSize = BitConverter.ToUInt32(b, pe + 24 + 112 + 28);
                for (int i = 0; i < count; i++)
                {
                    int q = table + 40 * i;
                    Sections.Add(new Section
                    {
                        Rva = BitConverter.ToUInt32(b, q + 12),
                        Size = BitConverter.ToUInt32(b, q + 16),
                        Raw = BitConverter.ToUInt32(b, q + 20),
                        Executable = (BitConverter.ToUInt32(b, q + 36) & 0x20000000) != 0
                    });
                }
            }

            public int ToOffset(long rva)
            {
                foreach (Section s in Sections)
                    if (rva >= s.Rva && rva < (long)s.Rva + s.Size) return (int)(rva - s.Rva + s.Raw);
                return -1;
            }

            public long ToRva(int offset)
            {
                foreach (Section s in Sections)
                    if (offset >= s.Raw && offset < (long)s.Raw + s.Size) return offset - s.Raw + s.Rva;
                return -1;
            }

            /// <summary>Start of the function around an address, from the program's own function table.</summary>
            public long FunctionStart(long rva)
            {
                int table = ToOffset(pdataRva);
                if (table < 0) return -1;
                for (int i = table; i + 12 <= table + pdataSize; i += 12)
                {
                    uint begin = BitConverter.ToUInt32(b, i);
                    if (rva < begin || rva >= BitConverter.ToUInt32(b, i + 4)) continue;
                    // A large function can be split up; follow the links back to its first part.
                    uint unwind = BitConverter.ToUInt32(b, i + 8);
                    for (int hops = 0; hops < 32; hops++)
                    {
                        int u = ToOffset(unwind);
                        if (u < 0) return -1;
                        if (((b[u] >> 3) & 4) == 0) return begin;
                        int parent = u + 4 + 2 * ((b[u + 2] + 1) & ~1);
                        begin = BitConverter.ToUInt32(b, parent);
                        unwind = BitConverter.ToUInt32(b, parent + 8);
                    }
                    return -1;
                }
                return -1;
            }
        }
    }
}
