using UnityEngine;

[CreateAssetMenu(fileName = "NewSurvivalItem", menuName = "Scriptable Objects/Survival Item Data")]
public class SurvivalItemData : ItemData
{
    [Header("Survival Item Data")]
    public float healthRestore;
    public float hungerRestore;
}