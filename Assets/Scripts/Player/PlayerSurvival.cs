using System;
using UnityEngine;

public class PlayerSurvival : MonoBehaviour
{
    public event Action<float> OnTakeDamage;
    public event Action<float> OnHeal;
    public event Action OnDied;
    public event Action OnHungerZero;
    public event Action<float> OnHungerRestored;
    
    [Header("Health")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float currentHealth;

    [Header("Hunger")]
    [SerializeField] private float maxHunger = 100f;
    [SerializeField] private float currentHunger;

    [Tooltip("How much hunger is lost per second.")]
    [SerializeField] private float hungerDrainPerSecond = 0.2f;

    [Tooltip("Health lost per second when hunger reaches zero.")]
    [SerializeField] private float starvationDamagePerSecond = 5f;

    private bool isDead;
    private bool isHungry;

    // Values available to the UI, inventory and enemy AI.
    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public float CurrentHunger => currentHunger;
    public float MaxHunger => maxHunger;
    public bool IsDead => isDead;

    private void Start()
    {
        currentHealth = maxHealth;
        currentHunger = maxHunger;
    }

    private void Update()
    {
        if (isDead)
            return;

        // Hunger decreases over time
        currentHunger = Mathf.Max(
            0f,
            currentHunger - hungerDrainPerSecond * Time.deltaTime
        );

        // Mark player as hungry once hunger reaches 0
        if (currentHunger <= 0f && !isHungry)
        {
            isHungry = true;
            OnHungerZero?.Invoke();
        }
        
        // Starvation damages player once hunger is 0
        if (isHungry)
            TakeDamage(starvationDamagePerSecond * Time.deltaTime);
    }

    public void TakeDamage(float amount)
    {
        if (isDead || amount <= 0f)
            return;
        
        // Store health before calculating damage to calculate difference
        float healthBeforeDamage = currentHealth;

        currentHealth = Mathf.Max(
            0f,
            currentHealth - amount
        );
        
        float damageTaken = healthBeforeDamage - currentHealth;

        if (currentHealth <= 0f)
            Die();
        
        OnTakeDamage?.Invoke(damageTaken);
    }

    public void RestoreHealth(float amount)
    {
        if (isDead || amount <= 0f)
            return;
        
        // Store health before calculating heal to calculate difference
        float healthBeforeHeal = currentHealth;

        currentHealth = Mathf.Min(
            maxHealth,
            currentHealth + amount
        );
        
        float healingDone = currentHealth - healthBeforeHeal;
        
        OnHeal?.Invoke(healingDone);
    }

    public void RestoreHunger(float amount)
    {
        if (isDead || amount <= 0f)
            return;
        
        // Store hunger before calculating feed to calculate difference
        float hungerBeforeRestore = currentHunger;

        currentHunger = Mathf.Min(
            maxHunger,
            currentHunger + amount
        );
        
        float feedAmount = currentHunger - hungerBeforeRestore;
        
        if (isHungry) 
            isHungry = false;
        
        OnHungerRestored?.Invoke(feedAmount);
    }

    private void Die()
    {
        isDead = true;
        
        OnDied?.Invoke();
        
        enabled = false;

        // stop player movement once dead
        PlayerController controller =
            GetComponent<PlayerController>();

        if (controller != null)
            controller.enabled = false;

        // release mouse
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Debug.Log("You have died...");
    }
}