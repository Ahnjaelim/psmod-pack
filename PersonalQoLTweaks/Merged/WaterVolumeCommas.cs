using System;
using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;
using HarmonyLib;
using PqtShared;
using UnityEngine;

namespace WaterVolumeCommas
{
    // 물/액체 용기 툴팁의 "8189 ml / 20000 ml" 숫자에 천 단위 쉼표를 찍는다 → "8,189 ml / 20,000 ml".
    // WaterHelper.CreateWaterContainerTooltip이 이번에 추가한 줄 중 "ml"이 들어간 줄만 고친다.
    [HarmonyPatch(typeof(WaterHelper), nameof(WaterHelper.CreateWaterContainerTooltip))]
    internal static class CreateWaterContainerTooltipPatch
    {
        private static readonly Regex Number = new Regex(@"(?<![\d.,])\d{4,}(?![\d.,])", RegexOptions.Compiled);

        // 이 함수는 모든 아이템 툴팁에서 불리므로 액체 용기가 아니면 바로 빠진다.
        private static void Prefix(RichTextBuilder builder, GameItem item, out int __state)
        {
            __state = item != null && item.IsTag("LIQUID_CONTAINER_TAG") ? Slices.Count(builder) : -1;
        }

        private static void Postfix(RichTextBuilder builder, int __state)
        {
            try
            {
                IList slices = __state < 0 ? null : Slices.Of(builder);
                if (slices == null) return;
                for (int i = __state; i < slices.Count; i++)
                {
                    string s = Slices.GetText(slices[i]);
                    if (s == null || s.IndexOf("ml", StringComparison.Ordinal) < 0) continue;
                    string fixedText = Number.Replace(s, m =>
                        long.TryParse(m.Value, NumberStyles.None, CultureInfo.InvariantCulture, out long v)
                            ? v.ToString("#,0", CultureInfo.InvariantCulture)
                            : m.Value);
                    if (fixedText != s) Slices.SetText(slices[i], fixedText);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[WaterVolumeCommas] " + ex.Message);
            }
        }
    }
}
