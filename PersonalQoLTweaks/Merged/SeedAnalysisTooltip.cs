using System;
using HarmonyLib;
using PqtShared;
using UnityEngine;

namespace SeedAnalysisTooltip
{
    // 식물 분석기로 한 번 본 씨앗(아이템마다 표시 태그)의 툴팁에 분석기 창 내용을 붙인다.
    // 값은 툴팁을 띄울 때마다 지금 아이템에서 다시 계산한다 (유전 특성 포함, 분석기 창과 같은 함수).
    internal static class Analysed
    {
        internal const string Tag = "PQT_SEED_ANALYSED_TAG";

        internal static bool Is(GameItem i) => ItemMark.Has(i, Tag);
    }

    [HarmonyPatch(typeof(PlantAnalyserUIManager), nameof(PlantAnalyserUIManager.OpenUI))]
    internal static class AnalyserOpenPatch
    {
        private static void Postfix(GameItem seedItem)
        {
            try
            {
                ItemMark.Set(seedItem, Analysed.Tag);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SeedAnalysisTooltip] " + ex.Message);
            }
        }
    }

    [HarmonyPatch(typeof(HydroponicHelper), nameof(HydroponicHelper.CreateSeedItemTooltip))]
    internal static class SeedTooltipPatch
    {
        private static void Postfix(RichTextBuilder builder, GameItem item)
        {
            try
            {
                if (builder == null || item == null || !item.IsTag("SEED_ITEM_TAG") || !Analysed.Is(item)) return;
                double lo = (HydroponicHelper.GetNutrimentLevel(item) - HydroponicHelper.GetNutrimentRange(item)) / 100f;
                double hi = (HydroponicHelper.GetNutrimentLevel(item) + HydroponicHelper.GetNutrimentRange(item)) / 100f;
                if (lo < 0.0) lo = 0.0;
                double use = HydroponicHelper.GetMineralUseRate(item) / 1000f;
                builder.AddLine("[식물 분석]", ignoreEmpty: true, RenderHandler.ColorPalette.LightYellow);
                builder.AddLine(" " + LocHelper.GetLocalizedMechanic("mech_seed_nutriment_range", lo, hi), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                builder.AddLine(" " + LocHelper.GetLocalizedMechanic("mech_seed_nutrient_use", use), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                // 물 사용량은 게임 툴팁에 이미 있다.
                PlantAnalyserUIManager pa = PlantAnalyserUIManager.Instance;
                if (pa != null)
                    builder.AddLine(" " + LocHelper.GetLocalizedMechanic("mech_seed_contaminant", pa.GetContaminantSentitivity(item)), ignoreEmpty: true, RenderHandler.ColorPalette.LightRed);
                if (item.IsTag("GROWING_TAG"))
                {
                    int health = item.GetTagReadonly("PLANT_HEALTH_INT").GetInt();
                    builder.Add(" ");
                    builder.AddProgressBar(health / 10000f, 5, RenderHandler.ColorPalette.LightGreen, RenderHandler.ColorPalette.VeryDarkGreen, null, " ");
                    builder.AddLine(LocHelper.GetLocalizedMechanic("mech_seed_growth_score", health / 100f), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SeedAnalysisTooltip] " + ex.Message);
            }
        }
    }
}
