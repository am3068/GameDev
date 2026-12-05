using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public struct DamageInfo
{
    public enum DamageType { Melee, Ranged, Axe, Pickaxe, Starvation }
    public DamageType type;
    
    public int amount;
    public GameObject instigator;
    public Vector3 hitPoint, hitDirection;
}
