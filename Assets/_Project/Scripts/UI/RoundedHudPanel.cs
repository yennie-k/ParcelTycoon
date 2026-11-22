using UnityEngine;
using UnityEngine.UI;

// HUD background only; does not read or change gameplay state.
[DisallowMultipleComponent]
[RequireComponent(typeof(Image))]
public sealed class RoundedHudPanel : MonoBehaviour
{
    private Image panel;
    private Texture2D texture;
    private Sprite sprite;

    private void OnEnable()
    {
        panel = GetComponent<Image>();
        if (sprite != null || panel.sprite != null) return;
        const int size = 64;
        const float radius = 16f;
        texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "HUD Rounded Background";
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = Mathf.Max(radius - (x + 0.5f), (x + 0.5f) - (size - radius));
            float dy = Mathf.Max(radius - (y + 0.5f), (y + 0.5f) - (size - radius));
            float distance = Mathf.Sqrt(Mathf.Max(0f, dx) * Mathf.Max(0f, dx) + Mathf.Max(0f, dy) * Mathf.Max(0f, dy));
            texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(radius - distance + 0.5f)));
        }
        texture.Apply(false, true);
        sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
            100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        panel.sprite = sprite;
        panel.type = Image.Type.Sliced;
    }

    private void OnDestroy()
    {
        if (panel != null && panel.sprite == sprite) panel.sprite = null;
        if (sprite != null) Destroy(sprite);
        if (texture != null) Destroy(texture);
    }
}
