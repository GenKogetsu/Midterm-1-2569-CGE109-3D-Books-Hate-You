#region Imports
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
#endregion

// Only a rotating refresh token is persisted, protected for the current Windows user.
public static class WindowsSession
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Blob { public int size; public IntPtr data; }

    [DllImport("crypt32.dll", CharSet = CharSet.Unicode)]
    private static extern bool CryptProtectData(ref Blob input, string description, IntPtr entropy,
        IntPtr reserved, IntPtr prompt, int flags, out Blob output);

    [DllImport("crypt32.dll")]
    private static extern bool CryptUnprotectData(ref Blob input, IntPtr description, IntPtr entropy,
        IntPtr reserved, IntPtr prompt, int flags, out Blob output);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr memory);

    private static string FileName => Path.Combine(Application.persistentDataPath, "books.session");

    public static void Clear() => File.Delete(FileName);

    private static byte[] ConvertBlob(byte[] bytes, bool encrypt)
    {
        var pin = GCHandle.Alloc(bytes, GCHandleType.Pinned);
        var input = new Blob { size = bytes.Length, data = pin.AddrOfPinnedObject() };
        Blob result = default;
        try
        {
            bool ok = encrypt
                ? CryptProtectData(ref input, null, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 1, out result)
                : CryptUnprotectData(ref input, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 1, out result);
            if (!ok) throw new IOException("Windows session protection unavailable");
            var output = new byte[result.size];
            Marshal.Copy(result.data, output, 0, result.size);
            return output;
        }
        finally
        {
            if (result.data != IntPtr.Zero) LocalFree(result.data);
            pin.Free();
        }
    }

    internal static string Read(string project)
    {
        try
        {
            if (!File.Exists(FileName)) return null;
            string value = Encoding.UTF8.GetString(ConvertBlob(File.ReadAllBytes(FileName), false));
            return value.StartsWith(project + "|", StringComparison.Ordinal) ? value.Substring(project.Length + 1) : null;
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    internal static bool Store(string project, string token)
    {
        try
        {
            if (string.IsNullOrEmpty(token)) Clear();
            else File.WriteAllBytes(FileName, ConvertBlob(Encoding.UTF8.GetBytes(project + "|" + token), true));
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }
}
