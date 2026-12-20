using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// All game audio. Sound effects and a festive background loop are generated in code (no audio files needed).
/// Music and SFX go through an AudioMixer; the Settings sliders change the exposed mixer volumes.
/// </summary>
public class SoundFX : MonoBehaviour
{
    public enum Sfx { Jump, Perfect, Land, Coin, Fuel, Milestone, Win, Fail, Click, Purchase, Hit, Reward, Warning }

    [Header("Mixer")]
    [SerializeField] AudioMixer mixer;
    [SerializeField] AudioMixerGroup musicGroup;
    [SerializeField] AudioMixerGroup sfxGroup;
    [Tooltip("Exposed parameter names in the AudioMixer.")]
    [SerializeField] string musicVolumeParam = "MusicVolume";
    [SerializeField] string sfxVolumeParam = "SfxVolume";

    [Header("Levels")]
    [SerializeField, Range(0f, 1f)] float sfxLevel = 0.6f;
    [SerializeField, Range(0f, 1f)] float musicLevel = 0.35f;
    [SerializeField, Range(0f, 1f)] float thrustLevel = 0.25f;
    [SerializeField] float thrustFadeSpeed = 12f;
    [Tooltip("Beats per minute of the generated dhol loop.")]
    [SerializeField] float musicBpm = 118f;

    public static SoundFX Instance { get; private set; }

    const int SampleRate = 44100;
    readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
    AudioSource oneShot, thrustLoop, music;
    bool thrustOn;

    void Awake()
    {
        Instance = this;
        oneShot = NewSource(sfxGroup);

        thrustLoop = NewSource(sfxGroup);
        thrustLoop.clip = Noise("Thrust", 1f, 0.6f);
        thrustLoop.loop = true;
        thrustLoop.volume = 0f;
        thrustLoop.Play();

        music = NewSource(musicGroup);
        music.clip = MusicLoop("BasantLoop", musicBpm);
        music.loop = true;
        music.volume = musicLevel;
        music.Play();

        clips[Sfx.Jump] = Sweep("Jump", 300f, 650f, 0.15f, 0.5f);
        clips[Sfx.Perfect] = Arpeggio("Perfect", new[] { 660f, 880f, 1320f }, 0.07f);
        clips[Sfx.Land] = Sweep("Land", 140f, 60f, 0.12f, 0.9f, 0.5f);
        clips[Sfx.Coin] = Arpeggio("Coin", new[] { 1250f, 1660f }, 0.06f);
        clips[Sfx.Fuel] = Sweep("Fuel", 400f, 1000f, 0.25f, 0.4f);
        clips[Sfx.Milestone] = Arpeggio("Milestone", new[] { 520f, 660f, 780f }, 0.09f);
        clips[Sfx.Win] = Arpeggio("Win", new[] { 520f, 660f, 780f, 1040f, 1320f }, 0.12f);
        clips[Sfx.Fail] = Sweep("Fail", 500f, 90f, 0.6f, 0.6f, 0.2f);
        clips[Sfx.Click] = Sweep("Click", 900f, 700f, 0.05f, 0.2f);
        clips[Sfx.Purchase] = Arpeggio("Purchase", new[] { 880f, 1100f, 1320f, 1760f }, 0.06f);
        clips[Sfx.Hit] = Sweep("Hit", 220f, 70f, 0.3f, 0.8f, 0.6f);
        clips[Sfx.Reward] = Arpeggio("Reward", new[] { 660f, 990f, 1320f, 1650f, 1980f }, 0.08f);
        clips[Sfx.Warning] = Arpeggio("Warning", new[] { 880f, 660f, 880f, 660f }, 0.08f);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    AudioSource NewSource(AudioMixerGroup group)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.outputAudioMixerGroup = group;
        return s;
    }

    public void Play(Sfx sfx, float pitch = 1f)
    {
        if (!clips.TryGetValue(sfx, out var clip)) return;
        oneShot.pitch = pitch;
        oneShot.PlayOneShot(clip, sfxLevel);
    }

    public void SetThrust(bool on) => thrustOn = on;

    /// <summary>0..1 slider value → decibels on the mixer (log scale sounds natural).</summary>
    public void SetMusicVolume(float value01) => SetMixer(musicVolumeParam, value01);
    public void SetSfxVolume(float value01) => SetMixer(sfxVolumeParam, value01);

    float webSfxScale = 1f;

