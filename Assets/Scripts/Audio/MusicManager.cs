
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance;

    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource ambienceSource;

    [Header("Menu Music")]
    [SerializeField] private AudioClip menuMusic;
    [SerializeField, Range(0f, 1f)] private float menuVolume = 1f;

    [Header("Gameplay Music")]
    [SerializeField] private AudioClip gameplayMusic;
    [SerializeField, Range(0f, 1f)] private float gameplayVolume = 0.7f;
    [SerializeField, Min(0f)] private float gameplayFadeInDuration = 2f;

    [Header("Boss Music")]
    [SerializeField, Range(0f, 1f)] private float bossVolume = 0.8f;
    
    [Header("Ending Cutscene Music")]
    [SerializeField] private AudioClip endingCutsceneMusic;
    [SerializeField, Range(0f, 1f)] private float endingCutsceneVolume = 0.5f;

    [Header("Ambience")]
    [SerializeField] private AudioClip ambienceMusic;
    [SerializeField, Range(0f, 1f)] private float ambienceVolume = 0.1f;
    
    private Coroutine musicFadeCoroutine;
    private bool hasInitializedSceneMusic;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void Start()
    {
        if (!hasInitializedSceneMusic)
            UpdateMusic(SceneManager.GetActiveScene().name);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        UpdateMusic(scene.name);
    }

    private void UpdateMusic(string sceneName)
    {
        hasInitializedSceneMusic = true;

        switch (sceneName)
        {
            case "MainMenu":
                StopMusic();
                StopAmbience();
                PlayMusic(menuMusic, menuVolume);
                break;

            case "TowerBuilding":
                StopMusic();
                PlayGameplayMusic();
                PlayAmbience(ambienceMusic, ambienceVolume);
                break;

            case "EndingCutscene":
                StopMusic();
                StopAmbience();
                PlayMusic(endingCutsceneMusic, endingCutsceneVolume);
                break;
        }
    }

    private void PlayGameplayMusic()
    {
        // Never interrupt an active boss event or countdown.
        if (AbyssManager.Instance != null &&
            (AbyssManager.Instance.IsBossEventActive ||
            AbyssManager.Instance.IsBossCountdownActive))
        {
            return;
        }

        if (gameplayMusic == null || musicSource == null)
            return;

        StopFadeCoroutine();

        musicSource.Stop();
        musicSource.clip = gameplayMusic;
        musicSource.loop = true;

        if (gameplayFadeInDuration > 0f)
        {
            musicSource.volume = 0f;
            musicSource.Play();
            musicFadeCoroutine = StartCoroutine(
                FadeInMusicRoutine(gameplayVolume, gameplayFadeInDuration)
            );
        }
        else
        {
            musicSource.volume = gameplayVolume;
            musicSource.Play();
        }
    }

    private IEnumerator FadeInMusicRoutine(float targetVolume, float duration)
    {
        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.unscaledDeltaTime;

            musicSource.volume = Mathf.Lerp(
                0f,
                targetVolume,
                Mathf.Clamp01(timer / duration)
            );

            yield return null;
        }

        musicSource.volume = targetVolume;
        musicFadeCoroutine = null;
    }

    private void StopFadeCoroutine()
    {
        if (musicFadeCoroutine != null)
        {
            StopCoroutine(musicFadeCoroutine);
            musicFadeCoroutine = null;
        }
    }

    private void StopMusic()
    {
        StopFadeCoroutine();

        if (musicSource != null)
            musicSource.Stop();
    }

    public void PlayMusic(AudioClip clip, float volume)
    {
        if (clip == null || musicSource == null)
            return;

        StopMusic();

        musicSource.clip = clip;
        musicSource.loop = true;
        musicSource.volume = volume;
        musicSource.Play();
    }

    public void StopGameplayMusic()
    {
        StopMusic();
    }
    
    public void PlayBossMusic(AudioClip clip)
    {
        if (clip == null || musicSource == null)
            return;

        StopFadeCoroutine();

        musicSource.Stop();
        musicSource.clip = clip;
        musicSource.loop = true;
        musicSource.volume = bossVolume;
        musicSource.Play();
    }

    public void ResumeGameplayMusic()
    {
        PlayGameplayMusic();
    }

    public void PlayAmbience(AudioClip clip, float volume)
    {
        if (clip == null)
        {
            Debug.LogWarning("Ambience clip is missing!");
            return;
        }

        if (ambienceSource == null)
        {
            Debug.LogWarning("Ambience AudioSource is missing!");
            return;
        }

        ambienceSource.Stop();
        ambienceSource.clip = clip;
        ambienceSource.loop = true;
        ambienceSource.volume = volume;
        ambienceSource.Play();
    }

    public void FadeOutMusic(float duration)
    {
        if (musicSource == null)
            return;

        if (musicFadeCoroutine != null)
            StopCoroutine(musicFadeCoroutine);

        if (duration <= 0f)
        {
            musicSource.volume = 0f;
            musicSource.Stop();
            musicFadeCoroutine = null;
            return;
        }

        musicFadeCoroutine = StartCoroutine(FadeOutMusicRoutine(duration));
    }

    private IEnumerator FadeOutMusicRoutine(float duration)
    {
        if (musicSource == null)
        {
            musicFadeCoroutine = null;
            yield break;
        }

        float startVolume = musicSource.volume;
        float timer = 0f;

        while (timer < duration)
        {
            if (musicSource == null)
            {
                musicFadeCoroutine = null;
                yield break;
            }

            timer += Time.unscaledDeltaTime;

            musicSource.volume = Mathf.Lerp(
                startVolume,
                0f,
                Mathf.Clamp01(timer / duration)
            );

            yield return null;
        }

        if (musicSource != null)
        {
            musicSource.volume = 0f;
            musicSource.Stop();
        }

        musicFadeCoroutine = null;
    }

    public void StopAmbience()
    {
        if (ambienceSource != null)
            ambienceSource.Stop();
    }

    public void StopBossMusic()
    {
        StopFadeCoroutine();

        if (musicSource == null)
            return;

        musicSource.Stop();
        musicSource.clip = null;
        musicSource.loop = false;
    }
}
