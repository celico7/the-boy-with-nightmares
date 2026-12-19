using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Fige la physique et l'horloge des effets tout en gardant le bouton accessible.</summary>
[DefaultExecutionOrder(-100)]
public sealed class RunPause : MonoBehaviour
{
    [SerializeField] private TMP_Text buttonLabel;

    private static float pausedAt;
    private static float totalPaused;
    private float savedScale;
    private bool savedAudioPause;

    public static bool IsPaused { get; private set; }
    public static float UnscaledDeltaTime => IsPaused ? 0f : Time.unscaledDeltaTime;
    public static float UnscaledTime => (IsPaused ? pausedAt : Time.unscaledTime) - totalPaused;

    private void Update()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) Toggle();
    }

    public void Toggle()
    {
        var respawn = RespawnManager.Instance;
        if (respawn != null && respawn.IsAwaitingReplay) return;

        if (IsPaused)
        {
            Resume();
        }
        else
        {
            pausedAt = Time.unscaledTime;
            savedScale = Time.timeScale;
            savedAudioPause = AudioListener.pause;
            IsPaused = true;
            Time.timeScale = 0f;
            AudioListener.pause = true;
        }

        if (buttonLabel != null) buttonLabel.text = IsPaused ? "Reprendre" : "Pause";
    }

    private void Resume()
    {
        totalPaused += Time.unscaledTime - pausedAt;
        IsPaused = false;
        Time.timeScale = savedScale;
        AudioListener.pause = savedAudioPause;
    }

    private void OnDestroy()
    {
        if (IsPaused) Resume();
        totalPaused = 0f;
    }

    public static IEnumerator Wait(float seconds)
    {
        float end = UnscaledTime + seconds;
        while (IsPaused || UnscaledTime < end) yield return null;
    }
}
