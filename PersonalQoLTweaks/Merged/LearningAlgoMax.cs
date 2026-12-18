using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace LearningAlgoMax
{
    // 모듈 툴팁의 "학습 알고리즘" 효과 이름 옆에 최대값을 붙인다: "학습 알고리즘 (최대 성능 +30% · 효율 +20%)".
    // 게임 규칙 (ModuleEffectHelper.InitLearningAlgo): 처음 굴린 보너스 × 2 가 최대 (LEARNING_ALGO_MAX_*_INT), 기계가 돌 때마다 +1%p.
    // 원본 CreateModuleEffectTooltip 을 그대로 다시 그리되 이 효과의 이름 줄만 바꾼다.
    [HarmonyPatch(typeof(ModuleEffectHelper), nameof(ModuleEffectHelper.CreateModuleEffectTooltip))]
    internal static class CreateModuleEffectTooltipPatch
    {
        private const string Effect = "MODULE_EFFECT_LEARNING_ALGORITHM";

        private static bool Prefix(RichTextBuilder builder, GameItem item)
        {
            try
            {
                if (builder == null || item == null) return true;
                bool has = (item.IsTag("MODULE_EFFECT1_TAG") && item.GetTagReadonly("MODULE_EFFECT1_TAG").GetString() == Effect)
                        || (item.IsTag("MODULE_EFFECT2_TAG") && item.GetTagReadonly("MODULE_EFFECT2_TAG").GetString() == Effect);
                if (!has) return true;
                Line(builder, item, "MODULE_EFFECT1_TAG");
                Line(builder, item, "MODULE_EFFECT2_TAG");
                return false;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[PersonalQoLTweaks] learning algo tooltip: " + ex.Message);
                return true;
            }
        }

        private static void Line(RichTextBuilder builder, GameItem item, string slotTag)
        {
            if (!item.IsTag(slotTag)) return;
            string id = item.GetTagReadonly(slotTag).GetString();
            if (!ModuleEffectHelper.moduleEffects.TryGetValue(id, out var fx)) return;
            string name = fx.displayName;
            if (id == Effect) name += MaxText(item);
            builder.AddLine(name, ignoreEmpty: true, RenderHandler.ColorPalette.LightBlue, bold: true);
            builder.AddLine(fx.description, ignoreEmpty: true, RenderHandler.ColorPalette.LightBlue);
        }

        private static string MaxText(GameItem item)
        {
            var parts = new List<string>();
            Add(parts, item, "LEARNING_ALGO_MAX_PERFORMANCE_INT", "BONUS_PERCENTAGE_PERFORMANCE_INT", "성능");
            Add(parts, item, "LEARNING_ALGO_MAX_EFFICIENCY_INT", "BONUS_PERCENTAGE_EFFICIENCY_INT", "효율");
            Add(parts, item, "LEARNING_ALGO_MAX_QUALITY_INT", "BONUS_PERCENTAGE_QUALITY_INT", "품질");
            return parts.Count == 0 ? "" : " (최대 " + string.Join(" · ", parts) + ")";
        }

        private static void Add(List<string> parts, GameItem item, string maxTag, string curTag, string label)
        {
            if (!item.IsTag(maxTag)) return;
            int max = item.GetTagReadonly(maxTag).GetInt();
            if (max <= 0) return;
            int cur = item.GetTagReadonly(curTag).GetInt();
            parts.Add(label + " +" + max + "%" + (cur >= max ? " 도달" : ""));
        }
    }
}
