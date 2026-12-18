using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// Layar Figma 01: kamera AR, petunjuk pemindaian, dan kartu info hewan
/// dengan tombol "Pelajari" menuju layar Jelajah.
/// Hewan yang belum terbuka menampilkan kuis dulu: harus dijawab benar (boleh coba lagi),
/// baru hewan itu terbuka di Jelajah dan kartu infonya muncul.
/// </summary>
public class ARScanController : MonoBehaviour, IBackHandler
{
    [Header("Modul AR")]
    [SerializeField] private ScanModuleBase arModule;

    [Header("UI")]
    [SerializeField] private Button btnBack;
    [SerializeField] private GameObject instructionPanel;
    [SerializeField] private TMP_Text txtInstruction;
    [SerializeField] private GameObject infoCard;
    [SerializeField] private TMP_Text txtName;
    [SerializeField] private TMP_Text txtLatin;
    [SerializeField] private TMP_Text txtFact;
    [FormerlySerializedAs("btnWeb")]
    [SerializeField] private Button btnLearn;
    [SerializeField] private Button btnCloseCard;
    [SerializeField] private TMP_Text txtStatus;

    private const string DefaultInstruction =
        "Arahkan kamera ke gambar hewan di halaman buku.";
    private const string HelpInstruction =
        "Belum terbaca? Mundurkan HP sampai seluruh gambar masuk ke bingkai, lalu tahan sebentar.";
    private const float HelpAfterSeconds = 8f;

    private AnimalInfo _current;
    private GameObject _aimFrame;
    private float _searchTime;

    private WebContent _content;
    private RectTransform _quizPanel;
    private string _quizAnimalId;
    private Coroutine _quizDone;

    private void OnEnable()
    {
        btnBack.onClick.AddListener(GoBack);
        btnLearn.onClick.AddListener(OpenAnimalPage);
        btnCloseCard.onClick.AddListener(CloseCard);
        arModule.OnAnimalFound += HandleAnimalFound;
        arModule.OnSessionError += HandleError;
    }

    private void OnDisable()
    {
        btnBack.onClick.RemoveListener(GoBack);
        btnLearn.onClick.RemoveListener(OpenAnimalPage);
        btnCloseCard.onClick.RemoveListener(CloseCard);
        arModule.OnAnimalFound -= HandleAnimalFound;
        arModule.OnSessionError -= HandleError;
    }

    private void Start()
    {
        infoCard.SetActive(false);
        instructionPanel.SetActive(true);
        txtInstruction.text = DefaultInstruction;
        txtStatus.text = string.Empty;
        CompactInstruction();
        MoveStatusToTop();
        _aimFrame = ScanGuide.Create(instructionPanel.transform.parent);

        _content = WebContent.Load();

        gameObject.AddComponent<ARGestureInput>();
        arModule.Initialize("terumbu_karang");
        arModule.StartSession();
    }

    private void Update()
    {
        if (!instructionPanel.activeSelf || infoCard.activeSelf || QuizOpen) return;
        _searchTime += Time.unscaledDeltaTime;
        if (_searchTime > HelpAfterSeconds && txtInstruction.text == DefaultInstruction)
            txtInstruction.text = HelpInstruction;
    }

    /// <summary>
    /// Panel petunjuk di scene menutupi hampir seluruh layar kamera.
    /// Dipindah jadi pita kecil di bawah supaya halaman buku tetap terlihat.
    /// </summary>
    private void CompactInstruction()
    {
        var rt = (RectTransform)instructionPanel.transform;
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.offsetMin = new Vector2(50f, 70f);
        rt.offsetMax = new Vector2(-50f, 330f);
        var tr = txtInstruction.rectTransform;
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(40f, 20f);
        tr.offsetMax = new Vector2(-40f, -20f);
        txtInstruction.fontSize = 40f;
        txtInstruction.enableAutoSizing = true;
        txtInstruction.fontSizeMin = 28f;
        txtInstruction.fontSizeMax = 40f;
        var img = instructionPanel.GetComponent<Image>();
        if (img != null) img.color = new Color(0.04f, 0.17f, 0.36f, 0.78f);
    }

    /// <summary>
    /// Tulisan "Geser untuk memutar..." dipindah ke atas layar (di bawah tombol kembali),
    /// supaya tidak tertutup kartu kuis / kartu info di bagian bawah.
    /// </summary>
    private void MoveStatusToTop()
    {
        RectTransform rt = txtStatus.rectTransform;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(60f, -400f);
        rt.offsetMax = new Vector2(-60f, -300f);
        txtStatus.alignment = TextAlignmentOptions.Center;
        txtStatus.enableAutoSizing = true;
        txtStatus.fontSizeMin = 24f;
        txtStatus.fontSizeMax = 34f;
        txtStatus.raycastTarget = false;
        txtStatus.transform.SetAsLastSibling();
    }

