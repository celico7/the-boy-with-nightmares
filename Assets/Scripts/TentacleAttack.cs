using UnityEngine;

/// <summary>Déclenche une seule touche sur la zone dessinée dans le prefab.</summary>
[RequireComponent(typeof(BoxCollider2D))]
public sealed class TentacleAttack : MonoBehaviour
{
    [SerializeField] private GameObject warning;
    [SerializeField] private GameObject strike;
    [SerializeField] private bool slideToDodge;
    [SerializeField, Min(0.1f)] private float warningLead = 7f;
    [SerializeField, Min(0.1f)] private float strikeLead = 2.25f;

    private BoxCollider2D hitbox;
    private bool striking;
    public bool IsWarning { get; private set; }
    public bool WasHit { get; private set; }

    public string InstructionFor(bool inverted)
    {
        if (!striking) return slideToDodge ? "Tentacule haut" : "Tentacule bas";

        string key = slideToDodge ^ inverted ? "Flèche bas" : "Flèche haut";
        return key + (slideToDodge ? " · glisse !" : " · saute !");
    }

    private void Awake() => hitbox = GetComponent<BoxCollider2D>();

    public bool Advance(Bounds runner, float speedMultiplier, out bool warningStarted, out bool hit)
    {
        warningStarted = false;
        hit = false;
        if (hitbox == null) return true;

        Bounds area = hitbox.bounds;
        float distance = area.min.x - runner.max.x;
        if (distance > warningLead * speedMultiplier) return false;

        if (!IsWarning)
        {
            IsWarning = true;
            warningStarted = true;
            warning.SetActive(true);
        }

        if (!striking && distance <= strikeLead * speedMultiplier)
        {
            striking = true;
            strike.SetActive(true);
        }

        if (striking && !WasHit && area.Intersects(runner))
        {
            WasHit = true;
            hit = true;
        }

        if (runner.min.x <= area.max.x) return false;

        warning.SetActive(false);
        strike.SetActive(false);
        IsWarning = false;
        return true;
    }

    public void ResetAttack()
    {
        striking = false;
        IsWarning = false;
        WasHit = false;
        warning.SetActive(false);
        strike.SetActive(false);
    }
}
