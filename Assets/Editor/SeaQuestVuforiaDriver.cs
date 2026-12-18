#if UNITY_EDITOR_WIN
using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Memastikan UnityDriver.dll milik Vuforia sudah termuat di Editor sebelum Play.
/// Tanpa ini, scan pakai webcam kadang gagal dengan
/// "Failed to create Vuforia engine: Vuforia driver library load error",
/// karena Vuforia mencari driver itu berdasarkan nama saja dan Editor tidak selalu memuatnya lebih dulu.
/// Hanya jalan di Editor Windows, tidak ikut ke APK.
/// </summary>
[InitializeOnLoad]
public static class SeaQuestVuforiaDriver
{
    private const string PackageName = "com.ptc.vuforia.engine";
    private const string DriverRelativePath = "Vuforia/Plugins/Windows/x64/UnityDriver.dll";

    [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr LoadLibraryW(string path);

    static SeaQuestVuforiaDriver()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.ExitingEditMode) LoadDriver();
        };
        LoadDriver();
    }

    private static void LoadDriver()
    {
        var package = UnityEditor.PackageManager.PackageInfo.FindForPackageName(PackageName);
        if (package == null) return;

        string path = Path.Combine(package.resolvedPath, DriverRelativePath);
        if (!File.Exists(path))
        {
            Debug.LogWarning($"[SeaQuest] UnityDriver.dll tidak ditemukan di {path}");
            return;
        }

        if (LoadLibraryW(path) == IntPtr.Zero)
            Debug.LogWarning($"[SeaQuest] Gagal memuat UnityDriver.dll (kode {Marshal.GetLastWin32Error()}).");
    }
}
#endif
