using UnityEngine;
using UnityEngine.UI;

/// <summary>Affiche le monde en résolution réduite sous le HUD pendant le twist.</summary>
public sealed class VisionBlur : MonoBehaviour
{
    [SerializeField] private Camera view;
    [SerializeField] private RawImage screen;
    [SerializeField, Range(2, 8)] private int reduction = 5;

    private RenderTexture image;
    private RenderTexture originalTarget;

    public void Show(bool visible)
    {
        if (screen.enabled == visible) return;

        if (!visible)
        {
            screen.enabled = false;
            view.targetTexture = originalTarget;
            return;
        }

        originalTarget = view.targetTexture;
        int width = Mathf.Max(1, view.pixelWidth / reduction);
        int height = Mathf.Max(1, view.pixelHeight / reduction);
        if (image == null || image.width != width || image.height != height)
        {
            ReleaseImage();
            image = new RenderTexture(width, height, 24)
            {
                name = "Vision brouillée",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
        }

        screen.texture = image;
        view.targetTexture = image;
        screen.enabled = true;
    }

    private void OnDestroy()
    {
        if (view != null && view.targetTexture == image) view.targetTexture = originalTarget;
        ReleaseImage();
    }

    private void ReleaseImage()
    {
        if (image == null) return;
        image.Release();
        Destroy(image);
    }
}
