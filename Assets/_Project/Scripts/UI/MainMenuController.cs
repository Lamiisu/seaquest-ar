using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Layar Figma 00 (menu), 02 (About Us), 03 (Setting), dan 04 (dialog keluar).
/// Seluruh event dipasang lewat kode dengan pasangan AddListener/RemoveListener (Modul 4).
/// </summary>
public class MainMenuController : MonoBehaviour, IBackHandler
{
    [Header("Menu")]
    [SerializeField] private Button btnStart;
    [SerializeField] private Button btnAbout;
    [SerializeField] private Button btnSetting;
    [SerializeField] private Button btnQuit;

    [Header("Panel")]
    [SerializeField] private GameObject menuScreen;
    [SerializeField] private GameObject aboutScreen;
    [SerializeField] private GameObject settingScreen;
    [SerializeField] private GameObject quitDialog;

    [Header("Tombol kembali dan dialog")]
    [SerializeField] private Button btnAboutBack;
    [SerializeField] private Button btnSettingBack;
    [SerializeField] private Button btnStay;
    [SerializeField] private Button btnExit;

    [Header("Setting")]
    [SerializeField] private Toggle toggleMusic;
    [SerializeField] private Slider sliderVolume;

    private void OnEnable()
    {
        btnStart.onClick.AddListener(HandleStart);
        btnAbout.onClick.AddListener(ShowAbout);
        btnSetting.onClick.AddListener(ShowSetting);
        btnQuit.onClick.AddListener(ShowQuitDialog);
        btnAboutBack.onClick.AddListener(ShowMenu);
        btnSettingBack.onClick.AddListener(ShowMenu);
        btnStay.onClick.AddListener(CloseQuitDialog);
        btnExit.onClick.AddListener(QuitApp);
        toggleMusic.onValueChanged.AddListener(HandleMusicToggle);
        sliderVolume.onValueChanged.AddListener(HandleVolume);
    }

    private void OnDisable()
    {
        btnStart.onClick.RemoveListener(HandleStart);
        btnAbout.onClick.RemoveListener(ShowAbout);
        btnSetting.onClick.RemoveListener(ShowSetting);
        btnQuit.onClick.RemoveListener(ShowQuitDialog);
        btnAboutBack.onClick.RemoveListener(ShowMenu);
        btnSettingBack.onClick.RemoveListener(ShowMenu);
        btnStay.onClick.RemoveListener(CloseQuitDialog);
        btnExit.onClick.RemoveListener(QuitApp);
        toggleMusic.onValueChanged.RemoveListener(HandleMusicToggle);
        sliderVolume.onValueChanged.RemoveListener(HandleVolume);
    }

    private void Start()
    {
        if (AppState.Instance != null)
        {
            toggleMusic.SetIsOnWithoutNotify(AppState.Instance.MusicOn);
            sliderVolume.SetValueWithoutNotify(AppState.Instance.MusicVolume);
        }
        ShowMenu();
        quitDialog.SetActive(false);
    }

    private void HandleStart()
    {
        Debug.Log("[Menu] Start ditekan.");
        NavigationManager.Instance.Push(SceneNames.AR_SCAN);
    }

    private void ShowMenu() => ShowOnly(menuScreen);
    private void ShowAbout() => ShowOnly(aboutScreen);
    private void ShowSetting() => ShowOnly(settingScreen);

    private void ShowOnly(GameObject screen)
    {
        menuScreen.SetActive(screen == menuScreen);
        aboutScreen.SetActive(screen == aboutScreen);
        settingScreen.SetActive(screen == settingScreen);
    }

    private void ShowQuitDialog() => quitDialog.SetActive(true);
    private void CloseQuitDialog() => quitDialog.SetActive(false);

    private void QuitApp()
    {
        Debug.Log("[Menu] Keluar dari aplikasi.");
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private void HandleMusicToggle(bool on) => AppState.Instance?.SetMusicOn(on);
    private void HandleVolume(float v)
    {
        if (AppState.Instance == null) return;
        AppState.Instance.SetMusicVolume(v);
        // menggeser volume saat musik mati langsung menyalakan musik, supaya geserannya terdengar
        if (v > 0.01f && !AppState.Instance.MusicOn)
        {
            AppState.Instance.SetMusicOn(true);
            toggleMusic.SetIsOnWithoutNotify(true);
        }
    }

    /// <summary>Urutan Modul 6: tutup dialog/panel dulu, baru tawarkan keluar.</summary>
    public bool OnBackPressed()
    {
        if (quitDialog.activeSelf) { CloseQuitDialog(); return true; }
        if (!menuScreen.activeSelf) { ShowMenu(); return true; }
        ShowQuitDialog();
        return true;
    }
}
