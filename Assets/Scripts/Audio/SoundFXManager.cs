
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SoundFXManager : MonoBehaviour
{
    public static SoundFXManager Instance;

    [Header("References")]
    [SerializeField] private GameObject sfxPrefab;
    [SerializeField] private AudioLibrary library;

    private readonly Dictionary<AudioClip, float> nextPlayTime = new();

    public AudioLibrary Library => library;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    
    
    public void PlaySound(
        string clipName,
        float volume = 1f,
        float cooldown = 0f,
        int priority = 128)
    {
        if (library == null)
            return;

        AudioClip clip = library.Get(clipName);

        if (clip == null)
            return;

        float currentTime = Time.unscaledTime;

        if (nextPlayTime.TryGetValue(clip, out float nextTime) &&
            currentTime < nextTime)
            return;

        AudioSource source = GetObject();

        if (source == null)
            return;

        nextPlayTime[clip] = currentTime + cooldown;

        source.Stop();
        source.loop = false;
        source.clip = clip;
        source.volume = volume;
        source.pitch = Random.Range(0.95f, 1.05f);
        source.priority = Mathf.Clamp(priority, 0, 255);

        source.Play();

        StartCoroutine(DisableAfterPlayingSound(source));
    }



    public AudioSource PlayLoop(AudioClip clip)
    {
        if (clip == null)
            return null;

        AudioSource source = GetObject();

        if (source == null)
            return null;

        source.Stop();
        source.clip = clip;
        source.volume = 1f;
        source.pitch = Random.Range(0.95f, 1.05f);

        source.loop = true;
        source.Play();

        return source;
    }

    public void StopLoop(AudioSource source)
    {
        if (source == null)
            return;

        source.Stop();
        ReturnToPool(source);
    }

    private IEnumerator DisableAfterPlayingSound(AudioSource source)
    {
        yield return new WaitWhile(() => source != null && source.isPlaying);

        if (source != null)
            ReturnToPool(source);
    }

    private AudioSource GetObject()
    {
        if (ObjectPoolManager.Instance == null || sfxPrefab == null)
        {
            Debug.LogWarning("Missing ObjectPoolManager or SFX Prefab!", this);
            return null;
        }

        GameObject obj = ObjectPoolManager.Instance.GetObject(
            sfxPrefab,
            transform.position,
            Quaternion.identity
        );

        if (obj == null)
            return null;

        AudioSource source = obj.GetComponent<AudioSource>();

        if (source == null)
        {
            Debug.LogError("SFX Prefab is missing an AudioSource!", obj);
            ObjectPoolManager.Instance.ReturnObject(obj);
            return null;
        }

        return source;
    }

    private void ReturnToPool(AudioSource source)
    {
        source.Stop();
        source.loop = false;
        source.clip = null;

        PooledObject pooled = source.GetComponent<PooledObject>();

        if (pooled != null)
            pooled.ReturnToPool();
        else
            ObjectPoolManager.Instance?.ReturnObject(source.gameObject);
    }
}
