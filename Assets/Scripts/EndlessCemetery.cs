using System.Collections.Generic;
using UnityEngine;

/// <summary>Prolonge le cimetière avec des tronçons éditables tirés au hasard.</summary>
public sealed class EndlessCemetery : MonoBehaviour
{
    [SerializeField] private Transform start;
    [SerializeField] private BoxCollider2D continuousGround;
    [SerializeField] private CemeteryChunk[] standardChunks;
    [SerializeField] private CemeteryChunk[] hardChunks;
    [SerializeField] private CemeteryChunk twistChunk;
    [SerializeField, Min(30f)] private float lookAhead = 60f;
    [SerializeField, Min(25f)] private float keepBehind = 36f;

    [Header("Difficulté selon la distance parcourue")]
    [SerializeField, Min(0f)] private float hardFromMeters = 150f;
    [SerializeField, Min(0f)] private float hardPlateauMeters = 340f;
    [SerializeField, Range(0f, 1f)] private float maxHardChance = 0.7f;
    [SerializeField, Range(0f, 1f)] private float initialTwistChance = 0.27f;
    [SerializeField, Range(0f, 1f)] private float lateTwistChance = 0.62f;
    [SerializeField, Min(1f)] private float maxRunSpeedMultiplier = 1.45f;

    private readonly Queue<CemeteryChunk> activeChunks = new();
    private CemeteryChunk previousPrefab;
    private bool previousWasHard;
    private float nextStartX;
    private float startMeters;
    private float metersPerUnit;
    private float groundLeft;

    public float DifficultyAt(float worldX)
    {
        float distance = startMeters + (worldX - start.position.x) * metersPerUnit;
        return Mathf.InverseLerp(hardFromMeters, hardPlateauMeters, distance);
    }

    public float SpeedMultiplierAt(float worldX) => Mathf.Lerp(1f, maxRunSpeedMultiplier, DifficultyAt(worldX));

    public void FillAhead(float runnerX, Queue<TentacleAttack> pendingAttacks)
    {
        while (activeChunks.Count > 0)
        {
            CemeteryChunk oldest = activeChunks.Peek();
            float endX = oldest.transform.position.x + oldest.Length;
            if (endX >= runnerX - keepBehind) break;

            while (pendingAttacks.TryPeek(out TentacleAttack attack) &&
                   (attack == null || attack.transform.position.x < endX))
            {
                pendingAttacks.Dequeue();
            }

            Destroy(activeChunks.Dequeue().gameObject);
        }

        while (nextStartX < runnerX + lookAhead)
        {
            float difficulty = DifficultyAt(nextStartX);
            bool useTwist = twistChunk != null && Random.value < Mathf.Lerp(initialTwistChance, lateTwistChance, difficulty);
            bool useHard = !useTwist && hardChunks.Length > 0 && !previousWasHard && Random.value < difficulty * maxHardChance;
            CemeteryChunk prefab = useTwist ? twistChunk : PickChunk(useHard ? hardChunks : standardChunks);
            Vector3 position = new(nextStartX, start.position.y, start.position.z);
            nextStartX += prefab.Length;
            if (nextStartX >= runnerX - keepBehind)
            {
                CemeteryChunk chunk = Instantiate(prefab, position, Quaternion.identity, transform);
                chunk.name = prefab.name;
                activeChunks.Enqueue(chunk);
                chunk.AddAttacksTo(pendingAttacks);
            }
            previousPrefab = prefab;
            previousWasHard = useHard;
        }
        ExtendGround();
    }

    public void ResetCourse(float playerStartX)
    {
        while (activeChunks.Count > 0)
            Destroy(activeChunks.Dequeue().gameObject);
        nextStartX = start.position.x;
        if (continuousGround != null)
            groundLeft = continuousGround.offset.x - continuousGround.size.x * 0.5f;
        GameManager progress = GameManager.Instance;
        startMeters = progress != null ? progress.WorldXToMeters(nextStartX) : nextStartX - playerStartX;
        metersPerUnit = progress != null ? progress.WorldXToMeters(nextStartX + 1f) - startMeters : 1f;
        previousPrefab = null;
        previousWasHard = false;
    }

    private void ExtendGround()
    {
        if (continuousGround == null) return;

        float right = continuousGround.transform.InverseTransformPoint(new Vector3(nextStartX, 0f, 0f)).x;
        if (right <= continuousGround.offset.x + continuousGround.size.x * 0.5f) return;

        // Une seule surface continue évite les contacts latéraux aux raccords.
        right += Mathf.Abs(continuousGround.transform.InverseTransformVector(Vector3.right * 128f).x);
        continuousGround.offset = new Vector2((groundLeft + right) * 0.5f, continuousGround.offset.y);
        continuousGround.size = new Vector2(right - groundLeft, continuousGround.size.y);
    }

    private CemeteryChunk PickChunk(CemeteryChunk[] choices)
    {
        int previousIndex = System.Array.IndexOf(choices, previousPrefab);
        if (previousIndex < 0 || choices.Length == 1) return choices[Random.Range(0, choices.Length)];

        int index = Random.Range(0, choices.Length - 1);
        return choices[index >= previousIndex ? index + 1 : index];
    }
}
