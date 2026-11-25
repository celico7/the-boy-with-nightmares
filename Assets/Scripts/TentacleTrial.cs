using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>Parcours de test du cimetière et compteur d'attaques subies pour la tentative.</summary>
public sealed class TentacleTrial : MonoBehaviour
{
    [Serializable]
    private sealed class Attack
    {
        [Min(0f)] public float atMeters;
        [Tooltip("À cocher pour une attaque haute, à esquiver en glissant.")]
        public bool duck;

        [NonSerialized] public Bounds hitbox;
        [NonSerialized] public SpriteRenderer marker;
        [NonSerialized] public SpriteRenderer tentacle;
        [NonSerialized] public bool hit;
    }

    [SerializeField] private PlayerController player;
    [SerializeField] private BoxCollider2D ground;
    [SerializeField] private TMP_Text distanceLabel;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip warningClip;
    [SerializeField] private AudioClip hitClip;

    [Header("Parcours (attaques dans l'ordre de la course)")]
    [SerializeField, Min(1)] private int hitsToCapture = 3;
    [SerializeField, Min(1f)] private float cemeteryAtMeters = 30f;
    [SerializeField, Min(1f)] private float finishAtMeters = 78f;
    [SerializeField, Min(1f)] private float warningLead = 7f;
    [SerializeField, Min(0.25f)] private float jumpCueLead = 2.25f;
    [SerializeField, Min(0.25f)] private float slideCueLead = 1.75f;
    [SerializeField, Min(0.25f)] private float attackWidth = 0.75f;
    [SerializeField] private Attack[] attacks;

    private static readonly Color WarningColor = new(1f, 0.45f, 0.38f, 0.42f);
    private static readonly Color StrikeColor = new(0.84f, 0.19f, 0.25f);
    private static readonly Color LabelColor = new(1f, 0.95f, 0.88f);

    private RespawnManager respawn;
    private BoxCollider2D playerCollider;
    private TMP_Text statusLabel;
    private Texture2D markerTexture;
    private Sprite markerSprite;
    private Texture2D tentacleTexture;
    private Sprite tentacleSprite;
    private Transform pursuer;
    private float cemeteryX;
    private float finishX;
    private int nextAttack;
    private bool warningStarted;
    private bool strikeStarted;
    private bool finished;
    private float feedbackUntil;
    private string feedback;

    public int HitsTaken { get; private set; }

