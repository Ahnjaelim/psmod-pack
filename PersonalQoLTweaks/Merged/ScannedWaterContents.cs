using System;
using System.Globalization;
using BetterScannerUI;
using HarmonyLib;
using PqtShared;
using UnityEngine;

namespace ScannedWaterContents
{
    // 한 번이라도 스캔한 물통 표시 (아이템 태그 → 세이브에 같이 저장). 게임은 내용물이 바뀌면 마지막 스캔 기록을
    // 지우는데, 이 표시가 있으면 지우는 즉시 지금 내용물로 다시 써서 다시 스캔하지 않아도 계속 보이게 한다.
    internal static class Scanned
    {
        internal const string Tag = "PQT_WATER_SCANNED_TAG";

        internal static bool Is(GameItem i) => ItemMark.Has(i, Tag);

        internal static void Mark(GameItem i) => ItemMark.Set(i, Tag);
    }

    [HarmonyPatch(typeof(WaterHelper), nameof(WaterHelper.SetLastScanResult))]
    internal static class SetScanPatch
    {
        private static void Postfix(GameItem gameItem)
        {
            if (gameItem != null && gameItem.IsTag("LIQUID_CONTAINER_TAG")) Scanned.Mark(gameItem);
        }
    }

    [HarmonyPatch(typeof(WaterHelper), nameof(WaterHelper.ResetLastScanResult))]
    internal static class ResetScanPatch
    {
        private static void Postfix(GameItem gameItem)
        {
            try
            {
                if (!Scanned.Is(gameItem) || WaterHelper.IsEmpty(gameItem)) return;
                WaterHelper.SetLastScanResult(gameItem);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ScannedWaterContents] rescan: " + ex.Message);
            }
        }
    }

    // 물 스캐너로 한 번 스캔한 물통(마지막 스캔 기록이 남은 것)의 툴팁에 스캐너 창과 같은 성분 목록을 붙인다.
    // 게임은 내용물이 바뀌면 마지막 스캔 기록을 지우므로, 기록이 있는 동안은 지금 성분 = 스캔 때 성분이다.
    [HarmonyPatch(typeof(WaterHelper), nameof(WaterHelper.CreateWaterContainerTooltip))]
    internal static class WaterTooltipPatch
    {
        private const int BarLength = 5;
        private const string AmountColor = "#9a95a8";

        private static RenderHandler.ColorPalette Nearest(Color c)
        {
            var best = RenderHandler.ColorPalette.LightCyan;
            float bestD = float.MaxValue;
            foreach (RenderHandler.ColorPalette p in Enum.GetValues(typeof(RenderHandler.ColorPalette)))
            {
                int v = (int)p;
                if (v < 0) continue;
                float r = ((v >> 16) & 0xff) / 255f, g = ((v >> 8) & 0xff) / 255f, b = (v & 0xff) / 255f;
                float d = (r - c.r) * (r - c.r) + (g - c.g) * (g - c.g) + (b - c.b) * (b - c.b);
                if (d < bestD) { bestD = d; best = p; }
            }
            return best;
        }

        private static string Pos(float em)
        {
            return "<pos=" + em.ToString("0.##", CultureInfo.InvariantCulture) + "em>";
        }

        private static float VisualEm(string text)
        {
            float w = 0f;
            foreach (char ch in text)
            {
                if (ch == ' ') w += 0.3f;
                else if (ch >= 0x1100 && ch <= 0xD7FF || ch >= 0x3000 && ch <= 0x9FFF) w += 1f;
                else w += 0.55f;
            }
            return w;
        }

        private static void Postfix(RichTextBuilder builder, GameItem item)
        {
            try
            {
                if (builder == null || item == null) return;
                bool water = item.IsTag("LIQUID_CONTAINER_TAG") && !item.IsTag("WINE_CONTAINER_TAG");
                if (water)
                {
                    if (!item.IsTag("LAST_SCAN_RESULT_TAG")) return;
                    if (string.IsNullOrEmpty(item.ReadTagString("LAST_SCAN_RESULT_TAG"))) return;
                    Scanned.Mark(item); // 이 기능 전에 스캔한 물통도 표시해 둔다
                    AddComponents(builder, item);
                    if (ChemScanned.Is(item)) AddEffects(builder, item);
                    return;
                }
                // 화학 약품/제품 (이 함수는 모든 아이템 툴팁에서 불린다)
                if (!ChemScanned.Is(item)) return;
                builder.AddLine("[" + Strip(LocHelper.GetLocalizedMechanic("mech_tooltip_tested")) + "]", ignoreEmpty: true, RenderHandler.ColorPalette.LightYellow);
                if (item.IsTag("CHEMICAL_PRODUCT_TAG"))
                {
                    double purity = item.GetTagReadonly("CHEMICAL_PRODUCT_PURITY_TAG").GetDouble();
                    ItemFeature f = item.FindItemFeatureByCategory("CATEGORY_CHEMICAL_PURITY");
                    string cond = f?.realCondition?.display ?? "";
                    builder.AddLine(" " + WaterFeatureHelper.FormatPurityPercentageFromDouble(purity) + " " + cond, ignoreEmpty: true, RenderHandler.ColorPalette.LightYellow);
                }
                int total = AddComponents(builder, item);
                if (total > 0)
                    builder.AddLine(" " + LocHelper.GetLocalizedMechanic("mech_scanner_total_volume", WaterScannerUIManager.FormatAmount(total)), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
                AddEffects(builder, item);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ScannedWaterContents] " + ex.Message);
            }
        }

        // 스캐너 창 머리글 "[검사 결과]" 같은 글에서 대괄호를 떼어 낸다
        private static string Strip(string s)
        {
            return string.IsNullOrEmpty(s) ? "" : s.Trim().Trim('[', ']');
        }

        // 화학 스캐너 창의 효과 칸과 같은 내용
        private static void AddEffects(RichTextBuilder builder, GameItem item)
        {
            if (ChemicalFeedbackHelper.IsLethal(item))
                builder.AddLine(" " + LocHelper.GetLocalizedMechanic("mech_scanner_toxicity_lethal") + " (x" + ChemicalFeedbackHelper.GetLethalDose(item) + ")", ignoreEmpty: true, RenderHandler.ColorPalette.LightRed);
            else if (ChemicalFeedbackHelper.IsToxic(item))
                builder.AddLine(" " + LocHelper.GetLocalizedMechanic("mech_scanner_toxicity_toxic"), ignoreEmpty: true, RenderHandler.ColorPalette.LightOrange);
            if (ChemicalFeedbackHelper.IsNarcotic(item))
            {
                string key = null;
                switch (ChemicalFeedbackHelper.GetEuphoriaLevel(item))
                {
                    case 1: key = "mech_scanner_euphoria_weak"; break;
                    case 2: key = "mech_scanner_euphoria_mild"; break;
                    case 3: key = "mech_scanner_euphoria_strong"; break;
                    case 4: key = "mech_scanner_euphoria_extreme"; break;
                }
                if (key != null) builder.AddLine(" " + LocHelper.GetLocalizedMechanic(key), ignoreEmpty: true, RenderHandler.ColorPalette.LightPurple);
            }
            if (ChemicalFeedbackHelper.IsSynaprest(item))
                builder.AddLine(" " + LocHelper.GetLocalizedMechanic("mech_scanner_anti_addiction"), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
            if (ChemicalFeedbackHelper.IsBirthControl(item))
                builder.AddLine(" " + LocHelper.GetLocalizedMechanic("mech_scanner_contraceptive"), ignoreEmpty: true, RenderHandler.ColorPalette.LightBlue);
        }

        // 성분 줄(이름 + 막대 + 퍼센트 + 양). 성분 총량을 돌려준다.
        private static int AddComponents(RichTextBuilder builder, GameItem item)
        {
            int total = 0;
            foreach (Liquid l in Liquid.Liquids) total += item.ReadTagInt(l.currentPart);
            if (total <= 0) return 0;
            // 이름 칸 너비(em): 한글은 1em, 공백 0.3em, 나머지 0.55em 으로 어림한다. 막대 시작을 <pos> 로 맞춘다.
            float nameEm = 0f;
            foreach (Liquid l in Liquid.Liquids)
            {
                if (item.ReadTagInt(l.currentPart) <= 0) continue;
                nameEm = Mathf.Max(nameEm, VisualEm(ScannerBars.ResolveName(l)));
            }
            float barPos = 0.45f + nameEm + 0.4f;
            foreach (Liquid l in Liquid.Liquids)
            {
                int amount = item.ReadTagInt(l.currentPart);
                if (amount <= 0) continue;
                float pct = amount * 100f / total;
                // 스캐너 창(BetterScannerUI)과 같은 색: 액체 색을 어두운 툴팁에서 읽히게 밝힌 것
                Color c = ScannerBars.NameColor(ScannerBars.ParseColor(l.color));
                string hex = ColorUtility.ToHtmlStringRGB(c);
                builder.Add(" <color=#" + hex + ">" + ScannerBars.ResolveName(l) + "</color>" + Pos(barPos));
                // 막대는 게임 함수로 그려야 진짜 막대가 된다. 색은 게임 팔레트만 받으므로 가장 가까운 팔레트 색.
                builder.AddProgressBar(Mathf.Max(pct / 100f, 1f / BarLength), BarLength, Nearest(c), RenderHandler.ColorPalette.VeryDarkGray, null, " ");
                // 양은 퍼센트 바로 뒤에 작게. 고정 위치로 보내면 툴팁 폭을 넘어 줄이 꺾인다.
                builder.AddLine(pct.ToString("F2", CultureInfo.InvariantCulture) + "% <size=80%><color=" + AmountColor + ">"
                    + WaterScannerUIManager.FormatAmount(amount) + "</color></size>", ignoreEmpty: true, RenderHandler.ColorPalette.LightYellow);
            }
            return total;
        }
    }

    // 화학 스캐너로 한 번 본 아이템 표시. 물통이면 물 스캐너와 똑같이 마지막 스캔 기록도 남긴다.
    internal static class ChemScanned
    {
        internal const string Tag = "PQT_CHEM_SCANNED_TAG";

        internal static bool Is(GameItem i) => ItemMark.Has(i, Tag);
    }

    [HarmonyPatch(typeof(ChemScannerUIManager), nameof(ChemScannerUIManager.Open))]
    internal static class ChemScannerOpenPatch
    {
        private static void Postfix(GameItem water)
        {
            try
            {
                if (water == null) return;
                ItemMark.Set(water, ChemScanned.Tag);
                if (water.IsTag("LIQUID_CONTAINER_TAG") && !water.IsTag("WINE_CONTAINER_TAG") && !WaterHelper.IsEmpty(water))
                    WaterHelper.SetLastScanResult(water);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ScannedWaterContents] chem: " + ex.Message);
            }
        }
    }
}
