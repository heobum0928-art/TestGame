using UnityEngine;

public class HeartPickup : MonoBehaviour
{
    public int healAmount = 25;

    private float startY;

    public static HeartPickup Create(Vector3 position, int healAmount = 25)
    {
        GameObject heartObject = new GameObject("HeartPickup");
        heartObject.transform.position = position;

        SpriteRenderer spriteRenderer = heartObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = CreateHeartSprite();
        spriteRenderer.sortingOrder = 12;

        CircleCollider2D circleCollider = heartObject.AddComponent<CircleCollider2D>();
        circleCollider.isTrigger = true;
        circleCollider.radius = 0.35f;

        HeartPickup pickup = heartObject.AddComponent<HeartPickup>();
        pickup.healAmount = healAmount;
        return pickup;
    }

    void Start()
    {
        startY = transform.position.y;
    }

    void Update()
    {
        Vector3 position = transform.position;
        position.y = startY + Mathf.Sin(Time.time * 3f + transform.position.x) * 0.08f;
        transform.position = position;
    }

    private static Sprite CreateHeartSprite()
    {
        Texture2D texture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;

        Color clear = new Color(0f, 0f, 0f, 0f);
        Color heartColor = new Color(0.95f, 0.2f, 0.3f, 1f);
        bool[,] mask =
        {
            { false, false, false, false, false, true,  true,  false, false, true,  true,  false, false, false, false, false },
            { false, false, false, false, true,  true,  true,  true,  true,  true,  true,  true,  false, false, false, false },
            { false, false, false, true,  true,  true,  true,  true,  true,  true,  true,  true,  true,  false, false, false },
            { false, false, true,  true,  true,  true,  true,  true,  true,  true,  true,  true,  true,  true,  false, false },
            { false, true,  true,  true,  true,  true,  true,  true,  true,  true,  true,  true,  true,  true,  true,  false },
            { false, true,  true,  true,  true,  true,  true,  true,  true,  true,  true,  true,  true,  true,  true,  false },
            { false, false, true,  true,  true,  true,  true,  true,  true,  true,  true,  true,  true,  true,  false, false },
            { false, false, false, true,  true,  true,  true,  true,  true,  true,  true,  true,  true,  false, false, false },
            { false, false, false, false, true,  true,  true,  true,  true,  true,  true,  true,  false, false, false, false },
            { false, false, false, false, false, true,  true,  true,  true,  true,  true,  false, false, false, false, false },
            { false, false, false, false, false, false, true,  true,  true,  true,  false, false, false, false, false, false },
            { false, false, false, false, false, false, false, true,  true,  false, false, false, false, false, false, false },
            { false, false, false, false, false, false, false, false, true,  false, false, false, false, false, false, false },
            { false, false, false, false, false, false, false, false, false, false, false, false, false, false, false, false },
            { false, false, false, false, false, false, false, false, false, false, false, false, false, false, false, false },
            { false, false, false, false, false, false, false, false, false, false, false, false, false, false, false, false },
        };

        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
                texture.SetPixel(x, 15 - y, mask[y, x] ? heartColor : clear);
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, 16f, 16f), new Vector2(0.5f, 0.5f), 16f);
    }
}
