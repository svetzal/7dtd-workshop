using System;
using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    internal static class Requirements
    {
        // Use the game's enabled display entries and the same tier index as RecipeUnlockData.GetLevel.
        internal static string Skill(ProgressionClass skill, string name, string item, int? current)
        {
            if (skill.DisplayDataList == null) return name;
            foreach (var entry in skill.DisplayDataList)
            {
                if (!entry.Enabled || entry.UnlockDataList == null || entry.QualityStarts == null) continue;
                foreach (var unlock in entry.UnlockDataList)
                {
                    if (unlock.ItemName != item && unlock.RecipeList?.Contains(item, StringComparer.OrdinalIgnoreCase) != true)
                        continue;
                    int tier = unlock.UnlockTier;
                    if (tier < 0 || tier >= entry.QualityStarts.Length) continue;
                    string text = $"{name} level {entry.QualityStarts[tier]}";
                    if (current.HasValue) text += $" (you have {current})";
                    var magazine = ItemClass.list.FirstOrDefault(i => i != null && i.Unlocks == skill.Name &&
                        i.GetItemName()?.EndsWith("SkillMagazine", StringComparison.OrdinalIgnoreCase) == true);
                    if (magazine != null) text += $"  /  Read {magazine.GetLocalizedItemName()}";
                    return text;
                }
            }
            return name;
        }

        public static string Unlock(Recipe recipe, EntityPlayerLocal player)
        {
            var product = recipe.GetOutputItemClass();
            var requirements = new List<string>();
            foreach (var source in product.UnlockedBy ?? Array.Empty<RecipeUnlockData>())
            {
                if (source == null || source.UnlockType == RecipeUnlockData.UnlockTypes.None ||
                    source.UnlockType == RecipeUnlockData.UnlockTypes.PrefabEditorInvalid) continue;
                string name = source.GetName();
                if (string.IsNullOrWhiteSpace(name)) continue;
                var skill = source.Perk;
                if (skill != null)
                    name = Skill(skill, name, product.GetItemName(), player.Progression?.GetProgressionValue(skill.Name)?.Level);
                requirements.Add(name);
            }
            return requirements.Count == 0 ? "Recipe locked. Check the recipe unlocks in Crafting." :
                "Requires " + string.Join(" or ", requirements.Distinct());
        }
    }
}
