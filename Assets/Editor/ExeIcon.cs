using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace StarGyre.EditorTools
{
    /// <summary>
    /// Puts Assets/icon.ico into the finished Windows program (RSG-T343). Unity 7 left its own cube there, whatever PlayerSettings said.
    /// tools/make_icons.py draws the file; every size in it goes in, in place of the group of icons the player came with.
    /// </summary>
    public sealed class ExeIcon : IPostprocessBuildWithReport
    {
        const string Source = "Assets/icon.ico";
        const int Icon = 3, Group = 14;

        public int callbackOrder => 100;

        public void OnPostprocessBuild(BuildReport report)
        {
#if UNITY_EDITOR_WIN
            if (report.summary.platform != BuildTarget.StandaloneWindows64) return;
            int n = Put(report.summary.outputPath, File.ReadAllBytes(Source));
            Debug.Log("[StarGyre] icon: " + n + " sizes in " + report.summary.outputPath);
#endif
        }

#if UNITY_EDITOR_WIN
        delegate bool EachName(IntPtr module, IntPtr type, IntPtr name, IntPtr extra);
        delegate bool EachLanguage(IntPtr module, IntPtr type, IntPtr name, ushort language, IntPtr extra);

        [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)] static extern IntPtr LoadLibraryExW(string file, IntPtr none, uint flags);
        [DllImport("kernel32")] static extern bool FreeLibrary(IntPtr module);
        [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern bool EnumResourceNamesW(IntPtr module, IntPtr type, EachName each, IntPtr extra);
        [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern bool EnumResourceLanguagesW(IntPtr module, IntPtr type, IntPtr name, EachLanguage each, IntPtr extra);
        [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)] static extern IntPtr BeginUpdateResourceW(string file, bool clear);
        [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)] static extern bool UpdateResourceW(IntPtr update, IntPtr type, IntPtr name, ushort language, byte[] data, uint size);
        [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)] static extern bool EndUpdateResourceW(IntPtr update, bool discard);

        /// <summary>The program's first group of icons becomes the ones in this file. How many there were.</summary>
        static int Put(string exe, byte[] ico)
        {
            exe = Path.GetFullPath(exe);
            int name = 0;
            ushort language = 0;
            IntPtr module = LoadLibraryExW(exe, IntPtr.Zero, 2);       // as data
            if (module == IntPtr.Zero) throw new BuildFailedException("no icon: cannot read " + exe);
            EnumResourceNamesW(module, (IntPtr)Group, (m, t, n, x) =>
            {
                if ((long)n > 0xffff) return true;      // named by a word
                name = (int)n;
                EnumResourceLanguagesW(m, t, n, (m2, t2, n2, l, x2) => { language = l; return false; }, IntPtr.Zero);
                return false;
            }, IntPtr.Zero);
            FreeLibrary(module);
            if (name == 0) name = 1;

            int count = BitConverter.ToUInt16(ico, 4);
            const int First = 500;      // clear of the numbers the old ones have
            var group = new byte[6 + 14 * count];
            Array.Copy(ico, group, 6);
            IntPtr update = BeginUpdateResourceW(exe, false);
            if (update == IntPtr.Zero) throw new BuildFailedException("no icon: cannot write " + exe);
            bool good = true;
            for (int i = 0; i < count; i++)
            {
                int at = 6 + 16 * i, size = BitConverter.ToInt32(ico, at + 8), from = BitConverter.ToInt32(ico, at + 12);
                var image = new byte[size];
                Array.Copy(ico, from, image, 0, size);
                Array.Copy(ico, at, group, 6 + 14 * i, 12);
                BitConverter.GetBytes((ushort)(First + i)).CopyTo(group, 6 + 14 * i + 12);
                good &= UpdateResourceW(update, (IntPtr)Icon, (IntPtr)(First + i), language, image, (uint)size);
            }
            good &= UpdateResourceW(update, (IntPtr)Group, (IntPtr)name, language, group, (uint)group.Length);
            good &= EndUpdateResourceW(update, !good);
            if (!good) throw new BuildFailedException("the icon did not go into " + exe + " (" + Marshal.GetLastWin32Error() + ")");
            return count;
        }
#endif
    }
}
