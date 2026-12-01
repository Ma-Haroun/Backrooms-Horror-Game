using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

public static class BackroomsSetupBuilder
{
    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
    private const string MyGameScenePath = "Assets/mygame.unity";

    [MenuItem("Tools/Backrooms/Build Main Menu & Wire Audio")]
    public static void BuildAll()
    {
        ConfigureSpriteImports();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        BuildMainMenuScene();
        WireGameplayScene(SampleScenePath, addGameplayFadeIn: true, removeInactiveCapsule: true);
        WireGameplayScene(MyGameScenePath, addGameplayFadeIn: false, removeInactiveCapsule: false);
        UpdateBuildSettings();

        AssetDatabase.SaveAssets();
        Debug.Log("[BackroomsSetupBuilder] Successfully built MainMenu, wired PlayerAudio, and updated EditorBuildSettings.");
    }

    private static void ConfigureSpriteImports()
    {
        SetSpriteImport("Assets/MainMenuAssets/Sprites/BackroomsButton.png", new Vector4(12, 12, 12, 12));
        SetSpriteImport("Assets/MainMenuAssets/Sprites/BackroomsPanel.png", new Vector4(16, 16, 16, 16));
        SetSpriteImport("Assets/MainMenuAssets/Sprites/BackroomsVignette.png", Vector4.zero);
        SetSpriteImport("Assets/MainMenuAssets/Sprites/BackroomsSliderFill.png", Vector4.zero);
        SetSpriteImport("Assets/MainMenuAssets/Sprites/BackroomsKnob.png", Vector4.zero);
    }

