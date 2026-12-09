using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Tronçon conçu dans l'éditeur, avec son sol, ses pièges et éventuellement un twist.</summary>
public sealed class CemeteryChunk : MonoBehaviour
{
    [SerializeField, Min(1f)] private float length = 32f;

    public float Length => length;

    public void AddAttacksTo(Queue<TentacleAttack> pendingAttacks)
    {
        TentacleAttack[] attacks = GetComponentsInChildren<TentacleAttack>();
        Array.Sort(attacks, (left, right) => left.transform.position.x.CompareTo(right.transform.position.x));
        foreach (TentacleAttack attack in attacks)
        {
            attack.ResetAttack();
            pendingAttacks.Enqueue(attack);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position, transform.position + Vector3.right * length);
        Gizmos.DrawLine(transform.position + Vector3.right * length,
            transform.position + Vector3.right * length + Vector3.up * 3f);
    }
}
