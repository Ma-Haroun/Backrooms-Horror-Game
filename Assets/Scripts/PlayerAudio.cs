using UnityEngine;

/// <summary>
/// Plays synchronized walking/sprinting footsteps, jump, Dash Jump, landing,
/// and stamina-driven breathing SFX for the runner character.
/// </summary>
public class PlayerAudio : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerStamina playerStamina;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource breathSource;

    [Header("Footstep Clips")]
    [SerializeField] private AudioClip[] footstepClips;
    [SerializeField] private float walkStepInterval = 0.52f;
    [SerializeField] private float sprintStepInterval = 0.30f;
    [SerializeField] [Range(0f, 1f)] private float walkStepVolume = 0.38f;
    [SerializeField] [Range(0f, 1f)] private float sprintStepVolume = 0.72f;

    [Header("Jump & Landing Clips")]
    [SerializeField] private AudioClip jumpClip;
    [SerializeField] private AudioClip dashJumpClip;
    [SerializeField] private AudioClip landClip;
    [SerializeField] private AudioClip heavyLandClip;
    [SerializeField] [Range(0f, 1f)] private float jumpVolume = 0.65f;
    [SerializeField] [Range(0f, 1f)] private float dashJumpVolume = 0.85f;
    [SerializeField] [Range(0f, 1f)] private float landVolume = 0.60f;
    [SerializeField] [Range(0f, 1f)] private float heavyLandVolume = 0.82f;

    [Header("Breathing Clips")]
    [SerializeField] private AudioClip breathInhaleClip;
    [SerializeField] private AudioClip breathExhaleClip;
    [SerializeField] private AudioClip breathHeavyClip;
    [SerializeField] [Range(0f, 1f)] private float maxBreathVolume = 0.38f;

    private float stepTimer;
    private bool wasMovingGrounded;
    private int lastFootstepIndex = -1;
    private float exertionTimer;
    private float breathCooldown;
    private bool nextBreathInhale = true;

    public int FootstepsPlayedCount { get; private set; }
    public int JumpsPlayedCount { get; private set; }
    public int DashJumpsPlayedCount { get; private set; }
    public int LandingsPlayedCount { get; private set; }
    public int BreathsPlayedCount { get; private set; }

    private void Awake()
    {
        if (playerController == null) playerController = GetComponent<PlayerController>();
        if (playerStamina == null) playerStamina = GetComponent<PlayerStamina>();

        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;
        }
        if (breathSource == null)
        {
            breathSource = gameObject.AddComponent<AudioSource>();
            breathSource.playOnAwake = false;
            breathSource.spatialBlend = 0f;
        }
    }

    private void OnEnable()
    {
        if (playerController != null)
        {
            playerController.OnJumped += HandleJump;
            playerController.OnDashJumped += HandleDashJump;
            playerController.OnLanded += HandleLand;
        }
    }

    private void OnDisable()
    {
        if (playerController != null)
        {
            playerController.OnJumped -= HandleJump;
            playerController.OnDashJumped -= HandleDashJump;
            playerController.OnLanded -= HandleLand;
        }
    }

    private void Update()
    {
        if (playerController == null) return;

        UpdateFootsteps();
        UpdateBreathing();
    }

    private void UpdateFootsteps()
    {
        bool movingGrounded = playerController.IsGrounded && playerController.IsMoving && playerController.HorizontalSpeed > 0.5f;
        if (!movingGrounded)
        {
            wasMovingGrounded = false;
            stepTimer = 0f;
            return;
        }

        if (!wasMovingGrounded)
        {
            wasMovingGrounded = true;
            stepTimer = 0.08f; // Immediate tactile first step when starting to move
        }

        stepTimer -= Time.deltaTime;
        if (stepTimer <= 0f)
        {
            PlayFootstep(playerController.IsSprinting);
            stepTimer = playerController.IsSprinting ? sprintStepInterval : walkStepInterval;
        }
    }

    private void UpdateBreathing()
    {
        if (playerController.IsSprinting)
        {
            BoostExertion(2.6f);
        }

        if (exertionTimer > 0f)
        {
            exertionTimer = Mathf.Max(0f, exertionTimer - Time.deltaTime);
        }

        float staminaNorm = playerStamina != null ? playerStamina.StaminaNormalized : 1f;
        bool exhausted = playerStamina != null && playerStamina.IsExhausted;
        float fatigue = Mathf.Clamp01((0.75f - staminaNorm) / 0.75f);
        if (exertionTimer > 0f)
        {
            fatigue = Mathf.Max(fatigue, 0.35f * (exertionTimer / 2.6f));
        }

        if (fatigue <= 0.08f && !exhausted)
        {
            breathCooldown = 0.25f;
            return;
        }

        breathCooldown -= Time.deltaTime;
        if (breathCooldown > 0f || (breathSource != null && breathSource.isPlaying)) return;

        AudioClip clip = null;
        if (exhausted || fatigue > 0.65f)
        {
            clip = breathHeavyClip != null ? breathHeavyClip : breathExhaleClip;
        }
        else
        {
            clip = nextBreathInhale ? breathInhaleClip : breathExhaleClip;
            nextBreathInhale = !nextBreathInhale;
        }

        if (clip != null && breathSource != null)
        {
            float vol = maxBreathVolume * Mathf.Clamp(fatigue, 0.25f, 1f) * GameAudioSettings.SfxVolume;
            breathSource.pitch = exhausted ? Random.Range(1.06f, 1.15f) : Random.Range(0.95f, 1.04f);
            breathSource.PlayOneShot(clip, vol);
            BreathsPlayedCount++;
        }

        breathCooldown = Mathf.Lerp(1.1f, 0.42f, fatigue);
    }

    private void BoostExertion(float seconds)
    {
        if (exertionTimer < seconds) exertionTimer = seconds;
    }

    private void PlayFootstep(bool sprinting)
    {
        if (sfxSource == null || footstepClips == null || footstepClips.Length == 0) return;

        int index = Random.Range(0, footstepClips.Length);
        if (footstepClips.Length > 1 && index == lastFootstepIndex)
        {
            index = (index + 1) % footstepClips.Length;
        }
        lastFootstepIndex = index;

        AudioClip clip = footstepClips[index];
        if (clip == null) return;

        float volume = (sprinting ? sprintStepVolume : walkStepVolume) * GameAudioSettings.SfxVolume;
        sfxSource.pitch = sprinting ? Random.Range(1.03f, 1.14f) : Random.Range(0.90f, 0.99f);
        sfxSource.PlayOneShot(clip, volume);
        FootstepsPlayedCount++;
    }

    private void HandleJump()
    {
        if (sfxSource != null && jumpClip != null)
        {
            sfxSource.pitch = Random.Range(0.95f, 1.06f);
            sfxSource.PlayOneShot(jumpClip, jumpVolume * GameAudioSettings.SfxVolume);
            JumpsPlayedCount++;
        }
    }

    private void HandleDashJump()
    {
        BoostExertion(2.6f);
        if (sfxSource != null && dashJumpClip != null)
        {
            sfxSource.pitch = Random.Range(0.97f, 1.05f);
            sfxSource.PlayOneShot(dashJumpClip, dashJumpVolume * GameAudioSettings.SfxVolume);
            DashJumpsPlayedCount++;
        }
        else
        {
            HandleJump();
        }
    }

    private void HandleLand(bool heavy)
    {
        if (sfxSource == null) return;

        AudioClip clip = heavy && heavyLandClip != null ? heavyLandClip : landClip;
        if (clip == null) return;

        float vol = (heavy ? heavyLandVolume : landVolume) * GameAudioSettings.SfxVolume;
        sfxSource.pitch = heavy ? Random.Range(0.90f, 0.98f) : Random.Range(0.95f, 1.05f);
        sfxSource.PlayOneShot(clip, vol);
        LandingsPlayedCount++;
    }
}
