using UnityEngine;
using UnityEngine.UI;

public class PlayerStamina : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [SerializeField] private Slider staminaBar;

    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float drainRate = 20f;
    [SerializeField] private float regenRate = 15f;
    [SerializeField] private float regenDelay = 1f;
    [SerializeField] private float minToSprint = 15f;

    private float currentStamina;
    private float regenTimer;
    private bool exhausted;

    public float CurrentStamina => currentStamina;
    public float MaxStamina => maxStamina;
    public float StaminaNormalized => maxStamina > 0f ? currentStamina / maxStamina : 1f;
    public bool IsExhausted => exhausted;

    private void Awake()
    {
        if (player == null)
        {
            player = GetComponent<PlayerController>();
        }

        if (staminaBar == null)
        {
            GameObject barObj = GameObject.Find("StaminaBar");
            if (barObj != null)
            {
                staminaBar = barObj.GetComponent<Slider>();
            }
        }
    }

    private void Start()
    {
        currentStamina = maxStamina;

        if (player == null)
        {
            Debug.LogError("PlayerStamina: PlayerController reference is missing!", this);
        }

        if (staminaBar != null)
        {
            staminaBar.minValue = 0f;
            staminaBar.maxValue = maxStamina;
            staminaBar.value = currentStamina;
        }
        else
        {
            Debug.LogWarning("PlayerStamina: staminaBar Slider is not assigned.", this);
        }
    }

    private void Update()
    {
        if (player == null) return;

        if (player.IsSprinting)
        {
            currentStamina -= drainRate * Time.deltaTime;
            regenTimer = regenDelay;

            if (currentStamina <= 0f)
            {
                currentStamina = 0f;
                exhausted = true;
            }
        }
        else if (regenTimer > 0f)
        {
            regenTimer -= Time.deltaTime;
        }
        else
        {
            currentStamina += regenRate * Time.deltaTime;
        }

        currentStamina = Mathf.Clamp(currentStamina, 0f, maxStamina);

        if (exhausted && currentStamina >= minToSprint)
        {
            exhausted = false;
        }

        player.CanSprint = !exhausted;

        if (staminaBar != null)
        {
            staminaBar.value = currentStamina;
        }
    }

    public bool TryConsume(float amount)
    {
        if (exhausted || currentStamina < amount)
        {
            return false;
        }

        currentStamina = Mathf.Max(0f, currentStamina - amount);
        regenTimer = regenDelay;
        if (currentStamina <= 0f)
        {
            exhausted = true;
        }

        if (staminaBar != null)
        {
            staminaBar.value = currentStamina;
        }

        return true;
    }
}