using UnityEngine;

/// <summary>Prolonge le fond placé dans la scène avec trois panneaux réutilisés.</summary>
public sealed class CemeteryBackdrop : MonoBehaviour
{
    [SerializeField] private SpriteRenderer template;
    [SerializeField] private Camera view;

    private readonly SpriteRenderer[] panels = new SpriteRenderer[3];
    private Vector3 origin;
    private float tileWidth;
    private int firstTile = -1;

    private void Start()
    {
        origin = template.transform.position;
        tileWidth = template.bounds.size.x;
        if (tileWidth <= 0f)
        {
            enabled = false;
            return;
        }

        for (int i = 0; i < panels.Length; i++)
        {
            panels[i] = Instantiate(template, origin, template.transform.rotation, template.transform.parent);
            panels[i].transform.SetParent(transform, true);
            panels[i].name = "Fond du cimetière";
        }
    }

    private void LateUpdate()
    {
        int nextFirst = Mathf.Max(1, Mathf.FloorToInt((view.transform.position.x - origin.x) / tileWidth));
        if (nextFirst == firstTile) return;

        firstTile = nextFirst;
        for (int i = 0; i < panels.Length; i++)
        {
            int tile = firstTile + i;
            panels[i].transform.position = origin + Vector3.right * (tile * tileWidth);
            panels[i].flipX = template.flipX ^ ((tile & 1) != 0);
        }
    }
}
