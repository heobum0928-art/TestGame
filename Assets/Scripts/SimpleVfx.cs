using System.Collections.Generic;
using UnityEngine;

public class SimpleVfx : MonoBehaviour
{
    private struct ParticleState
    {
        public Transform transform;
        public SpriteRenderer renderer;
        public Vector3 velocity;
        public float lifetime;
        public float age;
        public float rotationSpeed;
        public Vector3 startScale;
        public Vector3 endScale;
        public Color startColor;
        public Color endColor;
    }

    private static Sprite pixelSprite;

    private readonly List<ParticleState> particles = new List<ParticleState>();
    private float effectLifetime;

    public static void SpawnHitBurst(Vector3 position, Color color)
    {
        CreateBurst(position, color, 6, 3.2f, 0.28f, 0.14f, 13);
    }

    public static void SpawnDeathBurst(Vector3 position, Color color)
    {
        CreateBurst(position, color, 10, 4.2f, 0.45f, 0.2f, 11);
        SpawnRing(position, new Color(color.r, color.g, color.b, 0.8f), 0.55f, 0.35f, 10);
    }

    public static void SpawnPickupBurst(Vector3 position, Color color)
    {
        CreateBurst(position, color, 8, 2.8f, 0.35f, 0.12f, 14);
        SpawnRing(position, new Color(color.r, color.g, color.b, 0.75f), 0.45f, 0.3f, 13);
    }

    private static void CreateBurst(Vector3 position, Color color, int count, float speed, float lifetime, float size, int sortingOrder)
    {
        GameObject effectObject = new GameObject("SimpleBurstVfx");
        effectObject.transform.position = position;

        SimpleVfx effect = effectObject.AddComponent<SimpleVfx>();
        effect.InitializeBurst(color, count, speed, lifetime, size, sortingOrder);
    }

    private static void SpawnRing(Vector3 position, Color color, float endScale, float lifetime, int sortingOrder)
    {
        GameObject effectObject = new GameObject("SimpleRingVfx");
        effectObject.transform.position = position;

        SimpleVfx effect = effectObject.AddComponent<SimpleVfx>();
        effect.InitializeRing(color, endScale, lifetime, sortingOrder);
    }

    private void InitializeBurst(Color color, int count, float speed, float lifetime, float size, int sortingOrder)
    {
        effectLifetime = lifetime;

        for (int i = 0; i < count; i++)
        {
            GameObject particleObject = new GameObject("Particle");
            particleObject.transform.SetParent(transform, false);
            particleObject.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            SpriteRenderer renderer = particleObject.AddComponent<SpriteRenderer>();
            renderer.sprite = GetPixelSprite();
            renderer.sortingOrder = sortingOrder;
            renderer.color = color;

            float angle = (360f / count) * i + Random.Range(-18f, 18f);
            Vector3 velocity = Quaternion.Euler(0f, 0f, angle) * Vector3.right * Random.Range(speed * 0.6f, speed);

            ParticleState particle = new ParticleState
            {
                transform = particleObject.transform,
                renderer = renderer,
                velocity = velocity,
                lifetime = lifetime,
                age = 0f,
                rotationSpeed = Random.Range(-540f, 540f),
                startScale = new Vector3(size, size * Random.Range(0.55f, 1.35f), 1f),
                endScale = Vector3.zero,
                startColor = color,
                endColor = new Color(color.r, color.g, color.b, 0f)
            };

            particle.transform.localScale = particle.startScale;
            particles.Add(particle);
        }
    }

    private void InitializeRing(Color color, float endScale, float lifetime, int sortingOrder)
    {
        effectLifetime = lifetime;

        GameObject ringObject = new GameObject("Ring");
        ringObject.transform.SetParent(transform, false);

        SpriteRenderer renderer = ringObject.AddComponent<SpriteRenderer>();
        renderer.sprite = GetPixelSprite();
        renderer.sortingOrder = sortingOrder;

        ParticleState particle = new ParticleState
        {
            transform = ringObject.transform,
            renderer = renderer,
            velocity = Vector3.zero,
            lifetime = lifetime,
            age = 0f,
            rotationSpeed = 0f,
            startScale = new Vector3(0.08f, 0.08f, 1f),
            endScale = new Vector3(endScale, endScale, 1f),
            startColor = color,
            endColor = new Color(color.r, color.g, color.b, 0f)
        };

        particle.transform.localScale = particle.startScale;
        particles.Add(particle);
    }

    void Update()
    {
        if (particles.Count == 0)
        {
            Destroy(gameObject);
            return;
        }

        for (int i = particles.Count - 1; i >= 0; i--)
        {
            ParticleState particle = particles[i];
            particle.age += Time.deltaTime;

            float t = Mathf.Clamp01(particle.age / particle.lifetime);
            particle.transform.position += particle.velocity * Time.deltaTime;
            particle.velocity *= 0.92f;
            particle.transform.Rotate(0f, 0f, particle.rotationSpeed * Time.deltaTime);
            particle.transform.localScale = Vector3.Lerp(particle.startScale, particle.endScale, t);
            particle.renderer.color = Color.Lerp(particle.startColor, particle.endColor, t);

            if (particle.age >= particle.lifetime)
            {
                if (particle.transform != null)
                    Destroy(particle.transform.gameObject);

                particles.RemoveAt(i);
                continue;
            }

            particles[i] = particle;
        }

        effectLifetime -= Time.deltaTime;
        if (effectLifetime <= 0f && particles.Count == 0)
            Destroy(gameObject);
    }

    private static Sprite GetPixelSprite()
    {
        if (pixelSprite != null)
            return pixelSprite;

        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        pixelSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        return pixelSprite;
    }
}
