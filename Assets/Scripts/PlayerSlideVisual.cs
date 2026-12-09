using UnityEngine;

/// <summary>Anime le sprite du joueur et affiche les dimensions réelles de son collider.</summary>
[RequireComponent(typeof(PlayerController), typeof(BoxCollider2D), typeof(Rigidbody2D))]
public sealed class PlayerSlideVisual : MonoBehaviour
{
    [SerializeField] private SpriteRenderer capsule;
    [SerializeField] private LineRenderer hitboxOutline;
    [SerializeField] private bool showHitbox = true;
    [SerializeField, Min(0.01f)] private float transitionSeconds = 0.075f;
    [SerializeField, Min(1f)] private float slideWidthFactor = 1.15f;
    [SerializeField] private Color standingColor = new(0.27f, 0.93f, 1f);
    [SerializeField] private Color slidingColor = new(1f, 0.72f, 0.24f);

    private PlayerController player;
    private BoxCollider2D box;
    private Rigidbody2D body;
    private Vector3 standingScale;
    private Vector3 standingPosition;
    private float standingHeight;
    private float slideHeightFraction = 1f;
    private float blend;

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        box = GetComponent<BoxCollider2D>();
        body = GetComponent<Rigidbody2D>();
        standingHeight = box.size.y;
        standingScale = capsule.transform.localScale;
        standingPosition = capsule.transform.localPosition;
    }

    private void LateUpdate()
    {
        bool sliding = player.IsSliding;
        if (sliding) slideHeightFraction = box.size.y / standingHeight;
        blend = Mathf.MoveTowards(blend, sliding ? 1f : 0f, Time.deltaTime / transitionSeconds);
        float eased = Mathf.SmoothStep(0f, 1f, blend);

        Vector3 scale = standingScale;
        scale.x *= Mathf.Lerp(1f, slideWidthFactor, eased);
        scale.y *= Mathf.Lerp(1f, slideHeightFraction, eased);
        capsule.transform.localScale = scale;

        Vector3 position = standingPosition;
        position.y += capsule.sprite.bounds.min.y * (standingScale.y - scale.y);
        capsule.transform.localPosition = position;

        hitboxOutline.enabled = showHitbox && box.enabled && body.simulated;
        if (!hitboxOutline.enabled) return;

        Vector2 min = box.offset - box.size * 0.5f;
        Vector2 max = box.offset + box.size * 0.5f;
        hitboxOutline.SetPosition(0, new Vector3(min.x, min.y, 0f));
        hitboxOutline.SetPosition(1, new Vector3(min.x, max.y, 0f));
        hitboxOutline.SetPosition(2, new Vector3(max.x, max.y, 0f));
        hitboxOutline.SetPosition(3, new Vector3(max.x, min.y, 0f));
        Color color = sliding ? slidingColor : standingColor;
        hitboxOutline.startColor = color;
        hitboxOutline.endColor = color;
    }
}
