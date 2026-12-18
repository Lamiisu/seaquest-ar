using UnityEngine;

/// <summary>
/// Data satu hewan laut: dicocokkan dengan gambar marker di halaman buku.
/// </summary>
[CreateAssetMenu(fileName = "Animal", menuName = "SeaQuest/Animal Info")]
public class AnimalInfo : ScriptableObject
{
    [Header("Identitas")]
    public string id = "ikan_badut";
    [Tooltip("Harus sama persis dengan nama gambar di Reference Image Library.")]
    public string referenceImageName = "02_ikan_badut";
    public string displayName = "Ikan Badut";
    public string latinName = "Amphiprion ocellaris";

    [Header("Marker (Vuforia)")]
    [Tooltip("Gambar karakter hewan di halaman buku. Harus Read/Write enabled dan tidak dikompresi.")]
    public Texture2D markerTexture;
    [Tooltip("Lebar gambar marker saat dicetak (meter).")]
    public float markerWidth = 0.09f;

    [Header("Isi kartu")]
    [TextArea(2, 5)] public string funFact = "";

    [Header("Model 3D")]
    [Tooltip("Model 3D (GLB/FBX/OBJ hasil Hunyuan3D atau prefab). Kosongkan untuk memakai bentuk sementara.")]
    public GameObject prefab;
    [Tooltip("Ukuran sisi terpanjang model di atas halaman buku (meter). Model otomatis diperkecil/diperbesar ke ukuran ini.")]
    public float modelScale = 0.08f;
    [Tooltip("Putar model bila hasil generate menghadap arah yang salah (derajat).")]
    public Vector3 modelRotation = Vector3.zero;
    public Color placeholderColor = new Color(1f, 0.55f, 0.2f);
}
