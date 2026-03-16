using System;
using UnityEngine;

[DisallowMultipleComponent]
public class Health : MonoBehaviour
{
    [SerializeField] private int maxHealth = 1;
    [SerializeField] private float invincibilityDuration;
    [SerializeField] private float startInvulnerableDuration;

    private int currentHealth;
    private float invincibilityTimer;
    private float damageEnabledTime;
    private bool isDead;
    private bool initialized;

    public event Action<int, int> Damaged;
    public event Action<int, int> Healed;
    public event Action Died;

    public int MaxHealth => maxHealth;
    public int CurrentHealth => currentHealth;
    public bool IsDead => isDead;
    public bool IsInvincible => !isDead && (invincibilityTimer > 0f || Time.time < damageEnabledTime);

    void Awake()
    {
        InitializeIfNeeded();
    }

    void Update()
    {
        if (invincibilityTimer > 0f)
            invincibilityTimer -= Time.deltaTime;
    }

    public void Configure(int newMaxHealth, float newInvincibilityDuration = 0f, float newStartInvulnerableDuration = 0f)
    {
        maxHealth = Mathf.Max(1, newMaxHealth);
        invincibilityDuration = Mathf.Max(0f, newInvincibilityDuration);
        startInvulnerableDuration = Mathf.Max(0f, newStartInvulnerableDuration);
        currentHealth = maxHealth;
        invincibilityTimer = 0f;
        damageEnabledTime = Time.time + startInvulnerableDuration;
        isDead = false;
        initialized = true;
    }

    public bool TryTakeDamage(int amount)
    {
        InitializeIfNeeded();

        if (isDead || amount <= 0 || IsInvincible)
            return false;

        currentHealth = Mathf.Max(0, currentHealth - amount);
        invincibilityTimer = invincibilityDuration;
        Damaged?.Invoke(amount, currentHealth);

        if (currentHealth > 0)
            return true;

        Kill();
        return true;
    }

    public int Heal(int amount)
    {
        InitializeIfNeeded();

        if (isDead || amount <= 0 || currentHealth >= maxHealth)
            return 0;

        int previousHealth = currentHealth;
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        int healedAmount = currentHealth - previousHealth;
        Healed?.Invoke(healedAmount, currentHealth);
        return healedAmount;
    }

    public void Kill()
    {
        InitializeIfNeeded();

        if (isDead)
            return;

        currentHealth = 0;
        isDead = true;
        invincibilityTimer = 0f;
        Died?.Invoke();
    }

    private void InitializeIfNeeded()
    {
        if (initialized)
            return;

        maxHealth = Mathf.Max(1, maxHealth);
        currentHealth = maxHealth;
        damageEnabledTime = Time.time + Mathf.Max(0f, startInvulnerableDuration);
        initialized = true;
    }
}
