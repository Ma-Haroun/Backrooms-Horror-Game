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

    private void Start()
    {
        currentStamina = maxStamina;
        staminaBar.minValue = 0f;
        staminaBar.maxValue = maxStamina;
        staminaBar.value = currentStamina;
    }

    private void Update()
    {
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
        staminaBar.value = currentStamina;
    }
}