    private void OnDestroy()
    {
        if (arModule != null) arModule.StopSession();
    }

    private void HandleAnimalFound(AnimalInfo animal)
    {
        // kuis hewan ini sedang dikerjakan: jangan diulang dari awal saat marker terbaca lagi
        if (QuizOpen && _quizAnimalId == animal.id) return;

        _current = animal;
        instructionPanel.SetActive(false);
        if (_aimFrame != null) _aimFrame.SetActive(false);
        AppState.Instance?.MarkFound(animal.id);

        WebContent.Animal data = _content != null ? _content.Find(animal.id) : null;

        // unlock berurutan: hewan ini masih bergembok sampai hewan sebelumnya selesai
        bool seqLocked = data != null && !WebContent.IsKnown(animal.id) && !_content.CanUnlock(animal.id);
        ModelLock.Set(animal.id, seqLocked); // model jadi siluet abu-abu + gembok
        if (seqLocked)
        {
            infoCard.SetActive(false);
            ShowLocked(data);
            Debug.Log($"[ARScan] Hewan ditemukan tapi masih terkunci (urutan): {animal.displayName}");
            return;
        }

        bool needsQuiz = data != null && data.quiz != null && data.quiz.options != null
                         && data.quiz.options.Length > 0 && !WebContent.IsKnown(animal.id);
        if (needsQuiz)
        {
            infoCard.SetActive(false);
            ShowQuiz(data);
            Debug.Log($"[ARScan] Hewan ditemukan (terkunci, kuis dulu): {animal.displayName}");
            return;
        }
        if (data == null) WebContent.MarkKnown(animal.id); // tanpa kuis: langsung terbuka
        ShowInfoCard(animal);
    }

    private void ShowInfoCard(AnimalInfo animal)
    {
        HideQuiz();
        txtName.text = animal.displayName;
        txtLatin.text = animal.latinName;
        txtFact.text = animal.funFact;

        infoCard.SetActive(true);
        txtStatus.text = "Geser untuk memutar, cubit untuk memperbesar";
        Debug.Log($"[ARScan] Hewan ditemukan: {animal.displayName}");
    }

    // ------------------------------------------------------------------ kuis setelah scan

    private bool QuizOpen => _quizPanel != null && _quizPanel.gameObject.activeSelf;

    /// <summary>Kartu kuis di bagian bawah layar; model 3D tetap terlihat di atasnya.</summary>
    private void ShowQuiz(WebContent.Animal a)
    {
        HideQuiz();
        _quizAnimalId = a.id;

        Transform parent = infoCard.transform.parent;
        _quizPanel = UiKit.Card(parent, "KuisScan", UiKit.Cream, 18, 36);
        _quizPanel.anchorMin = new Vector2(0f, 0f);
        _quizPanel.anchorMax = new Vector2(1f, 0f);
        _quizPanel.pivot = new Vector2(0.5f, 0f);
        _quizPanel.offsetMin = new Vector2(40f, 60f);
        _quizPanel.offsetMax = new Vector2(-40f, 60f);
        var fit = _quizPanel.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        _quizPanel.SetSiblingIndex(infoCard.transform.GetSiblingIndex());

        UiKit.Label(_quizPanel, "Kuis untuk membuka " + a.name, 34, UiKit.CoralDark, TextAlignmentOptions.Center, true);
        UiKit.Label(_quizPanel, a.quiz.q, 44, UiKit.Navy, TextAlignmentOptions.Center, true);

        TMP_Text feedback = null;
        var all = new List<Button>();
        var order = new List<int>();
        for (int i = 0; i < a.quiz.options.Length; i++) order.Add(i);
        for (int i = order.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (order[i], order[j]) = (order[j], order[i]);
        }
        foreach (int i in order)
        {
            int k = i;
            Button b = null;
            b = UiKit.Pill(_quizPanel, a.quiz.options[k], Color.white, UiKit.Navy, () =>
            {
                if (k == a.quiz.answer)
                {
                    UiKit.Recolor(b, UiKit.OkBg, UiKit.Ok);
                    foreach (Button x in all) x.interactable = false;
                    WebContent.MarkKnown(a.id);
                    Say(feedback, $"Benar! {a.name} sekarang terbuka di Jelajah.", true);
                    if (_quizDone != null) StopCoroutine(_quizDone);
                    _quizDone = StartCoroutine(AfterCorrect());
                }
                else
                {
                    // salah: tombol ini dimatikan, pilihan lain masih bisa dicoba
                    UiKit.Recolor(b, UiKit.BadBg, UiKit.Bad);
                    b.interactable = false;
                    Say(feedback, "Belum tepat. Coba lagi ya!", false);
                }
            }, 104, 36);
            all.Add(b);
        }
        feedback = UiKit.Label(_quizPanel, "Jawab dengan benar untuk membuka info lengkapnya.", 30, UiKit.Navy,
            TextAlignmentOptions.Center, true);
        UiKit.Pill(_quizPanel, "Nanti saja", UiKit.Cream2, UiKit.Navy, CloseCard, 90, 32);

        PopIn.Play(_quizPanel.gameObject);
        txtStatus.text = "Geser untuk memutar, cubit untuk memperbesar";
    }

