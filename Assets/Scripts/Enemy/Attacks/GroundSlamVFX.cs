using System.Collections;
using UnityEngine;

public class GroundSlamVFX : MonoBehaviour
{
    private static Sprite cachedCircleSprite;
    private static Sprite cachedSquareSprite;

    public static GameObject CreateTelegraph(Vector2 groundPoint, float radius)
    {
        GameObject root = new GameObject("GroundSlam_Telegraph");
        root.transform.position = new Vector3(groundPoint.x, groundPoint.y + 0.06f, 0f);

        SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
        sr.sprite = GetSquareSprite();
        sr.color = new Color(1f, 0.28f, 0.12f, 0.45f);
        sr.sortingOrder = 2;

        root.transform.localScale = new Vector3(radius * 2f, 0.22f, 1f);
        return root;
    }

    public static void SpawnImpact(Vector2 impactPoint, float radius)
    {
        GameObject vfxObj = new GameObject("GroundSlam_ImpactVFX");
        vfxObj.transform.position = new Vector3(impactPoint.x, impactPoint.y + 0.08f, 0f);

        GroundSlamVFX vfx = vfxObj.AddComponent<GroundSlamVFX>();
        vfx.Play(impactPoint, radius);
    }

    private void Play(Vector2 impactPoint, float radius)
    {
        StartCoroutine(ImpactRoutine(impactPoint, radius));
    }

    private IEnumerator ImpactRoutine(Vector2 impactPoint, float radius)
    {
        // Expanding shockwave ring
        GameObject waveObj = new GameObject("Shockwave");
        waveObj.transform.SetParent(transform, false);
        SpriteRenderer waveSr = waveObj.AddComponent<SpriteRenderer>();
        waveSr.sprite = GetRingSprite();
        waveSr.sortingOrder = 5;

        // Ground flash bar
        GameObject barObj = new GameObject("GroundFlash");
        barObj.transform.SetParent(transform, false);
        SpriteRenderer barSr = barObj.AddComponent<SpriteRenderer>();
        barSr.sprite = GetSquareSprite();
        barSr.sortingOrder = 4;

        // Pixel debris chunks
        const int debrisCount = 10;
        Transform[] debris = new Transform[debrisCount];
        Vector2[] velocities = new Vector2[debrisCount];
        SpriteRenderer[] debrisRenderers = new SpriteRenderer[debrisCount];

        for (int i = 0; i < debrisCount; i++)
        {
            GameObject chunk = new GameObject("Debris");
            chunk.transform.SetParent(transform, false);
            float spread = Mathf.Lerp(-radius * 0.6f, radius * 0.6f, i / (float)(debrisCount - 1));
            chunk.transform.localPosition = new Vector3(spread * 0.35f, 0.05f, 0f);
            float size = Random.Range(0.14f, 0.26f);
            chunk.transform.localScale = new Vector3(size, size, 1f);

            SpriteRenderer csr = chunk.AddComponent<SpriteRenderer>();
            csr.sprite = GetSquareSprite();
            csr.color = i % 2 == 0
                ? new Color(1f, 0.55f, 0.15f, 1f)
                : new Color(0.55f, 0.58f, 0.72f, 1f);
            csr.sortingOrder = 6;

            debris[i] = chunk.transform;
            debrisRenderers[i] = csr;
            velocities[i] = new Vector2(
                spread * Random.Range(1.8f, 3.0f),
                Random.Range(4.5f, 8.5f)
            );
        }

        // Subtle camera shake (only at normal speed so fast training isn't jittery)
        Camera mainCam = Time.timeScale <= 1.5f ? Camera.main : null;
        Vector3 camOriginalPos = mainCam != null ? mainCam.transform.position : Vector3.zero;

        float duration = 0.32f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float dt = Time.deltaTime;
            elapsed += dt;
            float t = Mathf.Clamp01(elapsed / duration);
            float easeOut = 1f - (1f - t) * (1f - t);

            // Shockwave expands smoothly to full slamRadius
            float currentWidth = Mathf.Lerp(0.4f, radius * 2.1f, easeOut);
            float currentHeight = Mathf.Lerp(0.35f, radius * 0.85f, easeOut);
            waveObj.transform.localScale = new Vector3(currentWidth, currentHeight, 1f);
            waveSr.color = new Color(1f, Mathf.Lerp(0.85f, 0.2f, t), 0.1f, 1f - t);

            // Ground flash bar
            barObj.transform.localScale = new Vector3(radius * 2f * easeOut, Mathf.Lerp(0.32f, 0.05f, t), 1f);
            barSr.color = new Color(1f, 0.9f, 0.35f, (1f - t) * 0.85f);

            // Update debris arcs
            for (int i = 0; i < debrisCount; i++)
            {
                velocities[i].y -= 24f * dt;
                debris[i].localPosition += (Vector3)(velocities[i] * dt);
                Color c = debrisRenderers[i].color;
                c.a = 1f - t;
                debrisRenderers[i].color = c;
            }

            if (mainCam != null && t < 0.5f)
            {
                float mag = 0.14f * (1f - t * 2f);
                mainCam.transform.position = camOriginalPos + new Vector3(
                    Random.Range(-mag, mag),
                    Random.Range(-mag, mag),
                    0f
                );
            }

            yield return null;
        }

        if (mainCam != null)
            mainCam.transform.position = camOriginalPos;

        Destroy(gameObject);
    }

    private static Sprite GetSquareSprite()
    {
        if (cachedSquareSprite != null)
            return cachedSquareSprite;

        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color[] pixels = new Color[16];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.Apply();

        cachedSquareSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        return cachedSquareSprite;
    }

    private static Sprite GetRingSprite()
    {
        if (cachedCircleSprite != null)
            return cachedCircleSprite;

        const int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - half) / half;
                float dy = (y + 0.5f - half) / half;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);

                // Crisp ring outline with soft inner glow
                if (dist <= 1f && dist >= 0.72f)
                    tex.SetPixel(x, y, Color.white);
                else if (dist < 0.72f)
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, 0.25f));
                else
                    tex.SetPixel(x, y, Color.clear);
            }
        }

        tex.Apply();
        cachedCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return cachedCircleSprite;
    }
}
