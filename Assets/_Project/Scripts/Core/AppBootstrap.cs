using UnityEngine;

/// <summary>
/// Membuat objek persisten (_App) sebelum scene pertama dimuat, sehingga
/// AppState dan NavigationManager selalu ada di scene mana pun Play dimulai.
/// </summary>
public static class AppBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateApp()
    {
        if (Object.FindFirstObjectByType<AppState>() != null) return;
        GameObject app = new GameObject("_App");
        app.AddComponent<AppState>();
        app.AddComponent<NavigationManager>();
    }
}
