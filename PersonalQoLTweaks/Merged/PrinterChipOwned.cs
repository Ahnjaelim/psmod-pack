using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using PqtShared;
using UnityEngine;

namespace PrinterChipOwned
{
    // 내 것이 아닌 3D 프린터 칩(상인이 파는 칩 등) 툴팁의 이름 줄 끝에, 같은 칩(아이템 id)을 이미 갖고 있으면 "(보유)" 를 붙인다.
    // 보유 판정 = PlayerStore.IsPlayerOwnThisItem (가게 안 모든 내 물건). 전부 훑으므로 id 별로 1초 기억한다.
    [HarmonyPatch(typeof(GameItemElement), "GetTooltipBasic")]
    internal static class TooltipPatch
    {
        private static readonly Dictionary<string, KeyValuePair<float, bool>> cache = new Dictionary<string, KeyValuePair<float, bool>>();

        private static bool Owns(string id)
        {
            float now = Time.unscaledTime;
            if (cache.TryGetValue(id, out var c) && now - c.Key < 1f) return c.Value;
            bool owns = false;
            try { owns = PlayerStore.Instance != null && PlayerStore.Instance.IsPlayerOwnThisItem(id); }
            catch { }
            cache[id] = new KeyValuePair<float, bool>(now, owns);
            return owns;
        }

        private static void Postfix(GameItemElement __instance, RichTextBuilder __result)
        {
            try
            {
                if (__result == null || __instance == null || !__instance.IsTag("PRINTER_CHIP_TAG")) return;
                if (__instance.IsTag("IS_OWNED_TAG")) return;
                if (string.IsNullOrEmpty(__instance.identifier) || !Owns(__instance.identifier)) return;
                IList slices = Slices.Of(__result);
                if (slices == null) return;
                string name = __instance.GetDisplayName();
                foreach (object slice in slices)
                {
                    string s = Slices.GetText(slice);
                    if (s == null || string.IsNullOrEmpty(name) || !s.Contains(name)) continue;
                    Slices.SetText(slice, s + " <color=#7ad46a>" + Label() + "</color>");
                    break;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[PrinterChipOwned] " + ex.Message);
            }
        }

        private static string Label()
        {
            return Loc.Or("printer_chip_owned", "(owned)");
        }
    }
}
