using UnityEngine;

public class DashTelegraphVFX : MonoBehaviour
{
    private static Sprite cachedLineSprite;
    private static Sprite cachedArrowSprite;

    private SpriteRenderer lineRenderer;
    private SpriteRenderer arrowRenderer;
    private Transform lineTransform;
    private Transform arrowTransform;

    public static DashTelegraphVFX Create(Vector2 origin, Vector2 direction, float length)
    {
        GameObject root = new GameObject("Dash_Telegraph");
        DashTelegraphVFX vfx = root.AddComponent<DashTelegraphVFX>();
        vfx.Initialize(origin, direction, length);
        return vfx;
    }

    private void Initialize(Vector2 origin, Vector2 direction, float length)
    {
        GameObject lineObj = new GameObject("DashLine");
        lineObj.transform.SetParent(transform, false);
        lineTransform = lineObj.transform;
        lineRenderer = lineObj.AddComponent<SpriteRenderer>();
        lineRenderer.sprite = GetLineSprite();
        lineRenderer.sortingOrder = 4;

        GameObject arrowObj = new GameObject("DashArrow");
        arrowObj.transform.SetParent(transform, false);
        arrowTransform = arrowObj.transform;
        arrowRenderer = arrowObj.AddComponent<SpriteRenderer>();
        arrowRenderer.sprite = GetArrowSprite();
        arrowRenderer.sortingOrder = 5;

        UpdatePose(origin, direction, length, 0f);
    }

    public void UpdatePose(Vector2 origin, Vector2 direction, float length, float progress)
    {
        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector2.right;
        else
            direction.Normalize();

        float clampedLength = Mathf.Max(0.8f, length);
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        transform.position = new Vector3(origin.x, origin.y, 0f);
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        float pulse = 0.5f + 0.5f * Mathf.Sin(progress * Mathf.PI * 6f);
        float lineThickness = Mathf.Lerp(0.10f, 0.20f, pulse);

        lineTransform.localPosition = new Vector3(clampedLength * 0.5f, 0f, 0f);
        lineTransform.localScale = new Vector3(clampedLength, lineThickness, 1f);

        float arrowSize = Mathf.Lerp(0.45f, 0.65f, pulse);
        arrowTransform.localPosition = new Vector3(clampedLength, 0f, 0f);
        arrowTransform.localScale = new Vector3(arrowSize, arrowSize, 1f);

        Color lineColor = Color.Lerp(
            new Color(1f, 0.22f, 0.12f, 0.55f),
            new Color(1f, 0.85f, 0.25f, 0.90f),
            pulse
        );
        lineRenderer.color = lineColor;
        arrowRenderer.color = new Color(1f, Mathf.Lerp(0.45f, 0.95f, pulse), 0.15f, 0.95f);
    }

    private static Sprite GetLineSprite()
    {
        if (cachedLineSprite != null)
            return cachedLineSprite;

        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color[] pixels = new Color[16];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.Apply();

        cachedLineSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        return cachedLineSprite;
    }

    private static Sprite GetArrowSprite()
    {
        if (cachedArrowSprite != null)
            return cachedArrowSprite;

        const int size = 16;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        // Right-pointing pixel-art arrowhead
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dy = Mathf.Abs((y + 0.5f) - size * 0.5f);
                float maxDy = (size - 1 - x) * 0.55f;
                bool inside = x >= 2 && dy <= maxDy;
                tex.SetPixel(x, y, inside ? Color.white : Color.clear);
            }
        }

        tex.Apply();
        cachedArrowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return cachedArrowSprite;
    }
}
