using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class UtilityWheelView : MonoBehaviour
{
    [SerializeField] private RectTransform wheel;
    [SerializeField] private RectTransform highlight;
    [SerializeField] private Image[] icons;
    [SerializeField] private TMP_Text[] quantities;

    public Vector2 ScreenCentre => RectTransformUtility.WorldToScreenPoint(null,
        wheel.TransformPoint(wheel.rect.center));

    public float ScreenRadius => Vector2.Distance(ScreenCentre,
        RectTransformUtility.WorldToScreenPoint(null,
            wheel.TransformPoint(wheel.rect.center + Vector2.right * wheel.rect.width * .5f)));

    public void ShowSelection(int sector, float sectorAngle)
    {
        highlight.gameObject.SetActive(sector >= 0);
        if (sector >= 0)
            highlight.localRotation = Quaternion.Euler(0f, 0f, -sector * sectorAngle);
    }

    public void ShowSlot(int sector, Sprite icon, int count)
    {
        icons[sector].sprite = icon;
        icons[sector].enabled = icon != null;
        quantities[sector].enabled = count > 0;
        quantities[sector].text = count > 0 ? count.ToString() : "";
    }
}
