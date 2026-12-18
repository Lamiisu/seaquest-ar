using System.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// SeaQuest → Server Web: atur alamat API Laravel (API PWI 2) dan uji koneksinya tanpa Play.
/// </summary>
public static class SeaQuestServerTool
{
    private const string ConfigPath = "Assets/_Project/Resources/AppConfig.asset";

    [MenuItem("SeaQuest/Server Web/Pilih AppConfig (isi alamat API)")]
    public static void SelectConfig()
    {
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<AppConfig>(ConfigPath);
        EditorGUIUtility.PingObject(Selection.activeObject);
    }

    [MenuItem("SeaQuest/Server Web/Uji Koneksi API")]
    public static void TestFromMenu()
    {
        string report = Test();
        EditorUtility.DisplayDialog("Uji koneksi API", report, "OK");
    }

    [MenuItem("SeaQuest/Server Web/Hapus Data Tersimpan dari Server")]
    public static void Clear()
    {
        ServerContent.ClearCache();
        Debug.Log("[Server] Salinan data server dihapus. Aplikasi kembali memakai data bawaan sampai tersambung lagi.");
    }

    /// <summary>Batch: -executeMethod SeaQuestServerTool.TestBatch [-apiUrl http://host/api]</summary>
    public static void TestBatch()
    {
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-apiUrl")
            {
                var config = AssetDatabase.LoadAssetAtPath<AppConfig>(ConfigPath);
                config.apiBaseUrl = args[i + 1];
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssets();
            }
        }
        Debug.Log("[Server] HASIL UJI:\n" + Test());
    }

    private static string Test()
    {
        if (!ServerContent.Configured) return "Alamat API belum diisi. Buka SeaQuest → Server Web → Pilih AppConfig.";

        Run(ServerContent.Refresh());
        WebContent content = WebContent.Load();
        WebContent.Animal a = content.animals.Count > 0 ? content.animals[0] : null;
        return ServerContent.LastMessage + "\n\n" + ServerContent.StatusText() +
               (a != null ? $"\n\nContoh: {a.name}\n\"{a.tagline}\"\nKuis tetap dari aplikasi: {a.quiz?.q}" : "");
    }

    /// <summary>Menjalankan coroutine sampai selesai di luar Play mode (menunggu permintaan web).</summary>
    private static void Run(IEnumerator routine)
    {
        var stack = new System.Collections.Generic.Stack<IEnumerator>();
        stack.Push(routine);
        float deadline = (float)EditorApplication.timeSinceStartup + 30f;
        while (stack.Count > 0 && EditorApplication.timeSinceStartup < deadline)
        {
            IEnumerator top = stack.Peek();
            if (!top.MoveNext()) { stack.Pop(); continue; }
            if (top.Current is IEnumerator inner) stack.Push(inner);
            else if (top.Current is UnityWebRequestAsyncOperation op)
                while (!op.isDone && EditorApplication.timeSinceStartup < deadline) System.Threading.Thread.Sleep(20);
        }
    }
}
