using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MonsterWaveManager : MonoBehaviour
{
    private struct WaveDefinition
    {
        public MonsterEnemy.MonsterType monsterType;
        public int count;
        public Vector3[] spawnPositions;
    }

    private readonly List<MonsterEnemy> activeEnemies = new List<MonsterEnemy>();

    private WaveDefinition[] waves;
    private int currentWaveIndex = -1;
    private bool clearShown;
    private float nextWaveTimer;
    private float returnTimer = -1f;
    private string waveMessage = string.Empty;
    private GUIStyle titleStyle;
    private GUIStyle clearStyle;
    private GUIStyle subStyle;
    public float autoReturnDelay = 3f;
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
        if (FindFirstObjectByType<MonsterWaveManager>() != null)
            return;

        GameObject managerObject = new GameObject("MonsterWaveManager");
        managerObject.AddComponent<MonsterWaveManager>();
    }

    void Awake()
    {
        waves = new[]
        {
            new WaveDefinition
            {
                monsterType = MonsterEnemy.MonsterType.Goblin,
                count = 4,
                spawnPositions = new[]
                {
                    new Vector3(6f, -2f, 0f),
                    new Vector3(11.5f, 2f, 0f),
                    new Vector3(17f, -2f, 0f),
                    new Vector3(22f, -2f, 0f),
                }
            },
            new WaveDefinition
            {
                monsterType = MonsterEnemy.MonsterType.FlyingEye,
                count = 3,
                spawnPositions = new[]
                {
                    new Vector3(6f, 1.5f, 0f),
                    new Vector3(12f, 2.4f, 0f),
                    new Vector3(18f, 1.2f, 0f),
                }
            },
            new WaveDefinition
            {
                monsterType = MonsterEnemy.MonsterType.Mushroom,
                count = 1,
                spawnPositions = new[]
                {
                    new Vector3(13f, 2f, 0f),
                }
            },
            new WaveDefinition
            {
                monsterType = MonsterEnemy.MonsterType.Skeleton,
                count = 4,
                spawnPositions = new[]
                {
                    new Vector3(7f, -2f, 0f),
                    new Vector3(12f, 2f, 0f),
                    new Vector3(17f, -2f, 0f),
                    new Vector3(22f, -2f, 0f),
                }
            },
        };

        titleStyle = new GUIStyle
        {
            alignment = TextAnchor.UpperCenter,
            fontSize = 26,
            normal = { textColor = Color.white }
        };

        clearStyle = new GUIStyle
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 42,
            normal = { textColor = Color.yellow }
        };

        subStyle = new GUIStyle
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 22,
            normal = { textColor = Color.white }
        };
    }

    void Start()
    {
        SpawnNextWave();
    }

    void Update()
    {
        activeEnemies.RemoveAll(enemy => enemy == null);

        if (clearShown)
        {
            if (returnTimer > 0f)
            {
                returnTimer -= Time.deltaTime;

                if (returnTimer <= 0f)
                    ReturnToFirstScene();
            }

            return;
        }

        if (activeEnemies.Count == 0 && nextWaveTimer <= 0f)
        {
            waveMessage = currentWaveIndex >= 0 ? $"Level {currentWaveIndex + 1} Clear" : string.Empty;
            nextWaveTimer = 1.2f;
        }

        if (nextWaveTimer > 0f)
        {
            nextWaveTimer -= Time.deltaTime;

            if (nextWaveTimer <= 0f)
            {
                waveMessage = string.Empty;
                SpawnNextWave();
            }
        }
    }

    public void NotifyEnemyKilled(MonsterEnemy enemy)
    {
        activeEnemies.Remove(enemy);
    }

    void OnGUI()
    {
        if (!clearShown)
        {
            string label = $"Level {Mathf.Clamp(currentWaveIndex + 1, 1, waves.Length)}";
            GUI.Label(new Rect(0f, 20f, Screen.width, 40f), label, titleStyle);

            if (!string.IsNullOrEmpty(waveMessage))
                GUI.Label(new Rect(0f, 60f, Screen.width, 40f), waveMessage, subStyle);

            return;
        }

        GUI.Label(new Rect(0f, Screen.height * 0.35f, Screen.width, 60f), "Clear", clearStyle);
        GUI.Label(new Rect(0f, Screen.height * 0.43f, Screen.width, 40f), "All stages complete", subStyle);
        GUI.Label(new Rect(0f, Screen.height * 0.49f, Screen.width, 40f), $"Returning in {Mathf.CeilToInt(Mathf.Max(0f, returnTimer))}", subStyle);

        if (GUI.Button(new Rect(Screen.width * 0.5f - 80f, Screen.height * 0.55f, 160f, 44f), "Restart"))
            ReturnToFirstScene();
    }

    private void SpawnNextWave()
    {
        currentWaveIndex++;

        if (currentWaveIndex >= waves.Length)
        {
            clearShown = true;
            returnTimer = autoReturnDelay;
            SimpleAudio.PlayStageClear(Vector3.zero);
            return;
        }

        WaveDefinition wave = waves[currentWaveIndex];
        activeEnemies.Clear();

        for (int i = 0; i < wave.count; i++)
        {
            Vector3 spawnPosition = wave.spawnPositions[Mathf.Min(i, wave.spawnPositions.Length - 1)];
            GameObject enemyObject = new GameObject($"{wave.monsterType}_{i + 1}");
            MonsterEnemy enemy = enemyObject.AddComponent<MonsterEnemy>();
            enemy.Initialize(this, wave.monsterType, spawnPosition);
            activeEnemies.Add(enemy);
        }
    }

    private void ReturnToFirstScene()
    {
        if (SceneManager.sceneCountInBuildSettings > 0)
        {
            SceneManager.LoadScene(0);
            return;
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
