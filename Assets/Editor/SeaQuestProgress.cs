using UnityEditor;
using UnityEngine;

/// <summary>Menu demo untuk progres buka-kunci hewan (disimpan di PlayerPrefs).</summary>
public static class SeaQuestProgress
{
    [MenuItem("SeaQuest/Progres/Kunci Semua Hewan")]
    public static void LockAll()
    {
        WebContent.ResetKnown();
        Debug.Log("[SeaQuest] Semua hewan dikunci lagi. Scan + jawab kuis untuk membukanya.");
    }

    [MenuItem("SeaQuest/Progres/Buka Semua Hewan")]
    public static void UnlockAll()
    {
        WebContent.Load().UnlockAll();
        Debug.Log("[SeaQuest] Semua hewan dibuka.");
    }
}
