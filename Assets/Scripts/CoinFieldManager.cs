using System.Collections.Generic;
using UnityEngine;

public class CoinFieldManager : MonoBehaviour
{
    private static readonly Vector3[] CoinPositions =
    {
        new Vector3(4f, 0f, 0f),
        new Vector3(6.5f, 0.8f, 0f),
        new Vector3(9f, -1.8f, 0f),
        new Vector3(11.5f, 2.2f, 0f),
        new Vector3(14f, 0.8f, 0f),
        new Vector3(16.5f, -1.8f, 0f),
        new Vector3(19f, -1.8f, 0f),
        new Vector3(21.5f, -1.8f, 0f),
        new Vector3(12.5f, 0.2f, 0f),
        new Vector3(17.2f, 2.2f, 0f),
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (FindFirstObjectByType<CoinFieldManager>() != null)
            return;

        GameObject managerObject = new GameObject("CoinFieldManager");
        managerObject.AddComponent<CoinFieldManager>();
    }

    void Start()
    {
        SetupCoins();
    }

    private void SetupCoins()
    {
        GameObject templateCoin = GameObject.Find("Coin");
        if (templateCoin == null)
            return;

        SpriteRenderer templateRenderer = templateCoin.GetComponent<SpriteRenderer>();
        if (templateRenderer == null)
            return;

        Transform templateTransform = templateCoin.transform;
        templateTransform.position = CoinPositions[0];
        AttachPortrait(templateCoin, templateRenderer.sprite, templateRenderer.sortingOrder);

        List<GameObject> spawnedCoins = new List<GameObject> { templateCoin };

        for (int i = 1; i < CoinPositions.Length; i++)
        {
            GameObject newCoin = Instantiate(templateCoin, CoinPositions[i], Quaternion.identity);
            newCoin.name = $"Coin_{i + 1}";
            AttachPortrait(newCoin, templateRenderer.sprite, templateRenderer.sortingOrder);
            spawnedCoins.Add(newCoin);
        }
    }

    private void AttachPortrait(GameObject coinObject, Sprite coinSprite, int sortingOrder)
    {
        if (coinObject.transform.Find("Portrait") != null)
            return;

        Texture2D portraitTexture = Resources.Load<Texture2D>("UI/dojun");
        if (portraitTexture == null)
            return;

        GameObject maskObject = new GameObject("PortraitMask");
        maskObject.transform.SetParent(coinObject.transform, false);
        SpriteMask spriteMask = maskObject.AddComponent<SpriteMask>();
        spriteMask.sprite = coinSprite;
        spriteMask.isCustomRangeActive = true;
        spriteMask.frontSortingOrder = sortingOrder + 2;
        spriteMask.backSortingOrder = sortingOrder - 1;

        GameObject portraitObject = new GameObject("Portrait");
        portraitObject.transform.SetParent(coinObject.transform, false);
        portraitObject.transform.localPosition = Vector3.zero;
        portraitObject.transform.localScale = new Vector3(0.05f, 0.05f, 1f);

        SpriteRenderer portraitRenderer = portraitObject.AddComponent<SpriteRenderer>();
        Sprite portraitSprite = Sprite.Create(
            portraitTexture,
            new Rect(0f, 0f, portraitTexture.width, portraitTexture.height),
            new Vector2(0.5f, 0.5f),
            100f);
        portraitRenderer.sprite = portraitSprite;
        portraitRenderer.sortingOrder = sortingOrder + 1;
        portraitRenderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
    }
}
