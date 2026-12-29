
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerSurvivalUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerSurvival playerSurvival;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private Slider hungerSlider;
    [SerializeField] private GameObject shieldBadge;
    [SerializeField] private Image shieldRim;
    [SerializeField] private Image shieldFill;
    [SerializeField] private TMP_Text shieldLabel;
    [SerializeField] private TMP_Text shieldCooldownLabel;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private CanvasGroup gameOverCanvasGroup;

    [Header("Fade Transition")]
    [SerializeField] private float fadeDuration = 1.5f;

    private bool gameOverStarted;

    private void Start()
    {
        if (playerSurvival == null ||
            healthSlider == null ||
            hungerSlider == null ||
            gameOverPanel == null ||
            gameOverCanvasGroup == null)
        {
            Debug.LogError(
                "PlayerSurvivalUI: Assign all references in the Inspector."
            );
            enabled = false;
            return;
        }

        healthSlider.minValue = 0;
        healthSlider.maxValue = playerSurvival.MaxHealth;

        hungerSlider.minValue = 0;
        hungerSlider.maxValue = playerSurvival.MaxHunger;

        gameOverPanel.SetActive(false);
        gameOverCanvasGroup.alpha = 0f;

        UpdateBars();
    }

    private void Update()
    {
        UpdateBars();

        if (playerSurvival.IsDead && !gameOverStarted)
        {
            gameOverStarted = true;
            StartCoroutine(FadeToBlack());
        }
    }

    private void UpdateBars()
    {
        healthSlider.value = playerSurvival.CurrentHealth;
        hungerSlider.value = playerSurvival.CurrentHunger;

        if (!shieldBadge) return;
        bool shieldActive = playerSurvival.ShieldRemaining > 0f;
        float cooldown = playerSurvival.ShieldCooldownRemaining;
        bool showBadge = shieldActive || cooldown > 0f;
        if (shieldBadge.activeSelf != showBadge) shieldBadge.SetActive(showBadge);
        if (!showBadge) return;

        shieldRim.color = Color.Lerp(Color.black, playerSurvival.ShieldTint, .42f);
        shieldFill.color = playerSurvival.ShieldTint;
        shieldFill.enabled = shieldActive;
        shieldLabel.enabled = shieldActive;
        shieldCooldownLabel.enabled = !shieldActive;
        if (shieldActive)
        {
            shieldFill.fillAmount = playerSurvival.ShieldFraction;
            shieldLabel.SetText("{0}", Mathf.CeilToInt(playerSurvival.ShieldRemaining));
        }
        else
            shieldCooldownLabel.SetText("{0}s", Mathf.CeilToInt(cooldown));
    }
    // Death screen fade 
    private IEnumerator FadeToBlack()
    {
        gameOverPanel.SetActive(true);
        gameOverCanvasGroup.alpha = 0f;

        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            gameOverCanvasGroup.alpha =
                Mathf.Clamp01(elapsed / fadeDuration);

            yield return null;
        }

        gameOverCanvasGroup.alpha = 1f;
    }
}
