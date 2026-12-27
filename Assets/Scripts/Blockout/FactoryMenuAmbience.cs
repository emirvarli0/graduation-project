using UnityEngine;

/// <summary>Cemetery ambience of the title screen: wind and light rain loops with an occasional distant crow.</summary>
public sealed class FactoryMenuAmbience : MonoBehaviour
{
    private const float WindVolume = .55f, RainVolume = .24f;
    private const float FadeInSeconds = 2.5f, FadeOutSeconds = 2f;
    private AudioSource wind, rain, crow;
    private float level, nextCrow;
    private int callsLeft;

    /// <summary>Set by the menu. The sound fades toward this state instead of switching.</summary>
    public bool Audible { get; set; }

    /// <summary>The player's own level from the settings, applied at once.</summary>
    public float UserVolume { get; set; } = 1f;

    private void Awake()
    {
        wind = Source("MenuWind", true);
        rain = Source("MenuRain", true);
        crow = Source("MenuCrow", false);
    }

    private AudioSource Source(string clip, bool loop)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.clip = Resources.Load<AudioClip>("Audio/" + clip);
        source.loop = loop; source.playOnAwake = false; source.spatialBlend = 0f; source.volume = 0f;
        return source;
    }

    private void Update()
    {
        // The title runs with a stopped time scale, so everything here uses unscaled time.
        float before = level;
        level = Mathf.MoveTowards(level, Audible ? 1f : 0f, Time.unscaledDeltaTime / (Audible ? FadeInSeconds : FadeOutSeconds));
        if (level <= 0f)
        {
            if (before > 0f) { wind.Stop(); rain.Stop(); crow.Stop(); }
            return;
        }
        if (before <= 0f) { ScheduleCrow(6f, 11f); Begin(wind); Begin(rain); }
        float curve = Mathf.SmoothStep(0f, 1f, level) * UserVolume;
        wind.volume = WindVolume * curve;
        rain.volume = RainVolume * curve;

        if (!Audible || Time.unscaledTime < nextCrow || crow.clip == null) return;
        if (callsLeft <= 0) { callsLeft = Random.Range(1, 4); crow.panStereo = Random.Range(-.7f, .7f); crow.volume = Random.Range(.16f, .34f) * UserVolume; }
        crow.pitch = Random.Range(.88f, 1.02f);
        crow.Play();
        if (--callsLeft > 0) nextCrow = Time.unscaledTime + crow.clip.length + Random.Range(.25f, .7f);
        else ScheduleCrow(18f, 40f);
    }

    private void ScheduleCrow(float shortest, float longest) { callsLeft = 0; nextCrow = Time.unscaledTime + Random.Range(shortest, longest); }

    private static void Begin(AudioSource source)
    {
        if (source.clip == null) return;
        source.Play();
        source.time = Random.Range(0f, source.clip.length * .9f);
    }
}
