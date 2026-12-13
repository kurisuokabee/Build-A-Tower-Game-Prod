using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

public class SoundFXManager : MonoBehaviour
{
    private class ActiveOneShot
    {
        public AudioSource source;
        public AudioClip clip;
        public int priority;
        public float baseVolume;
        public float startTime;
        public bool isCombat;
    }

    public static SoundFXManager Instance;

    [Header("References")]
    [SerializeField] private GameObject sfxPrefab;
    [SerializeField] private AudioLibrary library;

    [Header("Optional Audio Mixer Groups")]
    [SerializeField] private AudioMixerGroup heroSfxGroup;
    [SerializeField] private AudioMixerGroup combatSfxGroup;

    [Header("Voice Limits")]
    [SerializeField, Min(1)] private int maxConcurrentOneShots = 12;
    [SerializeField, Min(1)] private int maxConcurrentPerCombatClip = 2;
    [SerializeField, Min(1)] private int maxConcurrentPerHeroClip = 4;

    [Header("Priority Tiers (0 = Highest, 255 = Lowest)")]
    [SerializeField, Range(0, 255)] private int heroPriorityThreshold = 60;
    [SerializeField, Range(0, 255)] private int combatPriorityThreshold = 120;

    [Header("Density & Hero Ducking")]
    [SerializeField, Range(0f, 1f)] private float heroVolumeScale = 0.75f;
    [SerializeField, Min(0f)] private float densityDuckStrength = 0.45f;
    [SerializeField, Range(0.1f, 1f)] private float minCombatVolumeScale = 0.35f;
    [SerializeField, Range(0.1f, 1f)] private float heroDuckMultiplier = 0.6f;
    [SerializeField, Min(0f)] private float heroDuckDuration = 0.25f;
    [SerializeField, Min(0.1f)] private float duckRecoverySpeed = 4f;

    [Header("Pitch Ranges by Tier")]
    [SerializeField] private Vector2 heroPitchRange = new Vector2(1f, 1f);
    [SerializeField] private Vector2 midPitchRange = new Vector2(0.95f, 1.05f);
    [SerializeField] private Vector2 combatPitchRange = new Vector2(0.90f, 1.12f);

    private readonly Dictionary<AudioClip, float> nextPlayTime = new();
    private readonly Dictionary<AudioClip, float> lastPitchByClip = new();
    private readonly Stack<AudioSource> voicePool = new();
    private readonly HashSet<AudioSource> pooledVoices = new();
    private readonly List<ActiveOneShot> activeOneShots = new();
    private readonly Stack<ActiveOneShot> entryPool = new();

    private float heroDuckTimer;
    private float currentCombatDuck = 1f;

    public AudioLibrary Library => library;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            PrewarmVoicePool();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void PrewarmVoicePool()
    {
        if (sfxPrefab == null)
            return;

        int initialCount = Mathf.Max(1, maxConcurrentOneShots);

        for (int i = 0; i < initialCount; i++)
        {
            AudioSource source = CreateVoice();

            if (source == null)
                break;

            pooledVoices.Add(source);
            voicePool.Push(source);
        }
    }

    private AudioSource CreateVoice()
    {
        if (sfxPrefab == null)
        {
            Debug.LogWarning("Missing SFX Prefab!", this);
            return null;
        }

        GameObject obj = Instantiate(sfxPrefab, transform);
        obj.SetActive(true);

        AudioSource source = obj.GetComponent<AudioSource>();

        if (source == null)
        {
            Debug.LogError("SFX Prefab is missing an AudioSource!", obj);
            Destroy(obj);
            return null;
        }

        source.playOnAwake = false;
        source.Stop();
        return source;
    }

    private void Update()
    {
        float unscaledDelta = Time.unscaledDeltaTime;

        if (heroDuckTimer > 0f)
        {
            heroDuckTimer -= unscaledDelta;
            currentCombatDuck = Mathf.MoveTowards(
                currentCombatDuck,
                heroDuckMultiplier,
                duckRecoverySpeed * 3f * unscaledDelta
            );
        }
        else if (!Mathf.Approximately(currentCombatDuck, 1f))
        {
            currentCombatDuck = Mathf.MoveTowards(
                currentCombatDuck,
                1f,
                duckRecoverySpeed * unscaledDelta
            );
        }

        for (int i = activeOneShots.Count - 1; i >= 0; i--)
        {
            ActiveOneShot entry = activeOneShots[i];
            AudioSource source = entry.source;

            if (source == null)
            {
                ReleaseEntryAt(i);
                continue;
            }

            if (!source.isPlaying)
            {
                ReleaseEntryAt(i);
                ReturnToPool(source);
                continue;
            }

            if (entry.isCombat)
                source.volume = entry.baseVolume * currentCombatDuck;
        }
    }

