using UnityEngine;

/// <summary>Investigation music inside the factory. It sinks under dialogue, puzzles and the pause menu,
/// and rests between passages because the loop itself is only 48 seconds long.</summary>
public sealed class FactoryGameMusic : MonoBehaviour
{
    private const float Volume = .60f, DuckedVolume = .26f;
    private const int LoopsPerPassage = 4;
    private const float RestSeconds = 25f;
    private AudioSource source;
    private bool resting;
    private float phaseEnds, swing;

    /// <summary>Set by the menu while the player is inside the factory.</summary>
    public bool Audible { get; set; }
    /// <summary>Set by the menu while a panel, a puzzle or the pause menu is open.</summary>
    public bool Ducked { get; set; }

    /// <summary>The player's own level from the settings, applied at once.</summary>
    public float UserVolume { get; set; } = 1f;

    private void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.clip = Resources.Load<AudioClip>("Audio/GameMusic");
        source.loop = true; source.playOnAwake = false; source.spatialBlend = 0f; source.volume = 0f;
        source.priority = 32;
    }

    private void Update()
    {
        if (source.clip == null) return;
        // The pause menu stops the time scale, so everything here uses unscaled time.
        if (Audible && Time.unscaledTime >= phaseEnds)
        {
            if (source.isPlaying && !resting) { resting = true; phaseEnds = Time.unscaledTime + RestSeconds; }
            else { resting = false; phaseEnds = Time.unscaledTime + source.clip.length * LoopsPerPassage; }
        }
        float target = !Audible || resting ? 0f : Ducked ? DuckedVolume : Volume;
        if (target > 0f && !source.isPlaying) { source.time = 0f; source.Play(); }
        // Full swing in about four seconds; ducking is a shorter way and takes about two.
        swing = Mathf.MoveTowards(swing, target, Volume / 4f * Time.unscaledDeltaTime);
        source.volume = swing * UserVolume;
        if (swing > 0f || target > 0f) return;
        if (source.isPlaying) source.Stop();
        if (!Audible) { resting = false; phaseEnds = 0f; }
    }
}