    /// <summary>Kartu gembok: hewan ini belum boleh dibuka, kerjakan hewan yang lebih dulu.</summary>
    private void ShowLocked(WebContent.Animal a)
    {
        HideQuiz();
        _quizAnimalId = a.id;
        WebContent.Animal next = _content.NextToUnlock();

        Transform parent = infoCard.transform.parent;
        _quizPanel = UiKit.Card(parent, "KunciScan", UiKit.Cream, 18, 36);
        _quizPanel.anchorMin = new Vector2(0f, 0f);
        _quizPanel.anchorMax = new Vector2(1f, 0f);
        _quizPanel.pivot = new Vector2(0.5f, 0f);
        _quizPanel.offsetMin = new Vector2(40f, 60f);
        _quizPanel.offsetMax = new Vector2(-40f, 60f);
        var fit = _quizPanel.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        _quizPanel.SetSiblingIndex(infoCard.transform.GetSiblingIndex());

        RectTransform holder = UiKit.Node("Gembok", _quizPanel);
        UiKit.Size(holder, 140);
        RectTransform badge = UiKit.Node("Badge", holder);
        badge.anchorMin = badge.anchorMax = new Vector2(0.5f, 0.5f);
        badge.sizeDelta = new Vector2(140f, 140f);
        UiKit.Img(badge, UiKit.Circle, UiKit.Navy).raycastTarget = false;
        RectTransform icon = UiKit.Node("Icon", badge);
        icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 0.5f);
        icon.anchoredPosition = new Vector2(0f, 4f);
        icon.sizeDelta = new Vector2(84f, 84f);
        UiKit.Img(icon, LockLook.LockIcon, UiKit.Sun).raycastTarget = false;

        UiKit.Label(_quizPanel, a.name + " masih terkunci", 44, UiKit.Navy, TextAlignmentOptions.Center, true);
        string msg = next != null
            ? $"Buka dulu {next.name} di halaman {next.page:00}: baca halamannya, scan gambarnya, lalu jawab kuisnya dengan benar."
            : "Selesaikan hewan sebelumnya dulu ya.";
        UiKit.Label(_quizPanel, msg, 34, UiKit.Navy, TextAlignmentOptions.Center);
        UiKit.Pill(_quizPanel, "Oke", UiKit.Coral, Color.white, CloseCard, 96, 36);

        PopIn.Play(_quizPanel.gameObject);
        txtStatus.text = string.Empty;
    }

    private IEnumerator AfterCorrect()
    {
        yield return new WaitForSecondsRealtime(1.4f);
        _quizDone = null;
        if (_current != null && _current.id == _quizAnimalId) ShowInfoCard(_current);
        else HideQuiz();
    }

    private void HideQuiz()
    {
        if (_quizDone != null) { StopCoroutine(_quizDone); _quizDone = null; }
        if (_quizPanel != null) Destroy(_quizPanel.gameObject);
        _quizPanel = null;
        _quizAnimalId = null;
    }

    private static void Say(TMP_Text t, string message, bool good)
    {
        if (t == null) return;
        t.text = message;
        t.color = good ? UiKit.Ok : UiKit.Bad;
        PopIn.Play(t.gameObject);
    }

    private void HandleError(string message)
    {
        instructionPanel.SetActive(true);
        txtInstruction.text = message;
    }

    /// <summary>Membuka halaman hewan di layar Jelajah, di dalam aplikasi.</summary>
    private void OpenAnimalPage()
    {
        if (_current == null) return;
        ExploreController.PendingAnimalId = _current.id;
        NavigationManager.Instance.Push(SceneNames.EXPLORE);
    }

    private void CloseCard()
    {
        HideQuiz();
        infoCard.SetActive(false);
        instructionPanel.SetActive(true);
        txtInstruction.text = DefaultInstruction;
        txtStatus.text = string.Empty;
        _searchTime = 0f;
        if (_aimFrame != null) _aimFrame.SetActive(true);
    }

    private void GoBack()
    {
        if (!NavigationManager.Instance.Back())
            NavigationManager.Instance.Replace(SceneNames.MAIN_MENU);
    }

    public bool OnBackPressed()
    {
        if (infoCard.activeSelf || QuizOpen) { CloseCard(); return true; }
        GoBack();
        return true;
    }
}
