using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Layar "Jelajah": versi aplikasi dari web interaktif (daftar hewan, halaman hewan dengan
/// model 3D dan lima kartu info, uji ingatan, Kuis Terumbu Karang, Siapa Makan Apa?).
/// Header, tab, dan beranda tersimpan sebagai objek di scene (boleh diedit); tombolnya dicari
/// berdasarkan nama. Halaman lain dibuat dari kode. Isi dari Resources/WebContent.json. Tanpa internet.
/// </summary>
public class ExploreController : MonoBehaviour, IBackHandler
{
    public enum Page { Home, Animal, Quiz, Match }

    /// <summary>Diisi layar lain (kartu info AR) untuk langsung membuka satu hewan.</summary>
    public static string PendingAnimalId;

    [SerializeField] private AnimalDatabase database;

    [Header("Dibuat lewat menu SeaQuest → Pasang Jelajah sebagai Objek")]
    [SerializeField] private RectTransform _content;
    [SerializeField] private ScrollRect _scroll;
    [SerializeField] private RectTransform _home;
    [SerializeField] private Button _back;
    [SerializeField] private Button[] _tabs; // urutan: Hewan, Kuis, Cocokkan

    private static readonly Page[] TabPages = { Page.Home, Page.Quiz, Page.Match };

    private WebContent _data;
    private Page _page;
    private bool _ready;

    private static readonly Color[] TabColors = { Book.Coral, Book.Teal, Book.Blue, Book.Orange, UiKit.CoralDark };
    private static readonly string[] TabNames = { "Ciri Fisik", "Rumahnya (Habitat)", "Makanan Favorit", "Peran di Ekosistem", "Tahukah Kamu?" };

    private void OnDestroy() => ServerContent.Updated -= HandleServerUpdate;

    private void HandleServerUpdate() => ServerContent.Apply(_data);

    private void Start()
    {
        Init();
        string id = PendingAnimalId;
        PendingAnimalId = null;
        WebContent.Animal pending = id != null ? _data.Find(id) : null;
        if (pending != null && WebContent.IsKnown(pending.id)) ShowAnimal(pending);
        else ShowHome();
    }

    public void Init()
    {
        if (_ready) return;
        _ready = true;
        _data = WebContent.Load();
        if (Application.isPlaying && ServerContent.Configured)
        {
            // ambil teks terbaru di belakang layar; halaman hewan berikutnya langsung memakainya
            ServerContent.Updated += HandleServerUpdate;
            StartCoroutine(ServerContent.Refresh());
        }
        if (_content == null || _home == null)
        {
            BuildShell();
            BuildHome();
        }
        CompactHeader();
        AddUnlockHelp();
        HideMatch();
        Wire();
    }

#if UNITY_EDITOR
    /// <summary>Membuat header dan beranda sebagai objek scene. Mengembalikan akar canvasnya.</summary>
    public GameObject Bake()
    {
        _data = WebContent.Load();
        GameObject canvas = BuildShell();
        BuildHome();
        CompactHeader();
        UiKit.Recolor(_tabs[0], UiKit.Coral, UiKit.Navy);
        _tabs[0].GetComponentInChildren<TMP_Text>().color = Color.white;
        return canvas;
    }
#endif

    /// <summary>Tombol tersimpan di scene tidak membawa aksinya, jadi dipasang di sini.</summary>
    private void Wire()
    {
        if (_back != null) _back.onClick.AddListener(() => OnBackPressed());
        Action[] open = { ShowHome, ShowQuiz, ShowMatch };
        for (int i = 0; i < _tabs.Length; i++)
        {
            int k = i;
            _tabs[i].onClick.AddListener(() => open[k]());
        }
        foreach (WebContent.Animal a in _data.animals)
        {
            WebContent.Animal animal = a;
            OnClick("Grid/" + a.id, () => OpenCard(animal));
        }
        OnClick("Btn Kuis", ShowQuiz);
        OnClick("Btn Cocokkan", ShowMatch);
        OnClick("Btn Scan", Scan);
    }

    private void OnClick(string path, Action action)
    {
        Transform t = _home.Find(path);
        if (t != null && t.TryGetComponent(out Button button)) button.onClick.AddListener(() => action());
    }

    public bool OnBackPressed()
    {
        if (_page != Page.Home) { ShowHome(); return true; }
        if (NavigationManager.Instance != null && !NavigationManager.Instance.Back())
            NavigationManager.Instance.Replace(SceneNames.MAIN_MENU);
        return true;
    }

    // ------------------------------------------------------------------ kerangka

    // Ukuran header versi ringkas untuk layar HP. Dipasang saat jalan, jadi berlaku juga untuk
    // header yang sudah tersimpan di scene (tidak perlu bake ulang).
    private const float TopHeight = 184f;

    private void CompactHeader()
    {
        if (_content == null || _home == null) return;
        Transform safe = _content.parent != null ? _content.parent.parent : null;
        if (safe == null) return;

        if (safe.Find("Top") is RectTransform top)
        {
            top.sizeDelta = new Vector2(top.sizeDelta.x, TopHeight);
            if (top.TryGetComponent(out VerticalLayoutGroup col))
            {
                col.spacing = 10f;
                col.padding = new RectOffset(24, 24, 12, 12);
            }
            if (top.Find("TitleRow") is RectTransform title)
            {
                UiKit.Size(title, 72);
                foreach (TMP_Text t in title.GetComponentsInChildren<TMP_Text>(true))
                    if (_back == null || !t.transform.IsChildOf(_back.transform)) t.fontSize = 48f;
            }
            if (top.Find("Nav") is RectTransform nav) UiKit.Size(nav, 74);
        }
        if (_back != null)
        {
            UiKit.Size(_back, 72, 92);
            SetPillFont(_back, 40f);
        }
        foreach (Button tab in _tabs ?? Array.Empty<Button>())
        {
            if (tab == null) continue;
            UiKit.Size(tab, 74);
            SetPillFont(tab, 32f);
        }

        if (safe.Find("Scroll") is RectTransform view) view.offsetMax = new Vector2(view.offsetMax.x, -TopHeight);
        if (_content.TryGetComponent(out VerticalLayoutGroup body)) body.padding = new RectOffset(40, 40, 24, 40);

        if (_home.TryGetComponent(out VerticalLayoutGroup home)) home.spacing = 22f;
        if (_home.Find("Judul") is Transform judul && judul.TryGetComponent(out TMP_Text h))
        {
            h.fontSize = 52f;
            h.lineSpacing = -14f;
        }
        if (_home.Find("Pengantar") is Transform intro && intro.TryGetComponent(out TMP_Text p)) p.fontSize = 30f;
    }

    private static void SetPillFont(Button b, float size)
    {
        TMP_Text t = b.GetComponentInChildren<TMP_Text>(true);
        if (t == null) return;
        t.fontSizeMax = size;
        t.fontSize = size;
    }

    private GameObject BuildShell()
    {
        var canvasGo = new GameObject("ExploreCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;

        Book.Backdrop(canvasGo.transform, ground: false);

        RectTransform safe = UiKit.Fill(UiKit.Node("SafeArea", canvasGo.transform, typeof(SafeAreaFitter)));

        // bilah atas navy
        RectTransform top = UiKit.Node("Top", safe);
        top.anchorMin = new Vector2(0f, 1f);
        top.anchorMax = Vector2.one;
        top.pivot = new Vector2(0.5f, 1f);
        top.sizeDelta = new Vector2(0f, 250f);
        top.anchoredPosition = Vector2.zero;
        UiKit.Column(top, 14, 28, 18);

        RectTransform title = UiKit.Node("TitleRow", top);
        UiKit.Size(title, 90);
        var row = UiKit.Row(title, 16);
        row.childForceExpandWidth = false;
        _back = UiKit.Pill(title, "<", UiKit.Cream, UiKit.Navy, null, 90, 52);
        _back.name = "Btn Kembali";
        UiKit.Size(_back, 90, 110);
        TMP_Text brand = UiKit.Label(title, "SeaQuest", 58, Book.Title, TextAlignmentOptions.Left, true);
        Book.GameTitle(brand);
        brand.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

        RectTransform nav = UiKit.Node("Nav", top);
        UiKit.Size(nav, 90);
        UiKit.Row(nav, 14);
        string[] tabNames = { "Hewan", "Kuis", "Cocokkan" };
        _tabs = new Button[tabNames.Length];
        for (int i = 0; i < tabNames.Length; i++)
        {
            _tabs[i] = UiKit.Pill(nav, tabNames[i], UiKit.Cream, UiKit.Navy, null, 90, 36);
            _tabs[i].name = "Tab " + tabNames[i];
        }

        // isi yang bisa digulir
        RectTransform view = UiKit.Fill(UiKit.Node("Scroll", safe), 0, 0, 0, 250);
        UiKit.Img(view, null, new Color(0f, 0f, 0f, 0.001f));
        view.gameObject.AddComponent<RectMask2D>();
        _scroll = view.gameObject.AddComponent<ScrollRect>();
        _content = UiKit.Node("Content", view);
        _content.anchorMin = new Vector2(0f, 1f);
        _content.anchorMax = Vector2.one;
        _content.pivot = new Vector2(0.5f, 1f);
        _content.offsetMin = _content.offsetMax = Vector2.zero;
        UiKit.Column(_content, 28, 40, 40);
        var fit = _content.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        _scroll.content = _content;
        _scroll.viewport = view;
        _scroll.horizontal = false;
        _scroll.scrollSensitivity = 40f;
        return canvasGo;
    }

    private void Open(Page page)
    {
        _page = page;
        for (int i = _content.childCount - 1; i >= 0; i--)
        {
            GameObject child = _content.GetChild(i).gameObject;
            if (child.transform == _home) continue;
            child.SetActive(false);
            if (Application.isPlaying) Destroy(child);
            else DestroyImmediate(child);
        }
        for (int i = 0; i < _tabs.Length; i++)
        {
            bool active = TabPages[i] == page;
            UiKit.Recolor(_tabs[i], active ? UiKit.Coral : UiKit.Cream, UiKit.Navy);
            _tabs[i].GetComponentInChildren<TMP_Text>().color = active ? Color.white : UiKit.Navy;
        }
        _home.gameObject.SetActive(page == Page.Home);
        _content.anchoredPosition = Vector2.zero;
        _scroll.velocity = Vector2.zero;
    }

    // ------------------------------------------------------------------ beranda

    public void ShowHome()
    {
        Open(Page.Home);
        RefreshProgress();
    }

    private void BuildHome()
    {
        _home = UiKit.Node("Beranda", _content);
        UiKit.Column(_home, 28);

        TMP_Text h = UiKit.Label(_home, "MENGENAL KEHIDUPAN DI\n<color=#FF6B4A>TERUMBU KARANG</color>", 66, Book.Title,
            TextAlignmentOptions.Center, true);
        h.name = "Judul";
        Book.GameTitle(h);
        h.lineSpacing = -18f;
        UiKit.Label(_home, "Pilih hewan laut, pelajari ciri-cirinya, lalu jawab pertanyaannya untuk mengumpulkan stempel!",
            36, Color.white, TextAlignmentOptions.Center, true).name = "Pengantar";

        RectTransform progress = UiKit.Card(_home, "Progress", UiKit.Cream, 14, 28);
        UiKit.Label(progress, $"0 / {_data.animals.Count} hewan dikenal", 38, UiKit.Navy, TextAlignmentOptions.Center, true).name = "Jumlah";
        ProgressBar(progress, 0f);

        RectTransform grid = UiKit.Node("Grid", _home);
        var g = grid.gameObject.AddComponent<GridLayoutGroup>();
        g.cellSize = new Vector2(484f, 470f);
        g.spacing = new Vector2(28f, 28f);
        g.childAlignment = TextAnchor.UpperCenter;
        g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        g.constraintCount = 2;
        int rows = (_data.animals.Count + 1) / 2;
        UiKit.Size(grid, rows * 470f + (rows - 1) * 28f);
        foreach (WebContent.Animal a in _data.animals) AnimalCard(grid, a);

        UiKit.Pill(_home, "Kuis Terumbu Karang", UiKit.Coral, Color.white, null, 130, 46).name = "Btn Kuis";
        UiKit.Pill(_home, "Siapa Makan Apa?", UiKit.Sun, UiKit.Navy, null, 130, 46).name = "Btn Cocokkan";
        UiKit.Pill(_home, "Scan AR halaman buku", UiKit.Cream, UiKit.Navy, null, 130, 46).name = "Btn Scan";
        UiKit.Size(UiKit.Node("Spacer", _home), 40);
    }

    private void RefreshProgress()
    {
        int known = _data.KnownCount();
        Transform count = _home.Find("Progress/Jumlah");
        if (count != null) count.GetComponent<TMP_Text>().text = $"{known} / {_data.animals.Count} hewan terbuka";
        if (_home.Find("Progress/Bar/Track/Value") is RectTransform fill)
        {
            fill.anchorMax = new Vector2(_data.animals.Count == 0 ? 0f : Mathf.Clamp01(known / (float)_data.animals.Count), 1f);
            fill.gameObject.SetActive(known > 0);
        }
        foreach (WebContent.Animal a in _data.animals)
        {
            Transform card = _home.Find("Grid/" + a.id);
            if (card != null) LockLook.Apply(card, a, !WebContent.IsKnown(a.id), _data.CanUnlock(a.id));
            Transform stamp = _home.Find($"Grid/{a.id}/Body/Stamp");
            if (stamp == null) continue;
            bool show = WebContent.IsKnown(a.id);
            stamp.gameObject.SetActive(show);
            if (show && Application.isPlaying) PopIn.Play(stamp.gameObject, 0.35f);
        }
    }

    private void AnimalCard(RectTransform grid, WebContent.Animal a)
    {
        RectTransform card = UiKit.Node(a.id, grid);
        var border = card.gameObject.AddComponent<Image>();
        Book.Shape(border, "kartu", UiKit.Cream);
        var button = card.gameObject.AddComponent<Button>();
        button.targetGraphic = border;
        card.gameObject.AddComponent<ButtonScaleFeedback>();

        RectTransform body = UiKit.Fill(UiKit.Node("Body", card), 6, 12, 6, 6);

        RectTransform circle = Anchor(UiKit.Node("Circle", body), new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(290f, 290f));
        Color tint = UiKit.Hex(a.color);
        UiKit.Img(circle, UiKit.Circle, Color.Lerp(Color.white, tint, 0.28f)).raycastTarget = false;
        Picture(circle, a.id, 262f);

        TMP_Text name = UiKit.Label(body, a.name, 44, UiKit.Navy, TextAlignmentOptions.Center, true);
        Anchor(name.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 100f), new Vector2(450f, 60f));
        name.enableAutoSizing = true;
        name.fontSizeMax = 44;
        name.fontSizeMin = 28;
        TMP_Text page = UiKit.Label(body, "Halaman " + a.page.ToString("00"), 30, new Color(0.11f, 0.16f, 0.29f, 0.7f));
        Anchor(page.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(450f, 44f));

        RectTransform stamp = Anchor(UiKit.Node("Stamp", body), Vector2.one, new Vector2(-84f, -38f), new Vector2(140f, 52f));
        UiKit.Img(stamp, UiKit.Round, UiKit.Ok).raycastTarget = false;
        TMP_Text s = UiKit.Label(stamp, "Kenal", 28, Color.white, TextAlignmentOptions.Center, true);
        UiKit.Fill(s.rectTransform);
        stamp.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------ halaman hewan

    public void ShowAnimal(WebContent.Animal a)
    {
        if (!WebContent.IsKnown(a.id)) { ShowHome(); return; } // hewan terkunci tidak bisa dibuka
        Open(Page.Animal);
        Color tint = UiKit.Hex(a.color);

        RectTransform frame = UiKit.Card(_content, "Viewer", Color.Lerp(Color.white, tint, 0.3f), 8, 16);
        RectTransform stage = UiKit.Node("Stage", frame);
        UiKit.Size(stage, 760);
        AnimalInfo info = FindInfo(a.id);
        if (info != null && info.prefab != null)
        {
            RectTransform raw = Anchor(UiKit.Node("Model", stage, typeof(RawImage)), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 760f));
            ModelViewer.Create(raw.GetComponent<RawImage>(), info);
            UiKit.Label(frame, "Geser untuk memutar, cubit untuk memperbesar", 30, UiKit.Navy, TextAlignmentOptions.Center, true);
        }
        else Picture(stage, a.id, 700f);

        RectTransform panel = UiKit.Card(_content, "Panel", UiKit.Cream, 22, 32);
        UiKit.Label(panel, "Halaman " + a.page.ToString("00") + " buku", 28, UiKit.Sun * 0.75f + UiKit.CoralDark * 0.25f, TextAlignmentOptions.Left, true);
        Book.Font(UiKit.Label(panel, a.name, 76, UiKit.Navy, TextAlignmentOptions.Left, true), Book.Heading);
        TMP_Text latin = UiKit.Label(panel, a.latin, 36, new Color(0.11f, 0.16f, 0.29f, 0.75f), TextAlignmentOptions.Left);
        latin.fontStyle = FontStyles.Italic;
        latin.color = Book.Teal;
        if (!string.IsNullOrEmpty(a.tagline))
        {
            RectTransform tag = UiKit.Card(panel, "Tagline", Color.white, 0, 18, 4);
            UiKit.Label(tag, "\"" + a.tagline + "\"", 34, UiKit.Navy, TextAlignmentOptions.Center, true);
        }

        // lima tab info
        RectTransform tabs = UiKit.Node("Tabs", panel);
        var g = tabs.gameObject.AddComponent<GridLayoutGroup>();
        g.cellSize = new Vector2(445f, 90f);
        g.spacing = new Vector2(16f, 16f);
        g.childAlignment = TextAnchor.UpperCenter;
        UiKit.Size(tabs, 3 * 90f + 2 * 16f);
        var buttons = new List<Button>();
        RectTransform body = UiKit.Card(panel, "TabBody", Color.white, 14, 30, 4);
        TMP_Text heading = UiKit.Label(body, "", 44, UiKit.CoralDark, TextAlignmentOptions.Left, true);
        TMP_Text text = UiKit.Label(body, "", 38, UiKit.Navy, TextAlignmentOptions.Left);
        string[] values = { a.info.ciri, a.info.rumah, a.info.makanan, a.info.peran, a.info.tahukah };
        Action<int> show = k =>
        {
            heading.text = TabNames[k];
            heading.color = TabColors[k];
            text.text = values[k];
            for (int i = 0; i < buttons.Count; i++)
            {
                UiKit.Recolor(buttons[i], i == k ? TabColors[i] : UiKit.Cream2, UiKit.Navy);
                buttons[i].GetComponentInChildren<TMP_Text>().color = i == k ? Color.white : UiKit.Navy;
            }
            LayoutRebuilder.MarkLayoutForRebuild(_content);
        };
        for (int i = 0; i < TabNames.Length; i++)
        {
            int k = i;
            buttons.Add(UiKit.Pill(tabs, TabNames[i], UiKit.Cream2, UiKit.Navy, () => show(k), 90, 34));
        }
        show(0);

        // uji ingatan
        UiKit.Label(panel, "Uji ingatanmu", 46, UiKit.Navy, TextAlignmentOptions.Left, true);
        UiKit.Label(panel, a.quiz.q, 38, UiKit.Navy, TextAlignmentOptions.Left, true);
        TMP_Text feedback = null;
        var options = Options(panel, a.quiz, (k, btn, all) =>
        {
            foreach (Button b in all) UiKit.Recolor(b, Color.white, UiKit.Navy);
            if (k == a.quiz.answer)
            {
                UiKit.Recolor(btn, UiKit.OkBg, UiKit.Ok);
                foreach (Button b in all) b.interactable = false;
                Say(feedback, "Benar! Stempel " + a.name + " masuk ke koleksimu.", true);
                WebContent.MarkKnown(a.id);
            }
            else
            {
                UiKit.Recolor(btn, UiKit.BadBg, UiKit.Bad);
                Say(feedback, "Belum tepat. Baca lagi kartunya, lalu coba lagi!", false);
            }
        });
        feedback = UiKit.Label(panel, WebContent.IsKnown(a.id) ? "Kamu sudah mengenal " + a.name + "!" : " ", 34, UiKit.Ok, TextAlignmentOptions.Center, true);

        // tombol sebelum/berikutnya hanya melompat ke hewan yang sudah terbuka
        WebContent.Animal prev = NeighbourUnlocked(a, -1);
        WebContent.Animal next = NeighbourUnlocked(a, +1);
        if (prev != null && next != null)
        {
            RectTransform pager = UiKit.Node("Pager", _content);
            UiKit.Size(pager, 110);
            UiKit.Row(pager, 24);
            UiKit.Pill(pager, "< " + prev.name, UiKit.Cream2, UiKit.Navy, () => ShowAnimal(prev), 110, 36);
            UiKit.Pill(pager, next.name + " >", UiKit.Cream2, UiKit.Navy, () => ShowAnimal(next), 110, 36);
        }
        UiKit.Pill(_content, "Scan AR halaman buku", UiKit.Coral, Color.white, Scan, 130, 46);

        // asal teks: server web Laravel (API PWI 2) atau data bawaan
        TMP_Text source = UiKit.Label(_content, ServerContent.StatusText(), 26, new Color(1f, 1f, 1f, 0.8f), TextAlignmentOptions.Center);
        source.name = "SumberData";
        Spacer(40);
    }

    // ------------------------------------------------------------------ kuis

    public void ShowQuiz()
    {
        // kuis besar hanya memakai hewan yang sudah terbuka lewat scan
        var order = Shuffle(_data.animals.FindAll(x => WebContent.IsKnown(x.id)));
        if (order.Count == 0) { QuizEmpty(); return; }
        QuizStep(order, 0, 0);
    }

    private void QuizEmpty()
    {
        Open(Page.Quiz);
        RectTransform panel = UiKit.Card(_content, "Quiz", UiKit.Cream, 26, 44);
        RectTransform icon = UiKit.Node("Gembok", panel);
        UiKit.Size(icon, 160);
        RectTransform badge = Anchor(UiKit.Node("Badge", icon), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(160f, 160f));
        UiKit.Img(badge, UiKit.Circle, UiKit.Navy);
        RectTransform lockIcon = Anchor(UiKit.Node("Icon", badge), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(96f, 96f));
        UiKit.Img(lockIcon, LockLook.LockIcon, UiKit.Sun);
        UiKit.Label(panel, "Kuis masih terkunci", 54, UiKit.Navy, TextAlignmentOptions.Center, true);
        UiKit.Label(panel, "Scan gambar hewan di buku dan jawab kuisnya dulu. Hewan yang sudah terbuka akan muncul di sini.",
            36, UiKit.Navy, TextAlignmentOptions.Center);
        UiKit.Pill(panel, "Scan AR halaman buku", UiKit.Coral, Color.white, Scan, 130, 46);
    }

    private void QuizStep(List<WebContent.Animal> order, int index, int score)
    {
        Open(Page.Quiz);
        if (index >= order.Count) { QuizEnd(score, order.Count); return; }
        WebContent.Animal a = order[index];

        RectTransform panel = UiKit.Card(_content, "Quiz", UiKit.Cream, 24, 36);
        TMP_Text head = UiKit.Label(panel, Head(index, order.Count, score), 36, UiKit.Navy, TextAlignmentOptions.Center, true);
        ProgressBar(panel, index / (float)order.Count);
        RectTransform pic = UiKit.Node("Pic", panel);
        UiKit.Size(pic, 360);
        Picture(pic, a.id, 360f);
        UiKit.Label(panel, a.quiz.q, 46, UiKit.Navy, TextAlignmentOptions.Center, true);

        int current = score;
        TMP_Text feedback = null;
        Button nextButton = null;
        Options(panel, a.quiz, (k, btn, all) =>
        {
            foreach (Button b in all)
            {
                b.interactable = false;
                if ((int)b.GetComponent<LayoutElement>().layoutPriority == a.quiz.answer + 1) UiKit.Recolor(b, UiKit.OkBg, UiKit.Ok);
            }
            if (k == a.quiz.answer)
            {
                current++;
                head.text = Head(index, order.Count, current);
                Say(feedback, "Benar!", true);
                WebContent.MarkKnown(a.id);
            }
            else
            {
                UiKit.Recolor(btn, UiKit.BadBg, UiKit.Bad);
                Say(feedback, "Jawabannya: " + a.quiz.options[a.quiz.answer], false);
            }
            nextButton.interactable = true;
        });
        feedback = UiKit.Label(panel, " ", 36, UiKit.Ok, TextAlignmentOptions.Center, true);
        nextButton = UiKit.Pill(panel, index == order.Count - 1 ? "Lihat nilai" : "Berikutnya >", UiKit.Coral, Color.white,
            () => QuizStep(order, index + 1, current), 120, 44);
        nextButton.interactable = false;
    }

    private static string Head(int index, int count, int score) => $"Soal {index + 1} dari {count}    Skor {score}";

    private void QuizEnd(int score, int count)
    {
        string msg = score == count ? "Luar biasa! Kamu penjaga terumbu karang sejati!"
            : score >= count * 0.6f ? "Hebat! Sedikit lagi jadi ahli laut!"
            : "Ayo baca lagi kartu hewannya, lalu coba lagi!";
        RectTransform panel = UiKit.Card(_content, "Result", UiKit.Cream, 30, 50);
        PopIn.Play(panel.gameObject);
        UiKit.Label(panel, "Nilai kamu", 56, UiKit.Navy, TextAlignmentOptions.Center, true);
        UiKit.Label(panel, $"{score} / {count}", 150, UiKit.Coral, TextAlignmentOptions.Center, true);
        UiKit.Label(panel, msg, 40, UiKit.Navy, TextAlignmentOptions.Center, true);
        UiKit.Pill(panel, "Main lagi", UiKit.Coral, Color.white, ShowQuiz, 120, 44);
        UiKit.Pill(panel, "Kembali ke hewan", UiKit.Cream2, UiKit.Navy, ShowHome, 120, 44);
    }

    // ------------------------------------------------------------------ cocokkan

    public void ShowMatch()
    {
        Open(Page.Match);
        RectTransform panel = UiKit.Card(_content, "Match", UiKit.Cream, 22, 28);
        UiKit.Label(panel, "Siapa Makan Apa?", 60, UiKit.Navy, TextAlignmentOptions.Center, true);
        UiKit.Label(panel, "Ketuk seekor hewan, lalu ketuk makanan favoritnya.", 34, UiKit.Navy);

        RectTransform columns = UiKit.Node("Columns", panel);
        var row = UiKit.Row(columns, 20);
        row.childAlignment = TextAnchor.UpperCenter;
        RectTransform left = UiKit.Node("Animals", columns);
        UiKit.Column(left, 18);
        RectTransform right = UiKit.Node("Foods", columns);
        UiKit.Column(right, 18);

        TMP_Text feedback = null;
        string selectedId = null;
        Button selected = null;
        int done = 0;
        var animalButtons = new List<Button>();

        foreach (WebContent.Food pair in Shuffle(new List<WebContent.Food>(_data.food)))
        {
            WebContent.Animal a = _data.Find(pair.id);
            if (a == null) continue;
            Button b = null;
            b = UiKit.Pill(left, a.name, Color.white, UiKit.Navy, () =>
            {
                foreach (Button other in animalButtons)
                    if (other.interactable) UiKit.Recolor(other, Color.white, UiKit.Navy);
                UiKit.Recolor(b, UiKit.Sun, UiKit.Navy);
                selected = b;
                selectedId = a.id;
            }, 170, 38);
            animalButtons.Add(b);
        }
        foreach (WebContent.Food pair in Shuffle(new List<WebContent.Food>(_data.food)))
        {
            WebContent.Food p = pair;
            Button b = null;
            b = UiKit.Pill(right, p.food, Color.white, UiKit.Navy, () =>
            {
                if (selected == null) { Say(feedback, "Pilih hewannya dulu ya!", false); return; }
                if (p.id != selectedId) { Say(feedback, "Hmm, bukan itu makanannya. Coba lagi!", false); return; }
                foreach (Button x in new[] { b, selected })
                {
                    UiKit.Recolor(x, UiKit.OkBg, UiKit.Ok);
                    x.interactable = false;
                }
                selected = null;
                done++;
                Say(feedback, done == _data.food.Count ? "Semua cocok! Kamu tahu makanan hewan laut!" : "Cocok!", true);
            }, 170, 34);
        }
        feedback = UiKit.Label(panel, " ", 36, UiKit.Ok, TextAlignmentOptions.Center, true);
        UiKit.Pill(panel, "Ulangi", UiKit.Cream2, UiKit.Navy, ShowMatch, 110, 40);
    }

    // ------------------------------------------------------------------ kunci hewan

    private Coroutine _hintRoutine;

    /// <summary>Kartu di beranda: buka bila sudah terbuka, kalau masih terkunci cukup goyang + petunjuk.</summary>
    private void OpenCard(WebContent.Animal a)
    {
        if (WebContent.IsKnown(a.id)) { ShowAnimal(a); return; }
        Transform card = _home.Find("Grid/" + a.id);
        if (card != null) StartCoroutine(Shake(card));
        Transform hint = _home.Find("Petunjuk Kunci");
        if (hint != null && hint.TryGetComponent(out TMP_Text t))
        {
            WebContent.Animal next = _data.NextToUnlock();
            t.text = _data.CanUnlock(a.id)
                ? $"{a.name} masih terkunci. Scan halaman {a.page:00} di buku, lalu jawab kuisnya dengan benar!"
                : $"{a.name} masih terkunci. Buka dulu {next.name} (halaman {next.page:00}) ya!";
            t.color = UiKit.Sun;
            PopIn.Play(t.gameObject);
            if (_hintRoutine != null) StopCoroutine(_hintRoutine);
            _hintRoutine = StartCoroutine(ResetHint(t, 4f));
        }
    }

    private const string HintDefault = "Buka hewan satu per satu sesuai urutan halaman buku: scan gambarnya, lalu jawab kuisnya dengan benar.";

    /// <summary>Bagian "Siapa Makan Apa?" (Cocokkan) tidak dipakai lagi di Jelajah.</summary>
    private void HideMatch()
    {
        if (_home != null && _home.Find("Btn Cocokkan") is Transform btn) btn.gameObject.SetActive(false);
        if (_tabs != null && _tabs.Length > 2 && _tabs[2] != null) _tabs[2].gameObject.SetActive(false);
    }

    private System.Collections.IEnumerator ResetHint(TMP_Text t, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        t.text = HintDefault;
        t.color = Color.white;
    }

    private static System.Collections.IEnumerator Shake(Transform card)
    {
        // kartu berada di GridLayoutGroup, jadi yang digoyang anak "Body"-nya saja
        Transform body = card.Find("Body");
        if (body == null) yield break;
        Vector3 start = body.localPosition;
        for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime)
        {
            float k = 1f - t / 0.4f;
            body.localPosition = start + new Vector3(Mathf.Sin(t * 60f) * 14f * k, 0f, 0f);
            yield return null;
        }
        body.localPosition = start;
    }

    private WebContent.Animal NeighbourUnlocked(WebContent.Animal a, int step)
    {
        int n = _data.animals.Count;
        int index = _data.animals.IndexOf(a);
        for (int i = 1; i < n; i++)
        {
            WebContent.Animal other = _data.animals[((index + step * i) % n + n) % n];
            if (WebContent.IsKnown(other.id)) return other;
        }
        return null;
    }

    /// <summary>
    /// Petunjuk cara membuka hewan + tombol "kunci ulang" untuk demo. Dibuat saat jalan
    /// di dalam beranda yang tersimpan di scene, tepat di bawah grid.
    /// </summary>
    private void AddUnlockHelp()
    {
        if (_home == null || !Application.isPlaying || _home.Find("Petunjuk Kunci") != null) return;
        Transform pengantar = _home.Find("Pengantar");
        if (pengantar != null && pengantar.TryGetComponent(out TMP_Text intro))
            intro.text = "Scan gambar hewan di buku, jawab kuisnya dengan benar, lalu buka kartunya di sini untuk info lengkap!";

        Transform grid = _home.Find("Grid");
        int at = grid != null ? grid.GetSiblingIndex() + 1 : _home.childCount;

        TMP_Text hint = UiKit.Label(_home, HintDefault, 30, Color.white, TextAlignmentOptions.Center, true);
        hint.name = "Petunjuk Kunci";
        hint.transform.SetSiblingIndex(at);

        // tombol demo: ketuk dua kali supaya tidak terhapus tanpa sengaja
        Transform spacer = _home.Find("Spacer");
        Button reset = null;
        bool armed = false;
        reset = UiKit.Pill(_home, "Kunci ulang semua hewan", UiKit.Cream2, UiKit.Navy, () =>
        {
            TMP_Text label = reset.GetComponentInChildren<TMP_Text>();
            if (!armed)
            {
                armed = true;
                label.text = "Yakin? Ketuk sekali lagi";
                UiKit.Recolor(reset, UiKit.BadBg, UiKit.Bad);
                return;
            }
            armed = false;
            label.text = "Kunci ulang semua hewan";
            UiKit.Recolor(reset, UiKit.Cream2, UiKit.Navy);
            WebContent.ResetKnown();
            ShowHome();
        }, 96, 32);
        reset.name = "Btn Kunci Ulang";
        if (spacer != null) reset.transform.SetSiblingIndex(spacer.GetSiblingIndex());

        // tombol demo presentasi: buka semua kartu tanpa scan satu per satu (juga ketuk dua kali)
        Button open = null;
        bool openArmed = false;
        open = UiKit.Pill(_home, "Buka semua hewan (demo)", UiKit.Cream2, UiKit.Navy, () =>
        {
            TMP_Text label = open.GetComponentInChildren<TMP_Text>();
            if (!openArmed)
            {
                openArmed = true;
                label.text = "Buka semua? Ketuk sekali lagi";
                return;
            }
            openArmed = false;
            label.text = "Buka semua hewan (demo)";
            _data.UnlockAll();
            ShowHome();
        }, 96, 32);
        open.name = "Btn Buka Semua";
        open.transform.SetSiblingIndex(reset.transform.GetSiblingIndex());
    }

    // ------------------------------------------------------------------ pembantu

    private List<Button> Options(Transform parent, WebContent.Quiz quiz, Action<int, Button, List<Button>> onPick)
    {
        var order = new List<int>();
        for (int i = 0; i < quiz.options.Length; i++) order.Add(i);
        var all = new List<Button>();
        foreach (int i in Shuffle(order))
        {
            int k = i;
            Button b = null;
            b = UiKit.Pill(parent, quiz.options[k], Color.white, UiKit.Navy, () => onPick(k, b, all), 120, 38);
            b.GetComponent<LayoutElement>().layoutPriority = k + 1; // menyimpan indeks asli jawaban
            all.Add(b);
        }
        return all;
    }

    private static void Say(TMP_Text t, string message, bool good)
    {
        t.text = message;
        t.color = good ? UiKit.Ok : UiKit.Bad;
        if (Application.isPlaying) PopIn.Play(t.gameObject);
    }

    private static void ProgressBar(Transform parent, float value)
    {
        RectTransform bar = UiKit.Node("Bar", parent);
        UiKit.Size(bar, 44);
        UiKit.Img(bar, UiKit.Round, UiKit.Navy);
        RectTransform track = UiKit.Fill(UiKit.Node("Track", bar), 5, 5, 5, 5);
        UiKit.Img(track, UiKit.Round, Color.white);
        RectTransform fill = UiKit.Node("Value", track);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
        fill.offsetMin = fill.offsetMax = Vector2.zero;
        UiKit.Img(fill, UiKit.Round, UiKit.Coral);
        fill.gameObject.SetActive(value > 0f);
    }

    /// <summary>Ilustrasi dari buku; ikan dan penyu mengibas, yang lain bergoyang pelan.</summary>
    private static void Picture(RectTransform parent, string id, float size)
    {
        Sprite sprite = Book.Sprite("hewan_" + id);
        if (sprite == null) return;
        RectTransform rt = Anchor(UiKit.Node("Illus", parent), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = false;
        float aspect = sprite.rect.width / sprite.rect.height;
        rt.sizeDelta = aspect >= 1f ? new Vector2(size, size / aspect) : new Vector2(size * aspect, size);
        img.raycastTarget = false;
        if (id.StartsWith("ikan") || id == "penyu_hijau") rt.gameObject.AddComponent<FishWiggle>().Set(size * 0.04f, 5f);
        else rt.gameObject.AddComponent<Ripple>().Set(4f, 0f, 1.6f);
    }

    private static RectTransform Anchor(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        return rt;
    }

    private void Spacer(float height) => UiKit.Size(UiKit.Node("Spacer", _content), height);

    private AnimalInfo FindInfo(string id)
    {
        if (database == null) return null;
        return database.animals.Find(x => x != null && x.id == id);
    }

    private void Scan()
    {
        if (NavigationManager.Instance != null) NavigationManager.Instance.Push(SceneNames.AR_SCAN);
    }

    private static List<T> Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }
}
