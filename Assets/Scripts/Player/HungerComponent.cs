using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HungerComponent : MonoBehaviour
{
    public event Action<int> OnHungerChange;
    public event Action<int> OnHungerZero;
    
    [SerializeField] private float maxHunger = 100f;
    [SerializeField] private float currentHunger;

    void RestoreHunger()
    {
        
    }
}