    private static void SetSpriteImport(string path, Vector4 border)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        if (AssetImporter.GetAtPath(path) is TextureImporter ti)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spriteBorder = border;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.SaveAndReimport();
        }
    }

    private static void BuildMainMenuScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Font titleFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/MainMenuAssets/Fonts/georgiab.ttf");
        Font serifFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/MainMenuAssets/Fonts/georgia.ttf");
        Font uiFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/MainMenuAssets/Fonts/bahnschrift.ttf");
        Font monoFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/MainMenuAssets/Fonts/consola.ttf");

        Sprite buttonSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/MainMenuAssets/Sprites/BackroomsButton.png");
        Sprite panelSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/MainMenuAssets/Sprites/BackroomsPanel.png");
        Sprite vignetteSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/MainMenuAssets/Sprites/BackroomsVignette.png");
        Sprite sliderFillSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/MainMenuAssets/Sprites/BackroomsSliderFill.png");
        Sprite knobSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/MainMenuAssets/Sprites/BackroomsKnob.png");

        VideoClip bgVideo = AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/MainMenuAssets/Videos/istockphoto-2286997500-640_adpp_is.mp4");
        AudioClip menuMusic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/MainMenuAssets/Music/yevhenastafiev-horror-horror-music-629101.mp3");
        AudioClip humAmbience = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Ambience/FluorescentHum.wav");
        AudioClip hoverClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/UI/UI_Hover.wav");
        AudioClip clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/UI/UI_Click.wav");
        InputActionAsset inputActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");

        // Camera
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.02f, 0.015f, 1f);
        camGo.AddComponent<AudioListener>();

        // EventSystem (New Input System UI Module)
        GameObject esGo = new GameObject("EventSystem");
        esGo.AddComponent<EventSystem>();
        InputSystemUIInputModule uiModule = esGo.AddComponent<InputSystemUIInputModule>();
        if (inputActions != null)
        {
            uiModule.actionsAsset = inputActions;
        }

        // Canvas
        GameObject canvasGo = new GameObject("MainMenuCanvas");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 0;

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        // 1. Background Video Layer
        GameObject videoGo = CreateUiChild("VideoBackground", canvasGo.transform);
        StretchFull(videoGo.GetComponent<RectTransform>());
        RawImage videoRaw = videoGo.AddComponent<RawImage>();
        videoRaw.color = new Color(0.90f, 0.86f, 0.72f, 1f);
        videoRaw.raycastTarget = false;
        AspectRatioFitter fitter = videoGo.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = 16f / 9f;

        VideoPlayer vp = videoGo.AddComponent<VideoPlayer>();
        vp.clip = bgVideo;
        vp.isLooping = true;
        vp.playOnAwake = false;
        vp.audioOutputMode = VideoAudioOutputMode.None;

        // 2. Atmospheric Scrim / Vignette / Grain / Flicker
        GameObject vignetteGo = CreateUiChild("VignetteOverlay", canvasGo.transform);
        StretchFull(vignetteGo.GetComponent<RectTransform>());
        Image vignetteImg = vignetteGo.AddComponent<Image>();
        vignetteImg.sprite = vignetteSprite;
        vignetteImg.color = Color.white;
        vignetteImg.raycastTarget = false;

        GameObject grainGo = CreateUiChild("FilmGrainOverlay", canvasGo.transform);
        StretchFull(grainGo.GetComponent<RectTransform>());
        RawImage grainRaw = grainGo.AddComponent<RawImage>();
        grainRaw.uvRect = new Rect(0f, 0f, 10f, 6f);
        grainRaw.color = new Color(1f, 0.96f, 0.82f, 0.055f);
        grainRaw.raycastTarget = false;

        GameObject flickerGo = CreateUiChild("FluorescentFlickerOverlay", canvasGo.transform);
        StretchFull(flickerGo.GetComponent<RectTransform>());
        Image flickerImg = flickerGo.AddComponent<Image>();
        flickerImg.color = new Color(0.03f, 0.03f, 0.02f, 0f);
        flickerImg.raycastTarget = false;

        // 3. Main Menu Layout Panel (left-aligned editorial horror framing)
        GameObject mainPanelGo = CreateUiChild("MainMenuPanel", canvasGo.transform);
        StretchFull(mainPanelGo.GetComponent<RectTransform>());
        CanvasGroup mainGroup = mainPanelGo.AddComponent<CanvasGroup>();

        // Left vertical rule line
        GameObject ruleGo = CreateUiChild("LeftRuleLine", mainPanelGo.transform);
        RectTransform ruleRt = ruleGo.GetComponent<RectTransform>();
        ruleRt.anchorMin = new Vector2(0f, 0f);
        ruleRt.anchorMax = new Vector2(0f, 1f);
        ruleRt.pivot = new Vector2(0f, 0.5f);
        ruleRt.anchoredPosition = new Vector2(128f, 0f);
        ruleRt.sizeDelta = new Vector2(2f, -210f);
        Image ruleImg = ruleGo.AddComponent<Image>();
        ruleImg.color = new Color(0.84f, 0.74f, 0.42f, 0.35f);
        ruleImg.raycastTarget = false;

        // Title Block
        GameObject titleBlock = CreateUiChild("TitleBlock", mainPanelGo.transform);
        RectTransform titleBlockRt = titleBlock.GetComponent<RectTransform>();
        titleBlockRt.anchorMin = new Vector2(0f, 1f);
        titleBlockRt.anchorMax = new Vector2(0f, 1f);
        titleBlockRt.pivot = new Vector2(0f, 1f);
        titleBlockRt.anchoredPosition = new Vector2(165f, -150f);
        titleBlockRt.sizeDelta = new Vector2(980f, 290f);

        Text eyebrow = CreateText("EyebrowText", titleBlock.transform, monoFont,
            "ARCHIVE TAPE 04 // LEVEL 0 CORRIDORS", 22, new Color(0.86f, 0.77f, 0.48f, 0.85f),
            TextAnchor.UpperLeft);
        RectTransform eyebrowRt = eyebrow.rectTransform;
        eyebrowRt.anchorMin = new Vector2(0f, 1f);
        eyebrowRt.anchorMax = new Vector2(1f, 1f);
        eyebrowRt.pivot = new Vector2(0f, 1f);
        eyebrowRt.anchoredPosition = new Vector2(2f, 0f);
        eyebrowRt.sizeDelta = new Vector2(0f, 36f);

        Text mainTitle = CreateText("GameTitle", titleBlock.transform, titleFont,
            "THE BACKROOMS", 88, new Color(0.97f, 0.93f, 0.78f, 1f),
            TextAnchor.UpperLeft);
        mainTitle.fontStyle = FontStyle.Bold;
        RectTransform mainTitleRt = mainTitle.rectTransform;
        mainTitleRt.anchorMin = new Vector2(0f, 1f);
        mainTitleRt.anchorMax = new Vector2(1f, 1f);
        mainTitleRt.pivot = new Vector2(0f, 1f);
        mainTitleRt.anchoredPosition = new Vector2(0f, -44f);
        mainTitleRt.sizeDelta = new Vector2(0f, 118f);
        Shadow titleShadow = mainTitle.gameObject.AddComponent<Shadow>();
        titleShadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
        titleShadow.effectDistance = new Vector2(3f, -5f);

        // Accent divider bar under title
        GameObject dividerGo = CreateUiChild("TitleDivider", titleBlock.transform);
        RectTransform divRt = dividerGo.GetComponent<RectTransform>();
        divRt.anchorMin = new Vector2(0f, 1f);
        divRt.anchorMax = new Vector2(0f, 1f);
        divRt.pivot = new Vector2(0f, 1f);
        divRt.anchoredPosition = new Vector2(2f, -166f);
        divRt.sizeDelta = new Vector2(280f, 2f);
        Image divImg = dividerGo.AddComponent<Image>();
        divImg.color = new Color(0.92f, 0.80f, 0.44f, 0.75f);
        divImg.raycastTarget = false;

        Text subtitle = CreateText("SubtitleText", titleBlock.transform, serifFont,
            "KEEP MOVING. WATCH THE LIGHTS. DO NOT LOOK BEHIND YOU.", 23,
            new Color(0.76f, 0.73f, 0.63f, 0.88f), TextAnchor.UpperLeft);
        RectTransform subRt = subtitle.rectTransform;
        subRt.anchorMin = new Vector2(0f, 1f);
        subRt.anchorMax = new Vector2(1f, 1f);
        subRt.pivot = new Vector2(0f, 1f);
        subRt.anchoredPosition = new Vector2(2f, -184f);
        subRt.sizeDelta = new Vector2(0f, 50f);

        // Button Stack
        GameObject btnStack = CreateUiChild("MenuButtons", mainPanelGo.transform);
        RectTransform btnStackRt = btnStack.GetComponent<RectTransform>();
        btnStackRt.anchorMin = new Vector2(0f, 0.5f);
        btnStackRt.anchorMax = new Vector2(0f, 0.5f);
        btnStackRt.pivot = new Vector2(0f, 0.5f);
        btnStackRt.anchoredPosition = new Vector2(165f, -75f);
        btnStackRt.sizeDelta = new Vector2(400f, 270f);

        VerticalLayoutGroup vlg = btnStack.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 18f;
        vlg.childAlignment = TextAnchor.UpperLeft;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        Button startBtn = CreateMenuButton("StartButton", "ENTER THE CORRIDORS", "START", btnStack.transform, buttonSprite, uiFont);
        Button optionsBtn = CreateMenuButton("OptionsButton", "AUDIO & CONTROLS", "OPTIONS", btnStack.transform, buttonSprite, uiFont);
        Button quitBtn = CreateMenuButton("QuitButton", "EXIT APPLICATION", "QUIT", btnStack.transform, buttonSprite, uiFont);

        // Controls hint at bottom-left
        Text footerHint = CreateText("ControlsHint", mainPanelGo.transform, monoFont,
            "WASD MOVE   //   SHIFT SPRINT   //   SPACE JUMP   //   SHIFT+SPACE or F DASH JUMP",
            18, new Color(0.74f, 0.70f, 0.58f, 0.65f), TextAnchor.LowerLeft);
        RectTransform hintRt = footerHint.rectTransform;
        hintRt.anchorMin = new Vector2(0f, 0f);
        hintRt.anchorMax = new Vector2(1f, 0f);
        hintRt.pivot = new Vector2(0f, 0f);
        hintRt.anchoredPosition = new Vector2(165f, 44f);
        hintRt.sizeDelta = new Vector2(-240f, 34f);

        // 4. Options Modal Panel
        GameObject optionsGo = CreateUiChild("OptionsPanel", canvasGo.transform);
        RectTransform optRt = optionsGo.GetComponent<RectTransform>();
        optRt.anchorMin = new Vector2(0.5f, 0.5f);
        optRt.anchorMax = new Vector2(0.5f, 0.5f);
        optRt.pivot = new Vector2(0.5f, 0.5f);
        optRt.anchoredPosition = Vector2.zero;
        optRt.sizeDelta = new Vector2(720f, 610f);
        Image optBg = optionsGo.AddComponent<Image>();
        optBg.sprite = panelSprite;
        optBg.type = Image.Type.Sliced;
        optBg.color = new Color(1f, 1f, 1f, 0.96f);
        CanvasGroup optGroup = optionsGo.AddComponent<CanvasGroup>();

        Text optTitle = CreateText("OptionsTitle", optionsGo.transform, titleFont,
            "OPTIONS", 44, new Color(0.97f, 0.93f, 0.78f, 1f), TextAnchor.MiddleLeft);
        optTitle.fontStyle = FontStyle.Bold;
        RectTransform optTitleRt = optTitle.rectTransform;
        optTitleRt.anchorMin = new Vector2(0f, 1f);
        optTitleRt.anchorMax = new Vector2(1f, 1f);
        optTitleRt.pivot = new Vector2(0f, 1f);
        optTitleRt.anchoredPosition = new Vector2(48f, -34f);
        optTitleRt.sizeDelta = new Vector2(-96f, 58f);

        Text optSub = CreateText("OptionsSub", optionsGo.transform, monoFont,
            "AUDIO MIXING & CAMERA CALIBRATION", 16, new Color(0.84f, 0.74f, 0.44f, 0.8f), TextAnchor.MiddleLeft);
        RectTransform optSubRt = optSub.rectTransform;
        optSubRt.anchorMin = new Vector2(0f, 1f);
        optSubRt.anchorMax = new Vector2(1f, 1f);
        optSubRt.pivot = new Vector2(0f, 1f);
        optSubRt.anchoredPosition = new Vector2(50f, -90f);
        optSubRt.sizeDelta = new Vector2(-100f, 24f);

        GameObject optContent = CreateUiChild("OptionsContent", optionsGo.transform);
        RectTransform optContentRt = optContent.GetComponent<RectTransform>();
        optContentRt.anchorMin = new Vector2(0f, 0f);
        optContentRt.anchorMax = new Vector2(1f, 1f);
        optContentRt.offsetMin = new Vector2(48f, 110f);
        optContentRt.offsetMax = new Vector2(-48f, -135f);
        VerticalLayoutGroup optVlg = optContent.AddComponent<VerticalLayoutGroup>();
        optVlg.spacing = 20f;
        optVlg.childControlWidth = true;
        optVlg.childControlHeight = false;
        optVlg.childForceExpandWidth = true;
        optVlg.childForceExpandHeight = false;

        (Slider masterSlider, Text masterVal) = CreateOptionSlider("MasterVolumeRow", "MASTER VOLUME", 0f, 1f, 1f, optContent.transform, uiFont, monoFont, sliderFillSprite, knobSprite);
        (Slider musicSlider, Text musicVal) = CreateOptionSlider("MusicVolumeRow", "MUSIC VOLUME", 0f, 1f, 0.75f, optContent.transform, uiFont, monoFont, sliderFillSprite, knobSprite);
        (Slider sfxSlider, Text sfxVal) = CreateOptionSlider("SfxVolumeRow", "SFX & FOOTSTEPS", 0f, 1f, 0.85f, optContent.transform, uiFont, monoFont, sliderFillSprite, knobSprite);
        (Slider sensSlider, Text sensVal) = CreateOptionSlider("SensitivityRow", "MOUSE SENSITIVITY", 0.5f, 6f, 2.5f, optContent.transform, uiFont, monoFont, sliderFillSprite, knobSprite);
        Toggle fullscreenToggle = CreateOptionToggle("FullscreenRow", "FULLSCREEN DISPLAY", optContent.transform, uiFont, buttonSprite);

        Button backBtn = CreateMenuButton("BackButton", "RETURN TO MENU", "BACK", optionsGo.transform, buttonSprite, uiFont);
        RectTransform backRt = backBtn.GetComponent<RectTransform>();
        backRt.anchorMin = new Vector2(0.5f, 0f);
        backRt.anchorMax = new Vector2(0.5f, 0f);
        backRt.pivot = new Vector2(0.5f, 0f);
        backRt.anchoredPosition = new Vector2(0f, 34f);
        backRt.sizeDelta = new Vector2(280f, 58f);

        // 5. Fullscreen Black Fade Overlay (topmost)
        GameObject fadeGo = CreateUiChild("FadeOverlay", canvasGo.transform);
        StretchFull(fadeGo.GetComponent<RectTransform>());
        Image fadeImg = fadeGo.AddComponent<Image>();
        fadeImg.color = Color.black;
        fadeImg.raycastTarget = true;
        CanvasGroup fadeGroup = fadeGo.AddComponent<CanvasGroup>();
        fadeGroup.alpha = 1f;

        // 6. Audio Sources
        GameObject audioRoot = new GameObject("MenuAudio");
        AudioSource musicSrc = audioRoot.AddComponent<AudioSource>();
        musicSrc.clip = menuMusic;
        musicSrc.loop = true;
        musicSrc.playOnAwake = false;
        musicSrc.spatialBlend = 0f;

        AudioSource ambSrc = audioRoot.AddComponent<AudioSource>();
        ambSrc.clip = humAmbience;
        ambSrc.loop = true;
        ambSrc.playOnAwake = false;
        ambSrc.spatialBlend = 0f;

        AudioSource sfxSrc = audioRoot.AddComponent<AudioSource>();
        sfxSrc.loop = false;
        sfxSrc.playOnAwake = false;
        sfxSrc.spatialBlend = 0f;

        // 7. Wire Controllers
        GameObject managerGo = new GameObject("MainMenuController");
        MainMenuController ctrl = managerGo.AddComponent<MainMenuController>();
        SerializedObject ctrlSo = new SerializedObject(ctrl);
        ctrlSo.FindProperty("gameplaySceneName").stringValue = "SampleScene";
        ctrlSo.FindProperty("fadeOverlay").objectReferenceValue = fadeGroup;
        ctrlSo.FindProperty("videoPlayer").objectReferenceValue = vp;
        ctrlSo.FindProperty("videoSurface").objectReferenceValue = videoRaw;
        ctrlSo.FindProperty("musicSource").objectReferenceValue = musicSrc;
        ctrlSo.FindProperty("ambienceSource").objectReferenceValue = ambSrc;
        ctrlSo.FindProperty("sfxSource").objectReferenceValue = sfxSrc;
        ctrlSo.FindProperty("hoverClip").objectReferenceValue = hoverClip;
        ctrlSo.FindProperty("clickClip").objectReferenceValue = clickClip;
        ctrlSo.FindProperty("mainPanel").objectReferenceValue = mainGroup;
        ctrlSo.FindProperty("optionsPanel").objectReferenceValue = optGroup;
        ctrlSo.FindProperty("startButton").objectReferenceValue = startBtn;
        ctrlSo.FindProperty("optionsButton").objectReferenceValue = optionsBtn;
        ctrlSo.FindProperty("quitButton").objectReferenceValue = quitBtn;
        ctrlSo.FindProperty("optionsBackButton").objectReferenceValue = backBtn;
        ctrlSo.FindProperty("masterSlider").objectReferenceValue = masterSlider;
        ctrlSo.FindProperty("masterValueText").objectReferenceValue = masterVal;
        ctrlSo.FindProperty("musicSlider").objectReferenceValue = musicSlider;
        ctrlSo.FindProperty("musicValueText").objectReferenceValue = musicVal;
        ctrlSo.FindProperty("sfxSlider").objectReferenceValue = sfxSlider;
        ctrlSo.FindProperty("sfxValueText").objectReferenceValue = sfxVal;
        ctrlSo.FindProperty("sensitivitySlider").objectReferenceValue = sensSlider;
        ctrlSo.FindProperty("sensitivityValueText").objectReferenceValue = sensVal;
        ctrlSo.FindProperty("fullscreenToggle").objectReferenceValue = fullscreenToggle;
        ctrlSo.ApplyModifiedPropertiesWithoutUndo();

        // Wire menuController ref on every MenuButtonEffects
        foreach (MenuButtonEffects mbe in canvasGo.GetComponentsInChildren<MenuButtonEffects>(true))
        {
            SerializedObject mbeSo = new SerializedObject(mbe);
            mbeSo.FindProperty("menuController").objectReferenceValue = ctrl;
            mbeSo.ApplyModifiedPropertiesWithoutUndo();
        }

        BackroomsMenuAtmosphere atmo = managerGo.AddComponent<BackroomsMenuAtmosphere>();
        SerializedObject atmoSo = new SerializedObject(atmo);
        atmoSo.FindProperty("grainOverlay").objectReferenceValue = grainRaw;
        atmoSo.FindProperty("flickerOverlay").objectReferenceValue = flickerImg;
        atmoSo.FindProperty("titleGlowGraphic").objectReferenceValue = mainTitle;
        atmoSo.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, MainMenuScenePath);
    }

    private static void WireGameplayScene(string scenePath, bool addGameplayFadeIn, bool removeInactiveCapsule)
    {
        if (!File.Exists(scenePath)) return;

        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        if (removeInactiveCapsule)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == "PlayerCapsule" && !root.activeSelf)
                {
                    Object.DestroyImmediate(root);
                }
            }
        }

        GameObject runner = GameObject.Find("runner");
        if (runner != null)
        {
            PlayerAudio pa = runner.GetComponent<PlayerAudio>();
            if (pa == null)
            {
                pa = runner.AddComponent<PlayerAudio>();
            }

            List<AudioClip> footsteps = new List<AudioClip>();
            for (int i = 1; i <= 10; i++)
            {
                string clipPath = $"Assets/Starter Assets/Runtime/ThirdPersonController/Character/Sfx/Player_Footstep_{i:00}.wav";
                AudioClip c = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
                if (c != null) footsteps.Add(c);
            }

            AudioClip jumpClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Player/Player_Jump.wav");
            AudioClip dashJumpClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Player/Player_DashJump.wav");
            AudioClip landClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Starter Assets/Runtime/ThirdPersonController/Character/Sfx/Player_Land.wav");
            AudioClip heavyLandClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Player/Player_LandHeavy.wav");
            AudioClip inhaleClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Player/Breath_Inhale.wav");
            AudioClip exhaleClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Player/Breath_Exhale.wav");
            AudioClip heavyBreathClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Player/Breath_Heavy.wav");

            SerializedObject paSo = new SerializedObject(pa);
            paSo.FindProperty("playerController").objectReferenceValue = runner.GetComponent<PlayerController>();
            paSo.FindProperty("playerStamina").objectReferenceValue = runner.GetComponent<PlayerStamina>();

            SerializedProperty fsProp = paSo.FindProperty("footstepClips");
            fsProp.arraySize = footsteps.Count;
            for (int i = 0; i < footsteps.Count; i++)
            {
                fsProp.GetArrayElementAtIndex(i).objectReferenceValue = footsteps[i];
            }

            paSo.FindProperty("jumpClip").objectReferenceValue = jumpClip;
            paSo.FindProperty("dashJumpClip").objectReferenceValue = dashJumpClip;
            paSo.FindProperty("landClip").objectReferenceValue = landClip;
            paSo.FindProperty("heavyLandClip").objectReferenceValue = heavyLandClip;
            paSo.FindProperty("breathInhaleClip").objectReferenceValue = inhaleClip;
            paSo.FindProperty("breathExhaleClip").objectReferenceValue = exhaleClip;
            paSo.FindProperty("breathHeavyClip").objectReferenceValue = heavyBreathClip;
            paSo.ApplyModifiedPropertiesWithoutUndo();
        }

        if (addGameplayFadeIn)
        {
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas != null && canvas.GetComponentInChildren<GameplayFadeIn>(true) == null)
            {
                GameObject fadeGo = CreateUiChild("GameplayFadeOverlay", canvas.transform);
                StretchFull(fadeGo.GetComponent<RectTransform>());
                fadeGo.transform.SetAsLastSibling();
                Image img = fadeGo.AddComponent<Image>();
                img.color = Color.black;
                img.raycastTarget = false;
                CanvasGroup cg = fadeGo.AddComponent<CanvasGroup>();
                cg.alpha = 0f;
                cg.blocksRaycasts = false;
                GameplayFadeIn fader = fadeGo.AddComponent<GameplayFadeIn>();
                SerializedObject fSo = new SerializedObject(fader);
                fSo.FindProperty("fadeGroup").objectReferenceValue = cg;
                fSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, scenePath);
    }

    private static void UpdateBuildSettings()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MainMenuScenePath, true),
            new EditorBuildSettingsScene(SampleScenePath, true)
        };
    }

    private static GameObject CreateUiChild(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static Text CreateText(string name, Transform parent, Font font, string content, int size, Color color, TextAnchor alignment)
    {
        GameObject go = CreateUiChild(name, parent);
        Text t = go.AddComponent<Text>();
        t.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.text = content;
        t.fontSize = size;
        t.color = color;
        t.alignment = alignment;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    private static Button CreateMenuButton(string name, string subtitleTag, string labelText, Transform parent, Sprite bgSprite, Font font)
    {
        GameObject go = CreateUiChild(name, parent);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(400f, 68f);

        Image bg = go.AddComponent<Image>();
        bg.sprite = bgSprite;
        bg.type = Image.Type.Sliced;
        bg.color = new Color(0.08f, 0.075f, 0.06f, 0.72f);

        Button btn = go.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = bg;

        GameObject barGo = CreateUiChild("AccentBar", go.transform);
        RectTransform barRt = barGo.GetComponent<RectTransform>();
        barRt.anchorMin = new Vector2(0f, 0.14f);
        barRt.anchorMax = new Vector2(0f, 0.86f);
        barRt.pivot = new Vector2(0f, 0.5f);
        barRt.anchoredPosition = new Vector2(8f, 0f);
        barRt.sizeDelta = new Vector2(4f, 0f);
        Image barImg = barGo.AddComponent<Image>();
        barImg.color = new Color(0.78f, 0.66f, 0.34f, 0.35f);
        barImg.raycastTarget = false;

        Text label = CreateText("Label", go.transform, font, labelText, 27, new Color(0.84f, 0.80f, 0.68f, 1f), TextAnchor.MiddleLeft);
        label.fontStyle = FontStyle.Bold;
        RectTransform labelRt = label.rectTransform;
        labelRt.anchorMin = Vector2.zero;
        labelRt.anchorMax = Vector2.one;
        labelRt.offsetMin = new Vector2(28f, 14f);
        labelRt.offsetMax = new Vector2(-20f, -4f);

        Text sub = CreateText("Tag", go.transform, font, subtitleTag, 13, new Color(0.76f, 0.68f, 0.44f, 0.65f), TextAnchor.LowerLeft);
        RectTransform subRt = sub.rectTransform;
        subRt.anchorMin = Vector2.zero;
        subRt.anchorMax = Vector2.one;
        subRt.offsetMin = new Vector2(28f, 7f);
        subRt.offsetMax = new Vector2(-20f, -28f);

        MenuButtonEffects mbe = go.AddComponent<MenuButtonEffects>();
        SerializedObject mbeSo = new SerializedObject(mbe);
        mbeSo.FindProperty("backgroundImage").objectReferenceValue = bg;
        mbeSo.FindProperty("accentBar").objectReferenceValue = barImg;
        mbeSo.FindProperty("label").objectReferenceValue = label;
        mbeSo.ApplyModifiedPropertiesWithoutUndo();

        return btn;
    }

    private static (Slider, Text) CreateOptionSlider(
        string rowName, string titleText, float min, float max, float defaultVal,
        Transform parent, Font uiFont, Font monoFont, Sprite fillSprite, Sprite knobSprite)
    {
        GameObject row = CreateUiChild(rowName, parent);
        row.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 64f);

        Text title = CreateText("Title", row.transform, uiFont, titleText, 21, new Color(0.88f, 0.84f, 0.72f, 1f), TextAnchor.UpperLeft);
        title.rectTransform.anchorMin = new Vector2(0f, 1f);
        title.rectTransform.anchorMax = new Vector2(0.75f, 1f);
        title.rectTransform.pivot = new Vector2(0f, 1f);
        title.rectTransform.anchoredPosition = Vector2.zero;
        title.rectTransform.sizeDelta = new Vector2(0f, 28f);

        Text valText = CreateText("ValueText", row.transform, monoFont, "100%", 20, new Color(0.95f, 0.85f, 0.50f, 1f), TextAnchor.UpperRight);
        valText.rectTransform.anchorMin = new Vector2(0.75f, 1f);
        valText.rectTransform.anchorMax = new Vector2(1f, 1f);
        valText.rectTransform.pivot = new Vector2(1f, 1f);
        valText.rectTransform.anchoredPosition = Vector2.zero;
        valText.rectTransform.sizeDelta = new Vector2(0f, 28f);

        GameObject sliderGo = CreateUiChild("Slider", row.transform);
        RectTransform sRt = sliderGo.GetComponent<RectTransform>();
        sRt.anchorMin = new Vector2(0f, 0f);
        sRt.anchorMax = new Vector2(1f, 0f);
        sRt.pivot = new Vector2(0.5f, 0f);
        sRt.anchoredPosition = new Vector2(0f, 4f);
        sRt.sizeDelta = new Vector2(0f, 26f);

        Slider slider = sliderGo.AddComponent<Slider>();
        slider.minValue = min;
        slider.maxValue = max;
        slider.value = defaultVal;

        GameObject bg = CreateUiChild("Background", sliderGo.transform);
        RectTransform bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 0.35f);
        bgRt.anchorMax = new Vector2(1f, 0.65f);
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        Image bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0.18f, 0.17f, 0.14f, 0.9f);

        GameObject fillArea = CreateUiChild("Fill Area", sliderGo.transform);
        RectTransform faRt = fillArea.GetComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0f, 0.35f);
        faRt.anchorMax = new Vector2(1f, 0.65f);
        faRt.offsetMin = new Vector2(0f, 0f);
        faRt.offsetMax = new Vector2(0f, 0f);

        GameObject fill = CreateUiChild("Fill", fillArea.transform);
        StretchFull(fill.GetComponent<RectTransform>());
        Image fillImg = fill.AddComponent<Image>();
        fillImg.sprite = fillSprite;
        fillImg.color = Color.white;
        slider.fillRect = fillImg.rectTransform;

        GameObject handleArea = CreateUiChild("Handle Slide Area", sliderGo.transform);
        StretchFull(handleArea.GetComponent<RectTransform>());

        GameObject handle = CreateUiChild("Handle", handleArea.transform);
        RectTransform handleRt = handle.GetComponent<RectTransform>();
        handleRt.sizeDelta = new Vector2(22f, 22f);
        Image handleImg = handle.AddComponent<Image>();
        handleImg.sprite = knobSprite;
        handleImg.color = Color.white;
        slider.handleRect = handleRt;
        slider.targetGraphic = handleImg;

        return (slider, valText);
    }

    private static Toggle CreateOptionToggle(string rowName, string titleText, Transform parent, Font uiFont, Sprite boxSprite)
    {
        GameObject row = CreateUiChild(rowName, parent);
        row.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 44f);

        Text title = CreateText("Title", row.transform, uiFont, titleText, 21, new Color(0.88f, 0.84f, 0.72f, 1f), TextAnchor.MiddleLeft);
        StretchFull(title.rectTransform);

        GameObject toggleGo = CreateUiChild("Toggle", row.transform);
        RectTransform tRt = toggleGo.GetComponent<RectTransform>();
        tRt.anchorMin = new Vector2(1f, 0.5f);
        tRt.anchorMax = new Vector2(1f, 0.5f);
        tRt.pivot = new Vector2(1f, 0.5f);
        tRt.anchoredPosition = Vector2.zero;
        tRt.sizeDelta = new Vector2(36f, 36f);

        Image bgImg = toggleGo.AddComponent<Image>();
        bgImg.sprite = boxSprite;
        bgImg.type = Image.Type.Sliced;
        bgImg.color = new Color(0.22f, 0.20f, 0.16f, 1f);

        GameObject checkGo = CreateUiChild("Checkmark", toggleGo.transform);
        RectTransform cRt = checkGo.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0.2f, 0.2f);
        cRt.anchorMax = new Vector2(0.8f, 0.8f);
        cRt.offsetMin = Vector2.zero;
        cRt.offsetMax = Vector2.zero;
        Image checkImg = checkGo.AddComponent<Image>();
        checkImg.color = new Color(0.95f, 0.84f, 0.45f, 1f);

        Toggle toggle = toggleGo.AddComponent<Toggle>();
        toggle.targetGraphic = bgImg;
        toggle.graphic = checkImg;
        toggle.isOn = Screen.fullScreen;
        return toggle;
    }
}
