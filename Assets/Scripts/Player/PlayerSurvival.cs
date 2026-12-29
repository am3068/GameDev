using System;
using UnityEngine;
using UnityEngine.InputSystem;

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
    private CraftingSystem crafting;
    private float shieldRemaining;
    private float shieldCapacity;
    private float shieldEndsAt;
    private float shieldReadyAt;
    private const float ShieldDuration = 10f;
    private const float ShieldCooldown = 30f;

    // Values available to the UI, inventory and enemy AI.
    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public float CurrentHunger => currentHunger;
    public float MaxHunger => maxHunger;
    public bool IsDead => isDead;
    public float ShieldRemaining => isDead ? 0f : shieldRemaining;
    public float ShieldFraction => shieldCapacity > 0f ? ShieldRemaining / shieldCapacity : 0f;
    public Color ShieldTint { get; private set; }
    public float ShieldCooldownRemaining => isDead ? 0f : Mathf.Max(0f, shieldReadyAt - Time.time);

    private void Start()
    {
        currentHealth = maxHealth;
        currentHunger = maxHunger;
        crafting = GetComponent<CraftingSystem>();
    }

    private void Update()
    {
        if (isDead)
            return;

        UpdateArmourShield();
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
            ApplyHealthDamage(starvationDamagePerSecond * Time.deltaTime);
    }

    public void TakeDamage(float amount)
    {
        if (isDead || amount <= 0f) return;

        var armour = crafting ? crafting.CurrentArmour : null;
        if (armour) amount *= armour.damageTakenMultiplier;
        if (shieldRemaining > 0f)
        {
            CheckShield(armour);
            float absorbed = Mathf.Min(shieldRemaining, amount);
            shieldRemaining -= absorbed;
            amount -= absorbed;
            if (absorbed > 0f && shieldRemaining == 0f) EndShield(Time.time);
        }
        ApplyHealthDamage(amount);
    }

    private void UpdateArmourShield()
    {
        bool activate = Time.timeScale > 0f && Cursor.lockState == CursorLockMode.Locked &&
            !CraftingMenu.IsOpen && Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame;
        if (!activate && shieldRemaining <= 0f) return;

        var armour = crafting ? crafting.CurrentArmour : null;
        CheckShield(armour);
        if (!activate || !armour || armour.shieldCapacity <= 0f || shieldRemaining > 0f) return;

        if (Time.time < shieldReadyAt) return;

        shieldCapacity = shieldRemaining = armour.shieldCapacity;
        ShieldTint = armour.shieldTint;
        shieldEndsAt = Time.time + ShieldDuration;
        if (TryGetComponent<CraftingMenu>(out var menu)) menu.ShowMessage("Shield activated");
    }

    private void CheckShield(EquipmentItemData armour)
    {
        if (shieldRemaining <= 0f) return;
        if (Time.time >= shieldEndsAt) EndShield(shieldEndsAt);
        else if (!armour) EndShield(Time.time);
    }

    private void EndShield(float endedAt)
    {
        shieldRemaining = 0f;
        shieldReadyAt = endedAt + ShieldCooldown;
    }

    private void ApplyHealthDamage(float amount)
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
