using UnityEngine;

public class CrystalShard : MonoBehaviour
{
    public enum Kind { Snow, Desert, Volcano }

    public ItemData Item { get; private set; }

    public void SetKind(Kind kind)
    {
        Item = ItemCatalog.Current ? ItemCatalog.Current.FindItem(kind + " Crystal Shard") : null;
    }
}
