using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SimpleAudio : MonoBehaviour
{
    private static readonly Dictionary<string, AudioClip> ClipCache = new Dictionary<string, AudioClip>();

    private static SimpleAudio instance;
    private static bool bootstrapRegistered;
    private AudioSource audioSource;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (bootstrapRegistered)
            return;

        bootstrapRegistered = true;
        SceneManager.sceneLoaded += OnSceneLoaded;
        EnsureInstance();
    }

    public static void PlayAttack(Vector3 position)
    {
        Play(position, "attack", 460f, 0.11f, WaveType.Square, 0.22f, 1f);
    }

    public static void PlayPlayerHit(Vector3 position)
    {
        Play(position, "player_hit", 180f, 0.22f, WaveType.Saw, 0.28f, 0.92f);
    }

    public static void PlayEnemyHit(Vector3 position)
    {
        Play(position, "enemy_hit", 280f, 0.12f, WaveType.Square, 0.2f, 0.95f);
    }

    public static void PlayEnemyDeath(Vector3 position)
    {
        Play(position, "enemy_death", 150f, 0.3f, WaveType.Saw, 0.32f, 0.85f);
    }

    public static void PlayHeal(Vector3 position)
    {
        Play(position, "heal", 560f, 0.22f, WaveType.Sine, 0.22f, 1.08f);
    }

    public static void PlayStageClear(Vector3 position)
    {
        Play(position, "stage_clear", 660f, 0.3f, WaveType.Sine, 0.26f, 1.04f);
    }

    private static void Play(Vector3 position, string key, float frequency, float duration, WaveType waveType, float volume, float pitch)
    {
        SimpleAudio audio = EnsureInstance();
        if (audio == null)
            return;

        Camera mainCamera = Camera.main;
        audio.transform.position = mainCamera != null ? mainCamera.transform.position : position;
        audio.audioSource.pitch = pitch;
        audio.audioSource.PlayOneShot(GetClip(key, frequency, duration, waveType), volume);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureInstance();
    }

    private static SimpleAudio EnsureInstance()
    {
        if (instance != null)
        {
            EnsureAudioRuntimeReady(instance.audioSource);
            return instance;
        }

        GameObject audioObject = new GameObject("SimpleAudio");
        DontDestroyOnLoad(audioObject);

        instance = audioObject.AddComponent<SimpleAudio>();
        instance.audioSource = audioObject.AddComponent<AudioSource>();
        EnsureAudioRuntimeReady(instance.audioSource);

        return instance;
    }

    private static void EnsureAudioRuntimeReady(AudioSource source)
    {
        if (source == null)
            return;

        source.spatialBlend = 0f;
        source.playOnAwake = false;
        source.volume = 1f;
        source.loop = false;
        source.ignoreListenerPause = true;
        source.bypassEffects = true;
        source.bypassListenerEffects = true;
        source.bypassReverbZones = true;

        AudioListener.pause = false;
        AudioListener.volume = 1f;

        if (FindFirstObjectByType<AudioListener>() == null)
            source.gameObject.AddComponent<AudioListener>();
    }

    private static AudioClip GetClip(string key, float frequency, float duration, WaveType waveType)
    {
        if (ClipCache.TryGetValue(key, out AudioClip cachedClip))
            return cachedClip;

        const int sampleRate = 44100;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)sampleRate;
            float envelope = Mathf.Clamp01(1f - (t / duration));
            samples[i] = SampleWave(frequency, t, waveType) * envelope;
        }

        AudioClip clip = AudioClip.Create($"Simple_{key}", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        ClipCache[key] = clip;
        return clip;
    }

    private static float SampleWave(float frequency, float time, WaveType waveType)
    {
        float phase = time * frequency * Mathf.PI * 2f;

        switch (waveType)
        {
            case WaveType.Square:
                return Mathf.Sign(Mathf.Sin(phase)) * 0.6f;
            case WaveType.Saw:
                float cycle = (time * frequency) % 1f;
                return ((cycle * 2f) - 1f) * 0.45f;
            default:
                return Mathf.Sin(phase) * 0.5f;
        }
    }

    private enum WaveType
    {
        Sine,
        Square,
        Saw
    }
}
