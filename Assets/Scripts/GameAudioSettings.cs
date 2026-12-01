using System;
using UnityEngine;

/// <summary>
/// Persists global audio volumes and mouse sensitivity across scenes via PlayerPrefs.
/// </summary>
public static class GameAudioSettings
{
    private const string MasterKey = "Backrooms_MasterVolume";
    private const string MusicKey = "Backrooms_MusicVolume";
    private const string SfxKey = "Backrooms_SfxVolume";
    private const string SensitivityKey = "Backrooms_MouseSensitivity";

    private static bool initialized;
    private static float masterVolume = 1f;
    private static float musicVolume = 0.75f;
    private static float sfxVolume = 0.85f;
    private static float mouseSensitivity = 2.5f;

    public static event Action OnSettingsChanged;

    public static float MasterVolume
    {
        get { EnsureLoaded(); return masterVolume; }
        set
        {
            EnsureLoaded();
            float clamped = Mathf.Clamp01(value);
            if (Mathf.Approximately(masterVolume, clamped)) return;
            masterVolume = clamped;
            AudioListener.volume = masterVolume;
            PlayerPrefs.SetFloat(MasterKey, masterVolume);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }
    }

    public static float MusicVolume
    {
        get { EnsureLoaded(); return musicVolume; }
        set
        {
            EnsureLoaded();
            float clamped = Mathf.Clamp01(value);
            if (Mathf.Approximately(musicVolume, clamped)) return;
            musicVolume = clamped;
            PlayerPrefs.SetFloat(MusicKey, musicVolume);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }
    }

    public static float SfxVolume
    {
        get { EnsureLoaded(); return sfxVolume; }
        set
        {
            EnsureLoaded();
            float clamped = Mathf.Clamp01(value);
            if (Mathf.Approximately(sfxVolume, clamped)) return;
            sfxVolume = clamped;
            PlayerPrefs.SetFloat(SfxKey, sfxVolume);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }
    }

    public static float MouseSensitivity
    {
        get { EnsureLoaded(); return mouseSensitivity; }
        set
        {
            EnsureLoaded();
            float clamped = Mathf.Clamp(value, 0.5f, 6f);
            if (Mathf.Approximately(mouseSensitivity, clamped)) return;
            mouseSensitivity = clamped;
            PlayerPrefs.SetFloat(SensitivityKey, mouseSensitivity);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void InitOnBoot()
    {
        EnsureLoaded();
        AudioListener.volume = masterVolume;
    }

    public static void EnsureLoaded()
    {
        if (initialized) return;
        initialized = true;
        masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterKey, 1f));
        musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 0.75f));
        sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, 0.85f));
        mouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, 2.5f), 0.5f, 6f);
        AudioListener.volume = masterVolume;
    }
}
