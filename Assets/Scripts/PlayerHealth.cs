using UnityEngine;
using UnityEngine.UI;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private Slider healthBar;
    [SerializeField] private float maxHealth = 100f;

    private float currentHealth;

    public bool IsDead { get; private set; }

    private void Start()
    {
        currentHealth = maxHealth;
        healthBar.minValue = 0f;
        healthBar.maxValue = maxHealth;
        healthBar.value = currentHealth;
    }

    private void Update()
    {
        // TEMPORARY test: press K to take 10 damage. We'll delete this later.
        if (Input.GetKeyDown(KeyCode.K))
        {
            TakeDamage(10f);
        }
    }

    public void TakeDamage(float amount)
    {
        if (IsDead) return;

        currentHealth = Mathf.Clamp(currentHealth - amount, 0f, maxHealth);
        healthBar.value = currentHealth;

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    public void Heal(float amount)
    {
        if (IsDead) return;

        currentHealth = Mathf.Clamp(currentHealth + amount, 0f, maxHealth);
        healthBar.value = currentHealth;
    }

    private void Die()
    {
        IsDead = true;
        Debug.Log("Player died");
        GetComponent<PlayerController>().enabled = false;
    }
}