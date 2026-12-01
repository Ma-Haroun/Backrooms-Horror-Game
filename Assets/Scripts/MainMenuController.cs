using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Controls the Backrooms Main Menu: looping background video, music/ambience,
/// fade transitions, Options panel audio/sensitivity settings, and scene loading.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [Header("Scene Transition")]
    [SerializeField] private string gameplaySceneName = "SampleScene";
    [SerializeField] private float fadeInDuration = 1.1f;
    [SerializeField] private float fadeOutDuration = 0.85f;
    [SerializeField] private CanvasGroup fadeOverlay;

    [Header("Background Video")]
    [SerializeField] private VideoPlayer videoPlayer;
    [SerializeField] private RawImage videoSurface;

    [Header("Audio")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource ambienceSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip hoverClip;
    [SerializeField] private AudioClip clickClip;
    [SerializeField] [Range(0f, 1f)] private float ambienceMix = 0.2f;

    [Header("Menu Panels")]
    [SerializeField] private CanvasGroup mainPanel;
    [SerializeField] private CanvasGroup optionsPanel;
    [SerializeField] private Button startButton;
    [SerializeField] private Button optionsButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button optionsBackButton;

    [Header("Options Controls")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Text masterValueText;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Text musicValueText;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Text sfxValueText;
    [SerializeField] private Slider sensitivitySlider;
    [SerializeField] private Text sensitivityValueText;
    [SerializeField] private Toggle fullscreenToggle;

    private RenderTexture runtimeVideoTexture;
    private Coroutine activeTransition;
    private Coroutine optionsAnimCoroutine;
    private float musicFadeMultiplier = 1f;
    private bool isTransitioning;

    public bool IsOptionsOpen { get; private set; }
    public bool IsTransitioning => isTransitioning;

    private void Awake()
    {
        GameAudioSettings.EnsureLoaded();
        SetupVideo();
        SetupAudio();
        SetupPanelsInitialState();
    }

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        BindUiEvents();
        RefreshOptionsUi();
        ApplyVolumes();

        GameAudioSettings.OnSettingsChanged += ApplyVolumes;

        if (videoPlayer != null && videoPlayer.clip != null)
        {
            videoPlayer.Play();
        }
        if (musicSource != null && musicSource.clip != null && !musicSource.isPlaying)
        {
            musicSource.Play();
        }
        if (ambienceSource != null && ambienceSource.clip != null && !ambienceSource.isPlaying)
        {
            ambienceSource.Play();
        }

        if (fadeOverlay != null)
        {
            activeTransition = StartCoroutine(FadeInRoutine());
        }
    }

    private void OnDestroy()
    {
        GameAudioSettings.OnSettingsChanged -= ApplyVolumes;
        UnbindUiEvents();

        if (videoPlayer != null)
        {
            videoPlayer.targetTexture = null;
        }
        if (runtimeVideoTexture != null)
        {
            runtimeVideoTexture.Release();
            Destroy(runtimeVideoTexture);
        }
    }

    private void Update()
    {
        if (isTransitioning) return;

        if (IsOptionsOpen && WasCancelPressed())
        {
            OnBackFromOptionsClicked();
        }
    }

    private void SetupVideo()
    {
        if (videoPlayer == null || videoSurface == null) return;

        int width = 1280;
        int height = 720;
        if (videoPlayer.clip != null && videoPlayer.clip.width > 0 && videoPlayer.clip.height > 0)
        {
            width = (int)videoPlayer.clip.width;
            height = (int)videoPlayer.clip.height;
        }

        runtimeVideoTexture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
        {
            name = "MainMenuVideoRT"
        };
        runtimeVideoTexture.Create();

        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.targetTexture = runtimeVideoTexture;
        videoPlayer.isLooping = true;
        videoPlayer.playOnAwake = false;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
        videoSurface.texture = runtimeVideoTexture;

        AspectRatioFitter fitter = videoSurface.GetComponent<AspectRatioFitter>();
        if (fitter != null && height > 0)
        {
            fitter.aspectRatio = (float)width / height;
        }
    }

    private void SetupAudio()
    {
        if (musicSource != null)
        {
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.spatialBlend = 0f;
        }
        if (ambienceSource != null)
        {
            ambienceSource.loop = true;
            ambienceSource.playOnAwake = false;
            ambienceSource.spatialBlend = 0f;
        }
        if (sfxSource != null)
        {
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;
        }
    }

    private void SetupPanelsInitialState()
    {
        IsOptionsOpen = false;
        if (mainPanel != null)
        {
            mainPanel.alpha = 1f;
            mainPanel.interactable = true;
            mainPanel.blocksRaycasts = true;
        }
        if (optionsPanel != null)
        {
            optionsPanel.alpha = 0f;
            optionsPanel.interactable = false;
            optionsPanel.blocksRaycasts = false;
            optionsPanel.gameObject.SetActive(false);
        }
    }

    private void BindUiEvents()
    {
        if (startButton != null) startButton.onClick.AddListener(OnStartClicked);
        if (optionsButton != null) optionsButton.onClick.AddListener(OnOptionsClicked);
        if (quitButton != null) quitButton.onClick.AddListener(OnQuitClicked);
        if (optionsBackButton != null) optionsBackButton.onClick.AddListener(OnBackFromOptionsClicked);

        if (masterSlider != null) masterSlider.onValueChanged.AddListener(OnMasterChanged);
        if (musicSlider != null) musicSlider.onValueChanged.AddListener(OnMusicChanged);
        if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        if (sensitivitySlider != null) sensitivitySlider.onValueChanged.AddListener(OnSensitivityChanged);
        if (fullscreenToggle != null) fullscreenToggle.onValueChanged.AddListener(OnFullscreenChanged);
    }

    private void UnbindUiEvents()
    {
        if (startButton != null) startButton.onClick.RemoveListener(OnStartClicked);
        if (optionsButton != null) optionsButton.onClick.RemoveListener(OnOptionsClicked);
        if (quitButton != null) quitButton.onClick.RemoveListener(OnQuitClicked);
        if (optionsBackButton != null) optionsBackButton.onClick.RemoveListener(OnBackFromOptionsClicked);

        if (masterSlider != null) masterSlider.onValueChanged.RemoveListener(OnMasterChanged);
        if (musicSlider != null) musicSlider.onValueChanged.RemoveListener(OnMusicChanged);
        if (sfxSlider != null) sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);
        if (sensitivitySlider != null) sensitivitySlider.onValueChanged.RemoveListener(OnSensitivityChanged);
        if (fullscreenToggle != null) fullscreenToggle.onValueChanged.RemoveListener(OnFullscreenChanged);
    }

    public void OnStartClicked()
    {
        if (isTransitioning) return;
        isTransitioning = true;
        SetMainInteractable(false);
        if (activeTransition != null) StopCoroutine(activeTransition);
        activeTransition = StartCoroutine(TransitionToGameplayRoutine());
    }

    public void OnOptionsClicked()
    {
        if (isTransitioning || IsOptionsOpen) return;
        IsOptionsOpen = true;
        RefreshOptionsUi();
        if (optionsAnimCoroutine != null) StopCoroutine(optionsAnimCoroutine);
        optionsAnimCoroutine = StartCoroutine(AnimatePanelsRoutine(showOptions: true));
    }

    public void OnBackFromOptionsClicked()
    {
        if (isTransitioning || !IsOptionsOpen) return;
        IsOptionsOpen = false;
        if (optionsAnimCoroutine != null) StopCoroutine(optionsAnimCoroutine);
        optionsAnimCoroutine = StartCoroutine(AnimatePanelsRoutine(showOptions: false));
    }

    public void OnQuitClicked()
    {
        if (isTransitioning) return;
        isTransitioning = true;
        SetMainInteractable(false);
        if (activeTransition != null) StopCoroutine(activeTransition);
        activeTransition = StartCoroutine(QuitRoutine());
    }

    public void PlayHoverSfx()
    {
        if (sfxSource != null && hoverClip != null)
        {
            sfxSource.PlayOneShot(hoverClip, GameAudioSettings.SfxVolume * 0.65f);
        }
    }

    public void PlayClickSfx()
    {
        if (sfxSource != null && clickClip != null)
        {
            sfxSource.PlayOneShot(clickClip, GameAudioSettings.SfxVolume);
        }
    }

    private void OnMasterChanged(float value)
    {
        GameAudioSettings.MasterVolume = value;
        UpdateSliderLabels();
    }

    private void OnMusicChanged(float value)
    {
        GameAudioSettings.MusicVolume = value;
        UpdateSliderLabels();
    }

    private void OnSfxChanged(float value)
    {
        GameAudioSettings.SfxVolume = value;
        UpdateSliderLabels();
    }

    private void OnSensitivityChanged(float value)
    {
        GameAudioSettings.MouseSensitivity = value;
        UpdateSliderLabels();
    }

    private void OnFullscreenChanged(bool isFullscreen)
    {
        Screen.fullScreen = isFullscreen;
    }

    private void RefreshOptionsUi()
    {
        if (masterSlider != null) masterSlider.SetValueWithoutNotify(GameAudioSettings.MasterVolume);
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(GameAudioSettings.MusicVolume);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(GameAudioSettings.SfxVolume);
        if (sensitivitySlider != null) sensitivitySlider.SetValueWithoutNotify(GameAudioSettings.MouseSensitivity);
        if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(Screen.fullScreen);
        UpdateSliderLabels();
    }

    private void UpdateSliderLabels()
    {
        if (masterValueText != null)
            masterValueText.text = $"{Mathf.RoundToInt(GameAudioSettings.MasterVolume * 100f)}%";
        if (musicValueText != null)
            musicValueText.text = $"{Mathf.RoundToInt(GameAudioSettings.MusicVolume * 100f)}%";
        if (sfxValueText != null)
            sfxValueText.text = $"{Mathf.RoundToInt(GameAudioSettings.SfxVolume * 100f)}%";
        if (sensitivityValueText != null)
            sensitivityValueText.text = $"{GameAudioSettings.MouseSensitivity:F1}";
    }

    private void ApplyVolumes()
    {
        AudioListener.volume = GameAudioSettings.MasterVolume;
        if (musicSource != null)
        {
            musicSource.volume = GameAudioSettings.MusicVolume * musicFadeMultiplier;
        }
        if (ambienceSource != null)
        {
            ambienceSource.volume = GameAudioSettings.SfxVolume * ambienceMix * musicFadeMultiplier;
        }
    }

    private void SetMainInteractable(bool interactable)
    {
        if (mainPanel != null)
        {
            mainPanel.interactable = interactable;
            mainPanel.blocksRaycasts = interactable;
        }
        if (optionsPanel != null)
        {
            optionsPanel.interactable = interactable && IsOptionsOpen;
            optionsPanel.blocksRaycasts = interactable && IsOptionsOpen;
        }
    }

    private IEnumerator FadeInRoutine()
    {
        fadeOverlay.gameObject.SetActive(true);
        fadeOverlay.blocksRaycasts = true;
        float elapsed = 0f;
        float dur = Mathf.Max(0.05f, fadeInDuration);
        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            fadeOverlay.alpha = 1f - t;
            musicFadeMultiplier = t;
            ApplyVolumes();
            yield return null;
        }
        fadeOverlay.alpha = 0f;
        fadeOverlay.blocksRaycasts = false;
        musicFadeMultiplier = 1f;
        ApplyVolumes();
    }

    private IEnumerator AnimatePanelsRoutine(bool showOptions)
    {
        if (optionsPanel == null || mainPanel == null) yield break;

        if (showOptions)
        {
            optionsPanel.gameObject.SetActive(true);
            mainPanel.interactable = false;
            mainPanel.blocksRaycasts = false;
            optionsPanel.interactable = true;
            optionsPanel.blocksRaycasts = true;
        }
        else
        {
            optionsPanel.interactable = false;
            optionsPanel.blocksRaycasts = false;
        }

        float elapsed = 0f;
        const float duration = 0.22f;
        float startMain = mainPanel.alpha;
        float endMain = showOptions ? 0.15f : 1f;
        float startOpt = optionsPanel.alpha;
        float endOpt = showOptions ? 1f : 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            mainPanel.alpha = Mathf.Lerp(startMain, endMain, t);
            optionsPanel.alpha = Mathf.Lerp(startOpt, endOpt, t);
            optionsPanel.transform.localScale = Vector3.one * Mathf.Lerp(showOptions ? 0.96f : 1f, showOptions ? 1f : 0.96f, t);
            yield return null;
        }

        mainPanel.alpha = endMain;
        optionsPanel.alpha = endOpt;
        optionsPanel.transform.localScale = Vector3.one;

        if (!showOptions)
        {
            optionsPanel.gameObject.SetActive(false);
            mainPanel.interactable = true;
            mainPanel.blocksRaycasts = true;
        }
    }

    private IEnumerator TransitionToGameplayRoutine()
    {
        if (fadeOverlay != null)
        {
            fadeOverlay.gameObject.SetActive(true);
            fadeOverlay.blocksRaycasts = true;
            float elapsed = 0f;
            float dur = Mathf.Max(0.05f, fadeOutDuration);
            float startMusic = musicFadeMultiplier;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                fadeOverlay.alpha = t;
                musicFadeMultiplier = Mathf.Lerp(startMusic, 0f, t);
                ApplyVolumes();
                yield return null;
            }
            fadeOverlay.alpha = 1f;
        }

        musicFadeMultiplier = 0f;
        ApplyVolumes();

        AsyncOperation loadOp = SceneManager.LoadSceneAsync(gameplaySceneName);
        if (loadOp != null)
        {
            while (!loadOp.isDone)
            {
                yield return null;
            }
        }
        else
        {
            Debug.LogError($"Failed to load gameplay scene '{gameplaySceneName}'. Check EditorBuildSettings.", this);
            isTransitioning = false;
            SetMainInteractable(true);
        }
    }

    private IEnumerator QuitRoutine()
    {
        if (fadeOverlay != null)
        {
            fadeOverlay.gameObject.SetActive(true);
            fadeOverlay.blocksRaycasts = true;
            float elapsed = 0f;
            const float dur = 0.45f;
            float startMusic = musicFadeMultiplier;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                fadeOverlay.alpha = t;
                musicFadeMultiplier = Mathf.Lerp(startMusic, 0f, t);
                ApplyVolumes();
                yield return null;
            }
        }

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static bool WasCancelPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Escape))
            return true;
#endif
        return false;
    }
}
