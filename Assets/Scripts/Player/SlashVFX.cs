using System.Collections;
using UnityEngine;

public class SlashVFX : MonoBehaviour
{
    private const int SlashFrameCount = 8;
    private static Sprite[] cachedSlashFrames;
    private static Sprite cachedPixelSprite;

    public static void Spawn(Vector2 position, Vector2 aimDirection, float range = 1.2f)
    {
        GameObject obj = new GameObject("PlayerSlashVFX");
        obj.transform.position = new Vector3(position.x, position.y, 0f);

        SlashVFX vfx = obj.AddComponent<SlashVFX>();
        vfx.PlaySlash(aimDirection, range);
    }

    public static void SpawnHitSparks(Vector2 position)
    {
        GameObject obj = new GameObject("SlashHitSparks");
        obj.transform.position = new Vector3(position.x, position.y, 0f);

        SlashVFX vfx = obj.AddComponent<SlashVFX>();
        vfx.PlaySparks();
    }

    private void PlaySlash(Vector2 aimDirection, float range)
    {
        StartCoroutine(SlashRoutine(aimDirection, range));
    }

    private void PlaySparks()
    {
        StartCoroutine(SparksRoutine());
    }

    private IEnumerator SlashRoutine(Vector2 aimDirection, float range)
    {
        Sprite[] frames = GetSlashFrames();

        SpriteRenderer sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 5;

        if (aimDirection.sqrMagnitude < 0.0001f)
            aimDirection = Vector2.right;
        else
            aimDirection.Normalize();

        float baseAngle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
        float flipY = aimDirection.x >= 0f ? 1f : -1f;
        float scale = Mathf.Max(1.6f, range * 2.15f);

        // Keep the arc fixed at the exact mouse aim direction (no up/down swinging)
        transform.rotation = Quaternion.Euler(0f, 0f, baseAngle);
        transform.localScale = new Vector3(scale, scale * flipY, 1f);

        float duration = 0.16f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float t = Mathf.Clamp01(elapsed / duration);
            int frameIdx = Mathf.Clamp(Mathf.FloorToInt(t * SlashFrameCount), 0, SlashFrameCount - 1);
            sr.sprite = frames[frameIdx];

            // Warm bright white-gold tint fading cleanly at the end
            float overallFade = t > 0.7f ? Mathf.InverseLerp(1f, 0.7f, t) : 1f;
            sr.color = new Color(1f, 0.96f, 0.82f, overallFade);

            elapsed += Time.deltaTime;
            yield return null;
        }

        Destroy(gameObject);
    }

    private IEnumerator SparksRoutine()
    {
        const int count = 6;
        Transform[] sparks = new Transform[count];
        Vector2[] velocities = new Vector2[count];
        SpriteRenderer[] renderers = new SpriteRenderer[count];

        for (int i = 0; i < count; i++)
        {
            GameObject p = new GameObject("Spark");
            p.transform.SetParent(transform, false);
            float size = Random.Range(0.08f, 0.15f);
            p.transform.localScale = new Vector3(size, size, 1f);

            SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
            sr.sprite = GetPixelSprite();
            sr.color = i % 2 == 0
                ? new Color(1f, 0.95f, 0.6f, 1f)
                : new Color(1f, 0.55f, 0.25f, 1f);
            sr.sortingOrder = 6;

            float angle = Random.Range(0f, Mathf.PI * 2f);
            float speed = Random.Range(3f, 6.5f);
            velocities[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
            sparks[i] = p.transform;
            renderers[i] = sr;
        }

        float duration = 0.18f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float dt = Time.deltaTime;
            elapsed += dt;
            float t = Mathf.Clamp01(elapsed / duration);

            for (int i = 0; i < count; i++)
            {
                sparks[i].localPosition += (Vector3)(velocities[i] * dt);
                velocities[i] *= 0.9f;
                Color c = renderers[i].color;
                c.a = 1f - t;
                renderers[i].color = c;
            }

            yield return null;
        }

        Destroy(gameObject);
    }

    private static Sprite[] GetSlashFrames()
    {
        if (cachedSlashFrames != null && cachedSlashFrames.Length == SlashFrameCount)
            return cachedSlashFrames;

        cachedSlashFrames = new Sprite[SlashFrameCount];

        // Sleek forward-reaching crescent (not a tall shield):
        // narrow top-to-bottom tip span, long forward reach along +X
        const int size = 32;
        const float half = size * 0.5f;
        const float halfSpanY = 8.5f;
        const float tipX = 10f;
        const float outerBulgeX = 15.5f;
        const float innerBulgeX = 10.5f;

        for (int f = 0; f < SlashFrameCount; f++)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;

            // Sweep head travels along the arc from top tip (u=0) to bottom tip (u=1)
            float progress = (f + 0.5f) / SlashFrameCount;
            float headU = Mathf.Lerp(0.15f, 1.35f, progress);
            float tailU = headU - 0.65f;

            for (int y = 0; y < size; y++)
            {
                float ny = ((y + 0.5f) - half) / halfSpanY; // -1 (bottom) to +1 (top)
                bool withinY = Mathf.Abs(ny) <= 1f;
                float u = 0.5f * (1f - ny); // 0 at top tip -> 1 at bottom tip

                float arch = withinY ? Mathf.Sqrt(1f - ny * ny) : 0f;
                float outerX = tipX + outerBulgeX * arch;
                float innerX = tipX + innerBulgeX * arch;

                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f;
                    if (withinY && px >= innerX && px <= outerX && u <= headU && u >= tailU)
                    {
                        float width = Mathf.Max(0.01f, outerX - innerX);
                        float edgeFactor = Mathf.Clamp01((px - innerX) / width);

                        // Brightest right at the sweeping slash head, trailing off behind it
                        float sweepFactor = Mathf.InverseLerp(tailU, headU, u);
                        float highlight = Mathf.Clamp01(0.35f + 0.65f * sweepFactor);
                        float alpha = Mathf.Clamp01(sweepFactor * (0.5f + 0.5f * edgeFactor));

                        tex.SetPixel(x, y, new Color(1f, 0.95f + 0.05f * highlight, 0.78f + 0.22f * highlight, alpha));
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }

            tex.Apply();
            cachedSlashFrames[f] = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.35f, 0.5f), size);
        }

        return cachedSlashFrames;
    }

    private static Sprite GetPixelSprite()
    {
        if (cachedPixelSprite != null)
            return cachedPixelSprite;

        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        tex.Apply();

        cachedPixelSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
        return cachedPixelSprite;
    }
}
