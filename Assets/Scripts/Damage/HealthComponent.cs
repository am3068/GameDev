using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HealthComponent : MonoBehaviour, IDamageable, IHealable
{
    public event Action<int> OnTakeDamage;
    public event Action<int> OnHeal;
    public event Action<int> OnDied;
    
    public void TakeDamage(DamageInfo damageInfo)
    {
        // TODO Implement
        throw new NotImplementedException("The method is not implemented.");
        
        OnTakeDamage?.Invoke(damageInfo.amount);
    }

    public void Heal(int healAmount)
    {
        // TODO Implement
        throw new NotImplementedException("The method is not implemented.");
        
        OnHeal?.Invoke(healAmount);
    }
    
    
}