    private void Start()
    {
        respawn = RespawnManager.Instance;
        GameManager progress = GameManager.Instance;
        if (respawn == null || progress == null || player == null || ground == null ||
            distanceLabel == null || attacks == null || attacks.Length == 0)
        {
            Debug.LogError("TentacleTrial : références ou attaques manquantes.", this);
            enabled = false;
            return;
        }

        playerCollider = player.GetComponent<BoxCollider2D>();
        cemeteryX = progress.MetersToWorldX(cemeteryAtMeters);
        finishX = progress.MetersToWorldX(finishAtMeters);
        BuildVisuals();
        statusLabel = Instantiate(distanceLabel, distanceLabel.transform.parent);
        statusLabel.name = "Consigne du cimetière";
        statusLabel.transform.SetSiblingIndex(distanceLabel.transform.GetSiblingIndex() + 1);
        statusLabel.alignment = TextAlignmentOptions.Top;
        statusLabel.fontSize = 23;
        statusLabel.color = LabelColor;
        statusLabel.raycastTarget = false;
        RectTransform labelRect = statusLabel.rectTransform;
        labelRect.anchorMin = new Vector2(0f, 1f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.pivot = new Vector2(0.5f, 1f);
        labelRect.sizeDelta = new Vector2(-24f, 90f);
        labelRect.anchoredPosition = new Vector2(0f, -48f);

        float floor = ground.bounds.max.y;
        foreach (Attack attack in attacks)
        {
            // Le collider debout mesure 2 unités, celui en glissade 1 unité.
            float bottom = floor + (attack.duck ? 1.2f : 0f);
            float top = floor + (attack.duck ? 4.6f : 0.7f);
            float height = top - bottom;
            Vector2 center = new(progress.MetersToWorldX(attack.atMeters), (bottom + top) * 0.5f);
            Vector2 size = new(attackWidth, height);
            attack.hitbox = new Bounds(center, size);
            attack.marker = AddShape("Tentacule", center, size, WarningColor, 4);
            attack.tentacle = AddShape("Silhouette du tentacule", center, size, StrikeColor, 5);
            attack.tentacle.sprite = tentacleSprite;
            attack.tentacle.flipY = attack.duck;
        }

        respawn.OnPlayerRespawned += ResetTrial;
        ResetTrial();
    }

    private void OnDestroy()
    {
        if (respawn != null) respawn.OnPlayerRespawned -= ResetTrial;
        if (statusLabel != null) Destroy(statusLabel.gameObject);
        if (markerSprite != null) Destroy(markerSprite);
        if (markerTexture != null) Destroy(markerTexture);
        if (tentacleSprite != null) Destroy(tentacleSprite);
        if (tentacleTexture != null) Destroy(tentacleTexture);
    }

    private void Update()
    {
        if (finished && Keyboard.current?.rKey.wasPressedThisFrame == true)
            SceneManager.LoadScene(gameObject.scene.buildIndex);

        if (!finished && feedbackUntil > 0f && Time.unscaledTime >= feedbackUntil)
        {
            feedbackUntil = 0f;
            RefreshLabel();
        }
    }

    private void FixedUpdate()
    {
        if (finished || respawn.IsDead) return;

        Bounds runner = playerCollider.bounds;
        if (nextAttack < attacks.Length)
        {
            UpdateAttack(attacks[nextAttack], runner);
            return;
        }

        if (runner.center.x < finishX) return;

        finished = true;
        player.SetFrozen(true);
        statusLabel.text = $"Cimetière traversé · {HitsTaken}/{hitsToCapture} touches\nR pour rejouer";
    }

    private void LateUpdate()
    {
        Vector3 position = pursuer.position;
        bool inCemetery = player.transform.position.x >= cemeteryX;
        pursuer.gameObject.SetActive(inCemetery);
        if (!inCemetery) return;

        float proximity = (float)HitsTaken / hitsToCapture;
        position.x = player.transform.position.x - Mathf.Lerp(7f, 0.6f, proximity);
        pursuer.position = position;
    }

    private void UpdateAttack(Attack attack, Bounds runner)
    {
        float distance = attack.hitbox.min.x - runner.max.x;
        if (distance > warningLead) return;

        if (!warningStarted)
        {
            warningStarted = true;
            attack.marker.enabled = true;
            attack.marker.color = WarningColor;
            if (warningClip != null && audioSource != null) audioSource.PlayOneShot(warningClip);
            RefreshLabel();
        }

        if (!strikeStarted && distance <= (attack.duck ? slideCueLead : jumpCueLead))
        {
            strikeStarted = true;
            attack.tentacle.enabled = true;
            RefreshLabel();
        }

        if (strikeStarted && !attack.hit && attack.hitbox.Intersects(runner))
        {
            attack.hit = true;
            HitsTaken++;
            if (hitClip != null && audioSource != null) audioSource.PlayOneShot(hitClip);
            bool captured = HitsTaken >= hitsToCapture;
            ShowFeedback(captured ? "Rattrapé par la créature" : "Touché · la créature se rapproche");
            if (captured) respawn.Kill();
            else TwistManager.Instance?.SlowMotion(0.45f, 0.78f);
        }

        if (runner.min.x <= attack.hitbox.max.x) return;

        attack.marker.enabled = false;
        attack.tentacle.enabled = false;
        nextAttack++;
        warningStarted = false;
        strikeStarted = false;
        if (!attack.hit) ShowFeedback("Esquive réussie");
    }

    private void ResetTrial()
    {
        HitsTaken = 0;
        nextAttack = 0;
        warningStarted = false;
        strikeStarted = false;
        finished = false;
        feedbackUntil = 0f;
        foreach (Attack attack in attacks)
        {
            attack.hit = false;
            attack.marker.enabled = false;
            attack.tentacle.enabled = false;
        }
        RefreshLabel();
    }

    private void ShowFeedback(string message)
    {
        feedback = message;
        feedbackUntil = Time.unscaledTime + 1.3f;
        RefreshLabel();
    }

    private void RefreshLabel()
    {
        string hint = nextAttack == 0 && !warningStarted && HitsTaken == 0
            ? "Atteins la sortie · ↑ Sauter · ↓ Glisser"
            : $"Touches {HitsTaken}/{hitsToCapture}";

        if (warningStarted && !attacks[nextAttack].hit)
        {
            if (strikeStarted)
                hint += attacks[nextAttack].duck ? "\n↓ Glisse !" : "\n↑ Saute !";
            else
                hint += attacks[nextAttack].duck ? "\nTentacule haut" : "\nTentacule bas";
        }
        else if (feedbackUntil > 0f)
            hint += $"\n{feedback}";

        statusLabel.text = hint;
    }

    private void BuildVisuals()
    {
        markerTexture = new Texture2D(1, 1);
        markerTexture.SetPixel(0, 0, Color.white);
        markerTexture.Apply();
        markerSprite = Sprite.Create(markerTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        tentacleSprite = CreateTentacleSprite();

        float floor = ground.bounds.max.y;
        float startX = player.transform.position.x - 18f;
        AddShape("Terrain du champ", new Vector2((startX + cemeteryX) * 0.5f, floor - 5f),
            new Vector2(cemeteryX - startX, 10f), new Color(0.33f, 0.41f, 0.26f), -10);
        AddShape("Terrain du cimetière", new Vector2((cemeteryX + finishX + 14f) * 0.5f, floor - 5f),
            new Vector2(finishX + 14f - cemeteryX, 10f), new Color(0.16f, 0.22f, 0.27f), -10);

        Color stone = new(0.29f, 0.36f, 0.42f);
        for (float x = cemeteryX + 1f; x < finishX - 2f; x += 4.5f)
        {
            AddShape("Stèle", new Vector2(x, floor + 0.42f), new Vector2(0.64f, 0.9f), stone, -8);
            AddShape("Sommet de stèle", new Vector2(x, floor + 0.94f), new Vector2(0.38f, 0.18f), stone, -8);
        }

        Color gate = new(0.9f, 0.76f, 0.49f);
        AddShape("Montant de la sortie", new Vector2(finishX - 0.8f, floor + 1.5f), new Vector2(0.18f, 3f), gate, -4);
        AddShape("Montant de la sortie", new Vector2(finishX + 0.8f, floor + 1.5f), new Vector2(0.18f, 3f), gate, -4);
        AddShape("Linteau de la sortie", new Vector2(finishX, floor + 3f), new Vector2(1.78f, 0.18f), gate, -4);

        pursuer = new GameObject("Ombre de la créature").transform;
        pursuer.SetParent(transform);
        pursuer.position = Vector3.zero;
        Color shadow = new(0.09f, 0.12f, 0.18f);
        SpriteRenderer silhouette = AddShape("Ombre", new Vector2(0f, floor + 1.05f), new Vector2(1.65f, 2.1f), shadow, -2);
        silhouette.sprite = tentacleSprite;
        silhouette.transform.SetParent(pursuer);
        Color eye = new(1f, 0.79f, 0.44f);
        AddShape("Œil gauche", new Vector2(0.3f, floor + 1.38f), new Vector2(0.11f, 0.08f), eye, -1).transform.SetParent(pursuer);
        AddShape("Œil droit", new Vector2(0.52f, floor + 1.38f), new Vector2(0.11f, 0.08f), eye, -1).transform.SetParent(pursuer);
        pursuer.gameObject.SetActive(false);
    }

    private Sprite CreateTentacleSprite()
    {
        const int size = 32;
        tentacleTexture = new Texture2D(size, size) { filterMode = FilterMode.Point };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            float height = y / (size - 1f);
            float center = 15.5f + 6f * Mathf.Sin(height * 5f);
            float radius = Mathf.Lerp(14f, 0.65f, height);
            for (int x = 0; x < size; x++)
            {
                if (Mathf.Abs(x - center) <= radius)
                    pixels[y * size + x] = Color.white;
            }
        }
        tentacleTexture.SetPixels32(pixels);
        tentacleTexture.Apply();
        return Sprite.Create(tentacleTexture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private SpriteRenderer AddShape(string shapeName, Vector2 position, Vector2 scale, Color color, int sortingOrder)
    {
        var shape = new GameObject(shapeName);
        shape.transform.SetParent(transform);
        shape.transform.position = position;
        shape.transform.localScale = new Vector3(scale.x, scale.y, 1f);
        var renderer = shape.AddComponent<SpriteRenderer>();
        renderer.sprite = markerSprite;
        renderer.color = color;
        renderer.sortingOrder = sortingOrder;
        return renderer;
    }
}
