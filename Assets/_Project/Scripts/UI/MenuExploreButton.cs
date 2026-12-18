using UnityEngine;
using UnityEngine.UI;

/// <summary>Tombol "Jelajah" di main menu: membuka layar isi seperti web.</summary>
[RequireComponent(typeof(Button))]
public class MenuExploreButton : MonoBehaviour
{
    private void OnEnable() => GetComponent<Button>().onClick.AddListener(Open);
    private void OnDisable() => GetComponent<Button>().onClick.RemoveListener(Open);

    private void Open()
    {
        if (NavigationManager.Instance != null) NavigationManager.Instance.Push(SceneNames.EXPLORE);
    }
}
