using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Mematikan "Error Pause" di Console setiap kali Play.
/// Saat webcam dinyalakan, Vuforia selalu memicu error bawaan Unity "Could not pause pControl" yang
/// tidak berbahaya. Kalau Error Pause aktif, game langsung ter-pause dan layar tertahan putih di splash.
/// Hanya berlaku di Editor.
/// </summary>
[InitializeOnLoad]
public static class SeaQuestNoErrorPause
{
    private const int ErrorPauseFlag = 1 << 2;

    static SeaQuestNoErrorPause()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.ExitingEditMode) TurnOffErrorPause();
        };
    }

    private static void TurnOffErrorPause()
    {
        System.Type logEntries = null;
        foreach (Assembly assembly in System.AppDomain.CurrentDomain.GetAssemblies())
            if ((logEntries = assembly.GetType("UnityEditor.LogEntries")) != null) break;
        MethodInfo getFlags = logEntries?.GetProperty("consoleFlags", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetGetMethod(true);
        MethodInfo setFlag = logEntries?.GetMethod("SetConsoleFlag", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (getFlags == null || setFlag == null) return;

        int flags = (int)getFlags.Invoke(null, null);
        if ((flags & ErrorPauseFlag) == 0) return;

        setFlag.Invoke(null, new object[] { ErrorPauseFlag, false });
        Debug.Log("[SeaQuest] Error Pause dimatikan supaya error webcam Vuforia tidak mem-pause game.");
    }
}
