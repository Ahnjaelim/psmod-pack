using System;
using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;
using HarmonyLib;
using PqtShared;
using UnityEngine;

namespace FeederContentPercent
{
    // 사료 급여기 툴팁의 내용물 줄(들여쓴 "살코기 (쥐): 7483 kcal" 등) 옆에 저장된 칼로리 중 비율을 붙인다
    // → "살코기 (쥐): 7483 kcal (19.6%)". MachineFeedDispenser.CreateTooltip이 이번에 추가한 줄만 고친다.
    [HarmonyPatch(typeof(MachineFeedDispenser), nameof(MachineFeedDispenser.CreateTooltip))]
    internal static class CreateTooltipPatch
    {
        private static readonly Regex Kcal = new Regex(@"(\d[\d,]*)\s*kcal", RegexOptions.Compiled);

        private static void Prefix(RichTextBuilder builder, out int __state)
        {
            __state = Slices.Count(builder);
        }

        private static void Postfix(RichTextBuilder builder, GameItem item, int __state)
        {
            try
            {
                if (__state < 0 || item == null || !item.IsTag("FEED_DISPENSER_TAG")) return;
                IList slices = Slices.Of(builder);
                if (slices == null) return;
                int total = item.GetTagReadonly("STORED_KCAL_TAG").GetInt();
                if (total <= 0) return;
                for (int i = __state; i < slices.Count; i++)
                {
                    // 내용물 줄은 게임이 두 칸 들여쓴 줄뿐이다 (저장된 칼로리/급여 한도 줄은 들여쓰기 없음).
                    string s = Slices.GetText(slices[i]);
                    if (s == null || !s.StartsWith("  ", StringComparison.Ordinal)) continue;
                    Match m = Kcal.Match(s);
                    if (!m.Success) continue;
                    if (!long.TryParse(m.Groups[1].Value.Replace(",", ""), NumberStyles.None, CultureInfo.InvariantCulture, out long v)) continue;
                    string pct = (v * 100.0 / total).ToString("0.#", CultureInfo.InvariantCulture);
                    Slices.SetText(slices[i], s.Insert(m.Index + m.Length, " (" + pct + "%)"));
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[FeederContentPercent] " + ex.Message);
            }
        }
    }
}
