using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public struct DamageInfo
{
    float Amount;
    DamageType Type;
    GameObject Instigator;
    Vector3 HitPoint,HitDirection;
    enum DamageType { Melee, Ranged, Axe, Pickaxe }
}
