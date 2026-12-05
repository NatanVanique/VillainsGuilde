using System;
using System.Collections.Generic;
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

    private readonly List<(LocalizedString name, LocalizedString.ChangeHandler handler)> localizedNames = new();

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

    public void SetMonsterReward(IReadOnlyList<MonsterReferencer.Monsters> candidates)
    {
        SetReward(RewardType.Character, string.Empty);
        iconImage.rectTransform.anchoredPosition = new Vector2(0f, 23f);
        iconImage.rectTransform.sizeDelta = new Vector2(54f, 54f);

        RectTransform label = rewardText.rectTransform;
        label.anchorMin = Vector2.zero;
        label.anchorMax = Vector2.one;
        label.offsetMin = Vector2.zero;
        label.offsetMax = new Vector2(0f, -52f);
        rewardText.verticalAlignment = VerticalAlignmentOptions.Middle;
        rewardText.enableAutoSizing = true;
        rewardText.fontSizeMin = 12f;
        rewardText.fontSizeMax = 16f;

        string[] names = new string[candidates.Count];
        for (int i = 0; i < names.Length; i++)
        {
            string assetName = candidates[i].monstersProfile.name;
            names[i] = assetName.EndsWith("Data", StringComparison.Ordinal) ? assetName[..^4] : assetName;
        }

        ShowMonsterNames(names);

        for (int i = 0; i < names.Length; i++)
        {
            LocalizedString name = candidates[i].monstersProfile.monsterName;
            if (name == null || name.IsEmpty)
                continue;

            int index = i;
            LocalizedString.ChangeHandler handler = value =>
            {
                names[index] = value;
                ShowMonsterNames(names);
            };
            localizedNames.Add((name, handler));
            name.StringChanged += handler;
        }
    }

    private void ShowMonsterNames(string[] names) =>
        rewardText.text = names.Length == 1 ? names[0] : $"1 × ({string.Join(" / ", names)})";

    private void OnDestroy()
    {
        foreach (var entry in localizedNames)
            entry.name.StringChanged -= entry.handler;
    }
}
