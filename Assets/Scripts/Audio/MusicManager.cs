
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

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
    [SerializeField] private List<AudioClip> gameplayTracks = new();
    [SerializeField, Range(0f, 1f)] private float gameplayVolume = 0.7f;

    [Header("Boss Music")]
    [SerializeField, Range(0f, 1f)] private float bossVolume = 0.8f;
    
    [Header("Ending Cutscene Music")]
    [SerializeField] private AudioClip endingCutsceneMusic;
    [SerializeField, Range(0f, 1f)] private float endingCutsceneVolume = 0.5f;

    [Header("Ambience")]
    [SerializeField] private AudioClip ambienceMusic;
    [SerializeField, Range(0f, 1f)] private float ambienceVolume = 0.1f;
    
    private Coroutine musicFadeCoroutine;
    private Coroutine playlistCoroutine;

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
        UpdateMusic(SceneManager.GetActiveScene().name);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        UpdateMusic(scene.name);
    }

    private void UpdateMusic(string sceneName)
    {
        switch (sceneName)
        {
            case "MainMenu":
                StopPlaylist();
                StopAmbience();
                PlayMusic(menuMusic, menuVolume);
                break;

            case "TowerBuilding":
                StopPlaylist();
                PlayAmbience(ambienceMusic, ambienceVolume);
                break;

            case "EndingCutscene":
                StopPlaylist();
                PlayMusic(endingCutsceneMusic, endingCutsceneVolume);
                break;
        }
    }
    private void StartPlaylist()
    {
        // Never interrupt an active boss event or countdown.
        if (AbyssManager.Instance != null &&
            (AbyssManager.Instance.IsBossEventActive ||
            AbyssManager.Instance.IsBossCountdownActive))
        {
            return;
        }

        if (playlistCoroutine != null)
            return;

        if (gameplayTracks.Count == 0)
            return;

        playlistCoroutine = StartCoroutine(PlayGameplayPlaylist());
    }

    private IEnumerator PlayGameplayPlaylist()
    {
        int index = 0;

        while (true)
        {
            AudioClip clip = gameplayTracks[index];

            if (clip != null)
            {
                musicSource.clip = clip;
                musicSource.volume = gameplayVolume;
                musicSource.loop = false;
                musicSource.Play();

                yield return new WaitWhile(() => musicSource.isPlaying);
            }

            index = (index + 1) % gameplayTracks.Count;
        }
    }

    private void StopPlaylist()
    {
        

        if (musicFadeCoroutine != null)
        {
            StopCoroutine(musicFadeCoroutine);
            musicFadeCoroutine = null;
        }

        if (playlistCoroutine != null)
        {
            StopCoroutine(playlistCoroutine);
            playlistCoroutine = null;
        }

        if (musicSource != null)
            musicSource.Stop();
    }

    public void PlayMusic(AudioClip clip, float volume)
    {
        if (clip == null || musicSource == null)
            return;

        StopPlaylist();

        musicSource.clip = clip;
        musicSource.loop = true;
        musicSource.volume = volume;
        musicSource.Play();
    }

    public void StopGameplayMusic()
    {
        StopPlaylist();
    }
    
    public void PlayBossMusic(AudioClip clip)
    {
        if (clip == null || musicSource == null)
            return;

        musicSource.Stop();
        musicSource.clip = clip;
        musicSource.loop = true;
        musicSource.volume = bossVolume;
        musicSource.Play();
    }
    public void ResumeGameplayMusic()
    {
        StartPlaylist();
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
        if (musicFadeCoroutine != null)
            StopCoroutine(musicFadeCoroutine);

        musicFadeCoroutine = StartCoroutine(FadeOutMusicRoutine(duration));
    }

    private IEnumerator FadeOutMusicRoutine(float duration)
    {
        float startVolume = musicSource.volume;
        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.unscaledDeltaTime;

            musicSource.volume = Mathf.Lerp(
                startVolume,
                0f,
                Mathf.Clamp01(timer / duration)
            );

            yield return null;
        }
        musicSource.volume = 0f;
        musicSource.Stop();
        musicFadeCoroutine = null;
    }

    public void StopAmbience()
    {
        if (ambienceSource != null)
            ambienceSource.Stop();
    }

    public void StopBossMusic()
    {
        if (musicSource == null)
            return;

        musicSource.Stop();
        musicSource.clip = null;
        musicSource.loop = false;
    }
}
