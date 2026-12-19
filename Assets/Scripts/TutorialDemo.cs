using UnityEngine;

/// <summary>Fait défiler un obstacle et illustre la touche correspondante en boucle.</summary>
public sealed class TutorialDemo : MonoBehaviour
{
    [SerializeField] private RectTransform capsule;
    [SerializeField] private RectTransform obstacle;
    [SerializeField] private bool showSlide;

    private const float TravelTime = 2.05f;
    private const float LoopTime = 2.7f;
    private float startedAt;
    private Vector2 capsuleOrigin;
    private Vector2 obstacleOrigin;

    private void Awake()
    {
        capsuleOrigin = capsule.anchoredPosition;
        obstacleOrigin = obstacle.anchoredPosition;
    }

    private void OnEnable() => startedAt = Time.unscaledTime;

    private void Update()
    {
        float phase = Mathf.Repeat(Time.unscaledTime - startedAt, LoopTime);
        float travel = Mathf.Clamp01(phase / TravelTime);
        Vector2 obstaclePosition = obstacleOrigin;
        obstaclePosition.x = Mathf.Lerp(132f, -144f, travel);
        obstacle.anchoredPosition = obstaclePosition;

        Vector2 capsulePosition = capsuleOrigin;
        Vector3 scale = Vector3.one;
        if (showSlide)
        {
            float down = Mathf.InverseLerp(1.02f, 1.16f, phase);
            float up = Mathf.InverseLerp(1.46f, 1.59f, phase);
            float crouch = Mathf.SmoothStep(0f, 1f, down - up);
            scale = new Vector3(1f + .15f * crouch, 1f - .5f * crouch, 1f);
        }
        else
        {
            float jump = Mathf.InverseLerp(.93f, 1.61f, phase);
            capsulePosition.y += 32f * 4f * jump * (1f - jump);
        }

        capsule.localScale = scale;
        capsule.anchoredPosition = capsulePosition;
    }
}