    void SetMixer(string param, float value01)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        // Browsers play Unity audio without the AudioMixer, so the sliders set the sources directly there.
        if (param == musicVolumeParam) { if (music) music.volume = value01 * musicLevel; }
        else { webSfxScale = value01; if (oneShot) oneShot.volume = value01; }
        return;
#endif
        if (!mixer) return;
        float db = value01 <= 0.0001f ? -80f : Mathf.Log10(value01) * 20f;
        mixer.SetFloat(param, db);
    }

    void Update()
    {
        // Unscaled so the hiss also fades out while the game is paused.
        float target = thrustOn ? thrustLevel * webSfxScale : 0f;
        thrustLoop.volume = Mathf.MoveTowards(thrustLoop.volume, target, thrustFadeSpeed * Time.unscaledDeltaTime);
    }

    // ---------------------------------------------------------------- tiny synth
    static AudioClip Sweep(string name, float fromHz, float toHz, float seconds, float squareMix, float noiseMix = 0f)
    {
        int n = Mathf.CeilToInt(seconds * SampleRate);
        var data = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            phase += Mathf.Lerp(fromHz, toHz, t) / SampleRate;
            float sine = Mathf.Sin(phase * 2f * Mathf.PI);
            float square = sine > 0f ? 1f : -1f;
            float tone = Mathf.Lerp(sine, square, squareMix);
            float noise = Random.Range(-1f, 1f);
            data[i] = Mathf.Lerp(tone, noise, noiseMix) * (1f - t) * 0.5f;
        }
        return Make(name, data);
    }

    static AudioClip Arpeggio(string name, float[] notesHz, float noteSeconds)
    {
        int perNote = Mathf.CeilToInt(noteSeconds * SampleRate);
        var data = new float[perNote * notesHz.Length];
        for (int k = 0; k < notesHz.Length; k++)
        for (int i = 0; i < perNote; i++)
        {
            float t = (float)i / perNote;
            float s = Mathf.Sin(2f * Mathf.PI * notesHz[k] * i / SampleRate);
            data[k * perNote + i] = s * (1f - t) * 0.4f;
        }
        return Make(name, data);
    }

    static AudioClip Noise(string name, float seconds, float smoothing)
    {
        int n = Mathf.CeilToInt(seconds * SampleRate);
        var data = new float[n];
        float last = 0f;
        for (int i = 0; i < n; i++)
        {
            last = Mathf.Lerp(Random.Range(-1f, 1f), last, smoothing);
            data[i] = last * 0.6f;
        }
        return Make(name, data);
    }

    /// <summary>
    /// A 4-bar festive loop: dhol (low "dha" + high "ta") in a bhangra-like pattern,
    /// a plucked melody on a pentatonic scale and a soft drone.
    /// </summary>
    static AudioClip MusicLoop(string name, float bpm)
    {
        float beat = 60f / bpm;
        int bars = 4, stepsPerBar = 8;
        float step = beat / 2f;
        int n = Mathf.CeilToInt(bars * stepsPerBar * step * SampleRate);
        var data = new float[n];

        // dhol pattern per bar (8 eighth notes): 1 = dha (low), 2 = ta (high), 0 = rest
        int[] dhol = { 1, 0, 2, 1, 0, 2, 1, 2 };
        float[] scale = { 293.66f, 329.63f, 369.99f, 440f, 493.88f, 587.33f }; // D pentatonic-ish
        int[] melody = { 0, 2, 3, 2, 4, 3, 2, 0, 1, 2, 3, 5, 4, 3, 2, 1, 0, 2, 3, 2, 4, 5, 4, 3, 2, 3, 1, 2, 0, 1, 2, 0 };

        for (int s = 0; s < bars * stepsPerBar; s++)
        {
            int start = Mathf.RoundToInt(s * step * SampleRate);
            int kind = dhol[s % stepsPerBar];
            int len = Mathf.RoundToInt(step * SampleRate);
            for (int i = 0; i < len && start + i < n; i++)
            {
                float t = (float)i / SampleRate;
                float v = 0f;
                if (kind == 1) v += Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(110f, 55f, t * 8f) * t) * Mathf.Exp(-t * 14f) * 0.55f;
                if (kind == 2) v += (Random.value * 2f - 1f) * Mathf.Exp(-t * 40f) * 0.25f + Mathf.Sin(2f * Mathf.PI * 330f * t) * Mathf.Exp(-t * 30f) * 0.15f;
                float note = scale[melody[s % melody.Length]];
                float pluck = (Mathf.Sin(2f * Mathf.PI * note * t) + 0.4f * Mathf.Sin(4f * Mathf.PI * note * t)) * Mathf.Exp(-t * 7f) * 0.16f;
                v += pluck;
                data[start + i] += v;
            }
        }
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SampleRate;
            data[i] += Mathf.Sin(2f * Mathf.PI * 146.83f * t) * 0.04f; // drone
            data[i] = Mathf.Clamp(data[i], -1f, 1f);
        }
        return Make(name, data);
    }

    static AudioClip Make(string name, float[] data)
    {
        var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
