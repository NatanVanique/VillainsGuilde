using TMPro;
using UnityEngine;
using UnityEngine.Localization;

public sealed class RewardIcon_Element : MonoBehaviour
{
    [SerializeField] private UnityEngine.UI.Image iconImage;
    [SerializeField] private TMP_Text rewardText;
    [SerializeField] private Sprite reputationXpIcon;
    [SerializeField] private Sprite characterXpIcon;
    [SerializeField] private Sprite coinsIcon;
    [SerializeField] private Sprite characterIcon;
    [SerializeField] private DescriptionHoverTooltip tooltip;
    [SerializeField] private LocalizedString reputationXpTooltip;
    [SerializeField] private LocalizedString characterXpTooltip;
    [SerializeField] private LocalizedString coinsTooltip;
    [SerializeField] private LocalizedString characterTooltip;

    public enum RewardType
    {
        ReputationXp,
        CharacterXp,
        Coins,
        Character
    }

    public void SetReward(RewardType type, string text)
    {
        var (sprite, tooltipText) = type switch
        {
            RewardType.ReputationXp => (reputationXpIcon, reputationXpTooltip),
            RewardType.CharacterXp => (characterXpIcon, characterXpTooltip),
            RewardType.Coins => (coinsIcon, coinsTooltip),
            RewardType.Character => (characterIcon, characterTooltip),
            _ => (iconImage.sprite, null)
        };

        iconImage.sprite = sprite;
        tooltip.SetText(tooltipText);
        rewardText.text = text;
    }
}
