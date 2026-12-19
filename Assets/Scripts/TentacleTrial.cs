using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Enchaîne le tutoriel et les attaques placées dans la scène.</summary>
public sealed class TentacleTrial : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [SerializeField] private Transform barrel;
    [SerializeField] private Transform barrier;
    [SerializeField] private bool showOpeningInstructions = true;
    [SerializeField] private Transform cemeteryEntry;
    [SerializeField] private Transform exit;
    [SerializeField] private Transform pursuer;
    [SerializeField] private TMP_Text instructions;
    [SerializeField] private Image[] hearts;
    [SerializeField] private Sprite fullHeart;
    [SerializeField] private Sprite emptyHeart;
    [SerializeField] private TentacleAttack[] attacks;
    [SerializeField] private EndlessCemetery endlessCemetery;

    [Header("Sons")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip warningClip;
    [SerializeField] private AudioClip hitClip;

    private RespawnManager respawn;
    private BoxCollider2D playerCollider;
    private readonly Queue<TentacleAttack> pendingAttacks = new();
    private bool inCemetery;
    private bool finished;
    private float feedbackUntil;
    private string feedback;

    public int HitsTaken { get; private set; }

    private void Start()
    {
        respawn = RespawnManager.Instance;
        playerCollider = player.GetComponent<BoxCollider2D>();
        respawn.OnPlayerRespawned += ResetTrial;
        ResetTrial();
    }

    private void OnDestroy()
    {
        if (respawn != null) respawn.OnPlayerRespawned -= ResetTrial;
    }

    private void Update()
    {
        if (!RunPause.IsPaused && finished && Keyboard.current?.rKey.wasPressedThisFrame == true)
            SceneManager.LoadScene(gameObject.scene.buildIndex);
    }

    private void FixedUpdate()
    {
        if (finished || respawn.IsDead) return;

        Bounds runner = playerCollider.bounds;
        float runnerX = runner.center.x;
        if (!inCemetery && runnerX >= cemeteryEntry.position.x)
        {
            inCemetery = true;
            pursuer.gameObject.SetActive(true);
            RefreshHearts();
            SetFeedback("Cimetière");
        }

        if (inCemetery)
        {
            if (endlessCemetery != null)
            {
                player.RunSpeedMultiplier = endlessCemetery.SpeedMultiplierAt(runnerX);
                endlessCemetery.FillAhead(runnerX, pendingAttacks);
            }
            while (pendingAttacks.TryPeek(out TentacleAttack retired) && retired == null)
                pendingAttacks.Dequeue();
            if (pendingAttacks.TryPeek(out TentacleAttack attack)) ProcessAttack(attack, runner);
        }

        if (respawn.IsDead) return;

        if (endlessCemetery == null && runnerX >= exit.position.x && pendingAttacks.Count == 0)
        {
            finished = true;
            player.SetFrozen(true);
            instructions.text = "Cimetière traversé\nR pour rejouer";
            return;
        }

        RefreshInstructions(runnerX);
    }

    private void LateUpdate()
    {
        if (!inCemetery || RunPause.IsPaused) return;

        Vector3 position = pursuer.position;
        float difficulty = endlessCemetery != null ? endlessCemetery.DifficultyAt(player.transform.position.x) : 0f;
        float chaseDistance = Mathf.Lerp(7f, 4.5f, difficulty);
        position.x = player.transform.position.x - Mathf.Lerp(chaseDistance, 0.6f, (float)HitsTaken / hearts.Length);
        pursuer.position = position;
    }

    private void ProcessAttack(TentacleAttack attack, Bounds runner)
    {
        if (attack.Advance(runner, player.RunSpeedMultiplier, out bool warningStarted, out bool hit))
        {
            pendingAttacks.Dequeue();
            if (!attack.WasHit) SetFeedback("Esquive réussie");
        }

        if (warningStarted && warningClip != null && audioSource != null)
            audioSource.PlayOneShot(warningClip);

        if (!hit) return;

        HitsTaken++;
        RefreshHearts();
        if (hitClip != null && audioSource != null) audioSource.PlayOneShot(hitClip);

        if (HitsTaken >= hearts.Length)
        {
            instructions.text = "Rattrapé par le Kraken";
            respawn.Capture();
        }
        else
        {
            SetFeedback("Touché · le Kraken se rapproche");
        }
    }

    private void ResetTrial()
    {
        HitsTaken = 0;
        pendingAttacks.Clear();
        if (endlessCemetery != null) endlessCemetery.ResetCourse(player.transform.position.x);
        inCemetery = false;
        finished = false;
        feedbackUntil = 0f;
        pursuer.gameObject.SetActive(false);
        foreach (TentacleAttack attack in attacks)
        {
            attack.ResetAttack();
            pendingAttacks.Enqueue(attack);
        }
        RefreshHearts();
        RefreshInstructions(player.transform.position.x);
    }

    private void RefreshHearts()
    {
        for (int i = 0; i < hearts.Length; i++)
        {
            hearts[i].sprite = i < hearts.Length - HitsTaken ? fullHeart : emptyHeart;
            hearts[i].enabled = inCemetery;
        }
    }

    private void SetFeedback(string message)
    {
        feedback = message;
        feedbackUntil = RunPause.UnscaledTime + 1.3f;
    }

    private void RefreshInstructions(float runnerX)
    {
        string message;
        if (!inCemetery)
        {
            if (showOpeningInstructions && runnerX <= barrel.position.x + 1f)
                message = "Flèche haut · saute par-dessus le tonneau";
            else if (showOpeningInstructions && runnerX <= barrier.position.x + 1f)
                message = "Flèche bas · glisse sous la barrière";
            else
                message = "";
        }
        else
        {
            string cue = TwistManager.Instance?.GameplayCue ?? "";
            message = pendingAttacks.TryPeek(out TentacleAttack current) && current.IsWarning && !current.WasHit
                ? current.InstructionFor(player.AreVerticalControlsInverted)
                : (cue.Length > 0 ? cue : RunPause.UnscaledTime < feedbackUntil ? feedback : "");
        }

        if (instructions.text != message) instructions.text = message;
    }
}