    public void PlaySound(
        string clipName,
        float volume = 1f,
        float cooldown = 0f,
        int priority = 128)
    {
        if (library == null || string.IsNullOrEmpty(clipName))
            return;

        AudioClip clip = library.Get(clipName);

        if (clip == null)
            return;

        int clampedPriority = Mathf.Clamp(priority, 0, 255);
        bool isHero = clampedPriority <= heroPriorityThreshold;
        bool isCombat = clampedPriority >= combatPriorityThreshold;

        float currentTime = Time.unscaledTime;

        if (cooldown > 0f &&
            nextPlayTime.TryGetValue(clip, out float nextTime) &&
            currentTime < nextTime)
        {
            return;
        }

        int clipLimit = isHero
            ? maxConcurrentPerHeroClip
            : maxConcurrentPerCombatClip;

        if (CountActiveClip(clip) >= clipLimit)
            return;

        AudioSource source = AcquireVoice(clampedPriority, isHero);

        if (source == null)
            return;

        if (cooldown > 0f)
            nextPlayTime[clip] = currentTime + cooldown;

        float finalBaseVolume = Mathf.Clamp01(volume);

        if (isCombat)
        {
            int activeCombatCount = CountActiveCombatVoices();
            float densityScale = 1f / Mathf.Sqrt(
                1f + activeCombatCount * densityDuckStrength
            );
            densityScale = Mathf.Max(minCombatVolumeScale, densityScale);
            finalBaseVolume *= densityScale;
        }
        else if (isHero)
        {
            finalBaseVolume *= heroVolumeScale;

            if (heroDuckDuration > 0f)
                heroDuckTimer = Mathf.Max(heroDuckTimer, heroDuckDuration);
        }

        source.Stop();
        source.loop = false;
        source.clip = clip;
        source.priority = clampedPriority;
        source.pitch = PickPitch(clip, isHero, isCombat);

        if (isHero && heroSfxGroup != null)
            source.outputAudioMixerGroup = heroSfxGroup;
        else if (!isHero && combatSfxGroup != null)
            source.outputAudioMixerGroup = combatSfxGroup;

        source.volume = isCombat
            ? finalBaseVolume * currentCombatDuck
            : finalBaseVolume;

        source.Play();

        ActiveOneShot entry = entryPool.Count > 0
            ? entryPool.Pop()
            : new ActiveOneShot();

        entry.source = source;
        entry.clip = clip;
        entry.priority = clampedPriority;
        entry.baseVolume = finalBaseVolume;
        entry.startTime = currentTime;
        entry.isCombat = isCombat;

        activeOneShots.Add(entry);
    }

    private AudioSource AcquireVoice(int incomingPriority, bool isHero)
    {
        if (activeOneShots.Count < maxConcurrentOneShots)
            return GetObject();

        // Voice cap reached: only steal if we find a strictly lower-priority active voice.
        int victimIndex = -1;
        int worstPriority = -1;
        float oldestStartTime = float.MaxValue;

        for (int i = 0; i < activeOneShots.Count; i++)
        {
            ActiveOneShot candidate = activeOneShots[i];

            if (candidate.source == null)
                continue;

            bool canSteal = candidate.priority > incomingPriority ||
                            (isHero && candidate.isCombat);

            if (!canSteal)
                continue;

            if (candidate.priority > worstPriority ||
                (candidate.priority == worstPriority &&
                 candidate.startTime < oldestStartTime))
            {
                worstPriority = candidate.priority;
                oldestStartTime = candidate.startTime;
                victimIndex = i;
            }
        }

        if (victimIndex < 0)
            return null;

        AudioSource stolenSource = activeOneShots[victimIndex].source;
        ReleaseEntryAt(victimIndex);
        stolenSource.Stop();

        return stolenSource;
    }

    private int CountActiveClip(AudioClip clip)
    {
        int count = 0;

        for (int i = 0; i < activeOneShots.Count; i++)
        {
            if (activeOneShots[i].clip == clip)
                count++;
        }

        return count;
    }

    private int CountActiveCombatVoices()
    {
        int count = 0;

        for (int i = 0; i < activeOneShots.Count; i++)
        {
            if (activeOneShots[i].isCombat)
                count++;
        }

        return count;
    }

    private float PickPitch(AudioClip clip, bool isHero, bool isCombat)
    {
        Vector2 range = isHero
            ? heroPitchRange
            : (isCombat ? combatPitchRange : midPitchRange);

        float minPitch = Mathf.Min(range.x, range.y);
        float maxPitch = Mathf.Max(range.x, range.y);

        if (Mathf.Approximately(minPitch, maxPitch))
            return minPitch;

        float pitch = Random.Range(minPitch, maxPitch);

        // Nudge away from the previous pitch on the same clip to avoid robotic repeats.
        if (lastPitchByClip.TryGetValue(clip, out float lastPitch) &&
            Mathf.Abs(pitch - lastPitch) < 0.03f)
        {
            float span = maxPitch - minPitch;
            pitch = minPitch + ((pitch - minPitch + span * 0.5f) % span);
        }

        lastPitchByClip[clip] = pitch;
        return pitch;
    }

    private void ReleaseEntryAt(int index)
    {
        ActiveOneShot entry = activeOneShots[index];
        activeOneShots.RemoveAt(index);

        entry.source = null;
        entry.clip = null;
        entryPool.Push(entry);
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
        source.pitch = Random.Range(midPitchRange.x, midPitchRange.y);

        if (combatSfxGroup != null)
            source.outputAudioMixerGroup = combatSfxGroup;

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

    private AudioSource GetObject()
    {
        while (voicePool.Count > 0)
        {
            AudioSource pooled = voicePool.Pop();
            pooledVoices.Remove(pooled);

            if (pooled != null)
                return pooled;
        }

        return CreateVoice();
    }

    private void ReturnToPool(AudioSource source)
    {
        if (source == null)
            return;

        source.Stop();
        source.loop = false;
        source.clip = null;

        if (pooledVoices.Add(source))
            voicePool.Push(source);
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
            FlushUnlockProgress();
    }

    private void OnApplicationQuit()
    {
        FlushUnlockProgress();
    }

    private void FlushUnlockProgress()
    {
        TowerSectionUnlockManager.Flush();
        WandUnlockManager.Flush();
    }
}