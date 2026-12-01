using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private Slider healthBar;
    [SerializeField] private float maxHealth = 100f;

    private float currentHealth;

    public bool IsDead { get; private set; }

    private void Awake()
    {
        if (healthBar == null)
        {
            GameObject barObj = GameObject.Find("HealthBar");
            if (barObj != null)
            {
                healthBar = barObj.GetComponent<Slider>();
            }
        }
    }

    private void Start()
    {
        currentHealth = maxHealth;

        if (healthBar != null)
        {
            healthBar.minValue = 0f;
            healthBar.maxValue = maxHealth;
            healthBar.value = currentHealth;
        }
        else
        {
            Debug.LogWarning("PlayerHealth: healthBar Slider is not assigned.", this);
        }
    }

    private void Update()
    {
        // TEMPORARY test: press K to take 10 damage. We'll delete this later.
        bool damageKeyPressed = false;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            damageKeyPressed = Keyboard.current.kKey.wasPressedThisFrame;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        damageKeyPressed = Input.GetKeyDown(KeyCode.K);
#endif
        if (damageKeyPressed)
        {
            TakeDamage(10f);
        }
    }

    public void TakeDamage(float amount)
    {
        if (IsDead) return;

        currentHealth = Mathf.Clamp(currentHealth - amount, 0f, maxHealth);
        if (healthBar != null)
        {
            healthBar.value = currentHealth;
        }

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    public void Heal(float amount)
    {
        if (IsDead) return;

        currentHealth = Mathf.Clamp(currentHealth + amount, 0f, maxHealth);
        if (healthBar != null)
        {
            healthBar.value = currentHealth;
        }
    }

    private void Die()
    {
        IsDead = true;
        Debug.Log("Player died");
        PlayerController controller = GetComponent<PlayerController>();
        if (controller != null)
        {
            controller.enabled = false;
        }
    }
}