using System;
using System.IO;
using UnityEngine;

internal static class DeathPhotoArchive
{
    private static string Folder => Path.Combine(Application.persistentDataPath, "DeathPhotos");

    internal static void Save(Texture2D frame, string scene)
    {
        try
        {
            if (!frame) return;
            Directory.CreateDirectory(Folder);
            string name = $"{DateTime.UtcNow:yyyyMMdd_HHmmss_fffffff}_{scene}_{Guid.NewGuid():N}.jpg";
            File.WriteAllBytes(Path.Combine(Folder, name), frame.EncodeToJPG(85));
        }
        catch (IOException ex) { Debug.LogWarning($"Could not save death photo: {ex.Message}"); }
        catch (UnauthorizedAccessException ex) { Debug.LogWarning($"Could not save death photo: {ex.Message}"); }
    }

    internal static string[] ListPhotos()
    {
        try
        {
            if (!Directory.Exists(Folder)) return Array.Empty<string>();
            string[] files = Directory.GetFiles(Folder, "*.jpg");
            Array.Sort(files, StringComparer.Ordinal);
            return files;
        }
        catch (IOException) { return Array.Empty<string>(); }
        catch (UnauthorizedAccessException) { return Array.Empty<string>(); }
    }

    internal static byte[] ReadPhoto(string path)
    {
        try { return File.ReadAllBytes(path); }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }
}
