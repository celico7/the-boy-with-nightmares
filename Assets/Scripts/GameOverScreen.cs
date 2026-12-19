using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Affiche le résultat de la course et conserve le meilleur score sur cet appareil.</summary>
public sealed class GameOverScreen : MonoBehaviour
{
    private const string BestDistanceKey = "Nightmares.BestDistanceMeters";
    public static int BestDistanceMeters => PlayerPrefs.GetInt(BestDistanceKey, 0);

    [SerializeField] private TMP_Text distanceLabel;
    [SerializeField] private TMP_Text recordLabel;
    [SerializeField] private TMP_Text newRecordLabel;
    [SerializeField] private Button replayButton;

    public void Show(float distanceMeters)
    {
        int distance = Mathf.Max(0, Mathf.FloorToInt(distanceMeters));
        int best = BestDistanceMeters;
        bool newRecord = distance > best;
        if (newRecord)
        {
            best = distance;
            PlayerPrefs.SetInt(BestDistanceKey, best);
            PlayerPrefs.Save();
        }

        distanceLabel.text = $"{distance} m";
        recordLabel.text = $"{best} m";
        newRecordLabel.gameObject.SetActive(newRecord);
        gameObject.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(replayButton.gameObject);
    }

    public void Hide()
    {
        var eventSystem = EventSystem.current;
        if (eventSystem != null && eventSystem.currentSelectedGameObject == replayButton.gameObject)
            eventSystem.SetSelectedGameObject(null);

        gameObject.SetActive(false);
    }
}
