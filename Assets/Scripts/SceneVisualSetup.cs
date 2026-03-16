using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneVisualSetup : MonoBehaviour
{
    private const string GroundTilePath = "Tiles/grass_and_dirt";
    private const float GroundTilePixelsPerUnit = 32f;

    private static readonly string[] BackgroundPaths =
    {
        "Backgrounds/CastleDay01",
        "Backgrounds/CastleDay02",
        "Backgrounds/CastleDay03",
    };
    private static bool bootstrapRegistered;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (bootstrapRegistered)
            return;

        bootstrapRegistered = true;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (FindFirstObjectByType<SceneVisualSetup>() != null)
            return;

        GameObject setupObject = new GameObject("SceneVisualSetup");
        setupObject.AddComponent<SceneVisualSetup>();
    }

    void Start()
    {
        SetupBackground();
        ApplyGroundTiles();
    }

    private void SetupBackground()
    {
        if (GameObject.Find("BackgroundRoot") != null)
            return;

        GameObject root = new GameObject("BackgroundRoot");
        Vector3 backgroundCenter = new Vector3(11f, 0f, 10f);
        root.transform.position = backgroundCenter;

        for (int i = 0; i < BackgroundPaths.Length; i++)
        {
            Texture2D texture = Resources.Load<Texture2D>(BackgroundPaths[i]);
            if (texture == null)
                continue;

            GameObject layer = new GameObject($"BackgroundLayer_{i + 1}");
            layer.transform.SetParent(root.transform, false);

            SpriteRenderer renderer = layer.AddComponent<SpriteRenderer>();
            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f);

            renderer.sprite = sprite;
            renderer.sortingOrder = -30 + i;
            renderer.color = Color.white;

            // Scale wide enough to cover the current playable area.
            layer.transform.localScale = new Vector3(1.95f, 1.95f, 1f);
        }
    }

    private void ApplyGroundTiles()
    {
        string[] groundNames = { "Ground", "Platform1", "Platform2", "Platform3" };
        Texture2D texture = Resources.Load<Texture2D>(GroundTilePath);
        if (texture == null)
            return;

        Sprite tileSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            GroundTilePixelsPerUnit);

        foreach (string objectName in groundNames)
        {
            GameObject target = GameObject.Find(objectName);
            if (target == null)
                continue;

            SpriteRenderer renderer = target.GetComponent<SpriteRenderer>();
            if (renderer == null)
                continue;

            renderer.sprite = tileSprite;
            renderer.color = Color.white;
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = Vector2.one;
        }
    }
}
