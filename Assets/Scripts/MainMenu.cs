using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Présente le record et les commandes avant de libérer le joueur.</summary>
public sealed class MainMenu : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [SerializeField] private GameObject runHud;
    [SerializeField] private GameObject pauseButton;
    [SerializeField] private GameObject home;
    [SerializeField] private GameObject guide;
    [SerializeField] private TMP_Text recordLabel;
    [SerializeField] private Button playButton;
    [SerializeField] private Button backButton;

    private bool started;

    private void Start()
    {
        player.SetFrozen(true);
        runHud.SetActive(false);
        pauseButton.SetActive(false);
        FitLayout();
        ShowHome();
    }

    private void OnRectTransformDimensionsChange() => FitLayout();

    private void FitLayout()
    {
        if (home == null || guide == null) return;

        Rect bounds = ((RectTransform)transform).rect;
        float scale = Mathf.Min(1f, bounds.width / 640f, bounds.height / 360f);
        home.transform.localScale = Vector3.one * scale;
        guide.transform.localScale = Vector3.one * scale;
    }

    public void ShowHome()
    {
        if (started) return;

        guide.SetActive(false);
        home.SetActive(true);
        recordLabel.text = $"{GameOverScreen.BestDistanceMeters} m";
        EventSystem.current?.SetSelectedGameObject(playButton.gameObject);
    }

    public void ShowGuide()
    {
        if (started) return;

        home.SetActive(false);
        guide.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(backButton.gameObject);
    }

    public void Play()
    {
        if (started) return;

        started = true;
        EventSystem.current?.SetSelectedGameObject(null);
        gameObject.SetActive(false);
        runHud.SetActive(true);
        pauseButton.SetActive(true);
        player.SetFrozen(false);
    }
}
