
using System.Collections.Generic;
using UnityEngine;

public class AudioLibrary : MonoBehaviour
{
    private Dictionary<string, AudioClip> clips = new();

    private void Awake()
    {
        AudioClip[] loadedClips = Resources.LoadAll<AudioClip>("Audio");

        foreach (AudioClip clip in loadedClips)
        {
            clips[clip.name] = clip;
        }

        Debug.Log($"Loaded {clips.Count} audio clips.");
    }

    public AudioClip Get(string clipName)
    {
        clips.TryGetValue(clipName, out AudioClip clip);
        return clip;
    }
}
