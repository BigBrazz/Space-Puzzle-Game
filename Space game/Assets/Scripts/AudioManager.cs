using System.Collections.Generic;
using UnityEngine;

public enum Sfx
{
    Footstep,
    Jump,
    Land,
    PartPickup,
    ItemPickup,
    OxygenRefill,
    OxygenWarning,
    AreaEnter,
    Dialogue,
    BridgeRepair,
    Error,
    UIHover,
    UIClick,
    GameOver,
    Victory,
    CreatureAlert,
    PuzzleTone,
    TaskComplete,
    PartInstall,
    Laser,
    Explosion,
    ShipLaunch
}

public enum Music
{
    None,
    Menu,
    Gameplay
}

// Plays all music and sound effects, using the volumes from GameSettings.
// Clips load from Resources/Audio by name, so nothing needs to be wired up in a scene.
// It survives scene reloads so the music carries on smoothly when the player restarts.
public class AudioManager : MonoBehaviour
{
    private const string SfxFolder = "Audio/SFX";
    private const string MusicFolder = "Audio/Music/";
    private const float MusicLevel = 0.6f;
    private const float DuckedLevel = 0.35f;
    private const float FadeTime = 1.5f;
    private const int VoiceCount = 12;

    private static AudioManager instance;
    private static bool quitting;

    private readonly Dictionary<Sfx, AudioClip[]> sfxClips = new Dictionary<Sfx, AudioClip[]>();
    private readonly Dictionary<Music, AudioClip> musicClips = new Dictionary<Music, AudioClip>();
    private readonly Dictionary<Sfx, float> lastPlayed = new Dictionary<Sfx, float>();

    private AudioSource[] voices;
    private int nextVoice;
    private AudioSource[] musicSources;
    private AudioSource activeMusic;
    private Music currentMusic = Music.None;
    private bool ducked;

    private static AudioManager Instance
    {
        get
        {
            if (instance == null && !quitting)
            {
                var go = new GameObject("Audio Manager");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<AudioManager>();
            }
            return instance;
        }
    }

    // Static state survives between Play Mode sessions when domain reload is turned off, so reset it here.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        quitting = false;
    }

    // ---------------------------------------------------------------- Public API

    public static void Play(Sfx sfx, float volume = 1f, float cooldown = 0f, float pitch = 1f)
    {
        if (Instance != null)
            Instance.PlaySfx(sfx, volume, cooldown, pitch, null);
    }

    public static void PlayAt(Sfx sfx, Vector3 position, float volume = 1f, float cooldown = 0f)
    {
        if (Instance != null)
            Instance.PlaySfx(sfx, volume, cooldown, 1f, position);
    }

    public static void PlayMusic(Music music)
    {
        if (Instance == null || music == Instance.currentMusic)
            return;

        Instance.currentMusic = music;
        Instance.SwitchMusic(music);
    }

    // Quieter music while paused.
    public static void SetMusicDucked(bool isDucked)
    {
        if (Instance != null)
            Instance.ducked = isDucked;
    }

    // ---------------------------------------------------------------- Internals

    private void Awake()
    {
        LoadSfx();

        voices = new AudioSource[VoiceCount];
        for (int i = 0; i < VoiceCount; i++)
        {
            var voice = new GameObject("Voice " + i).AddComponent<AudioSource>();
            voice.transform.SetParent(transform, false);
            voice.playOnAwake = false;
            voice.rolloffMode = AudioRolloffMode.Linear;
            voice.minDistance = 4f;
            voice.maxDistance = 45f;
            voices[i] = voice;
        }

        musicSources = new AudioSource[2];
        for (int i = 0; i < musicSources.Length; i++)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.volume = 0f;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;
            musicSources[i] = source;
        }
    }

    private void OnApplicationQuit()
    {
        quitting = true;
    }

    private void Update()
    {
        // Every music source eases toward its target, which gives crossfades, ducking and
        // live volume changes from the Options screen with one rule.
        float step = Time.unscaledDeltaTime / FadeTime;
        foreach (AudioSource source in musicSources)
        {
            float target = source == activeMusic ? TargetMusicVolume : 0f;
            source.volume = Mathf.MoveTowards(source.volume, target, step);

            if (source != activeMusic && source.isPlaying && source.volume <= 0f)
                source.Stop();
        }
    }

    private float TargetMusicVolume =>
        GameSettings.MusicOn ? GameSettings.MusicVolume * MusicLevel * (ducked ? DuckedLevel : 1f) : 0f;

    private void LoadSfx()
    {
        // Files are named after the Sfx value, with an optional number for variations (Footstep1, Footstep2...).
        var grouped = new Dictionary<Sfx, List<AudioClip>>();
        foreach (AudioClip clip in Resources.LoadAll<AudioClip>(SfxFolder))
        {
            string baseName = clip.name.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
            if (!System.Enum.TryParse(baseName, out Sfx sfx))
                continue;

            if (!grouped.TryGetValue(sfx, out List<AudioClip> list))
                grouped[sfx] = list = new List<AudioClip>();
            list.Add(clip);
        }

        foreach (var pair in grouped)
            sfxClips[pair.Key] = pair.Value.ToArray();
    }

    private void PlaySfx(Sfx sfx, float volume, float cooldown, float pitch, Vector3? position)
    {
        if (!GameSettings.SfxOn || GameSettings.SfxVolume <= 0f)
            return;

        if (!sfxClips.TryGetValue(sfx, out AudioClip[] options))
            return;

        if (cooldown > 0f && lastPlayed.TryGetValue(sfx, out float last) && Time.unscaledTime - last < cooldown)
            return;
        lastPlayed[sfx] = Time.unscaledTime;

        AudioSource voice = voices[nextVoice];
        nextVoice = (nextVoice + 1) % voices.Length;

        voice.clip = options[Random.Range(0, options.Length)];
        voice.volume = volume * GameSettings.SfxVolume;
        voice.pitch = pitch * (HasPitchVariation(sfx) ? Random.Range(0.92f, 1.08f) : 1f);
        voice.spatialBlend = position.HasValue ? 1f : 0f;
        if (position.HasValue)
            voice.transform.position = position.Value;

        voice.Play();
    }

    // Repeated sounds get a slightly different pitch each time so they don't sound robotic.
    private static bool HasPitchVariation(Sfx sfx)
    {
        return sfx == Sfx.Footstep || sfx == Sfx.Jump || sfx == Sfx.Land || sfx == Sfx.CreatureAlert;
    }

    private void SwitchMusic(Music music)
    {
        AudioClip clip = GetMusicClip(music);
        if (clip == null)
        {
            activeMusic = null;
            return;
        }

        // Start the new track on whichever source isn't currently the main one; the old one fades out in Update.
        AudioSource next = musicSources[0] == activeMusic ? musicSources[1] : musicSources[0];
        next.clip = clip;
        next.volume = 0f;
        next.Play();
        activeMusic = next;
    }

    private AudioClip GetMusicClip(Music music)
    {
        if (music == Music.None)
            return null;

        if (!musicClips.TryGetValue(music, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>(MusicFolder + music + "Theme");
            musicClips[music] = clip;
        }
        return clip;
    }
}
