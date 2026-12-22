using UnityEngine;
using UnityEngine.UI;

public sealed class UtilityWheelView : MonoBehaviour
{
    [SerializeField] private RectTransform wheel;
    [SerializeField] private RectTransform highlight;
    [SerializeField] private Image foodIcon;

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

    public void ShowFood(Sprite icon)
    {
        foodIcon.sprite = icon;
        foodIcon.enabled = icon != null;
    }
}
