using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace GunModFitsTooltip
{
    // 총기 부품 툴팁 맨 아래에 장착할 수 있는 총기 목록을 붙인다 ("장착 가능: 기관단총, 샷건" / "장착 가능: 모든 총기").
    // 게임 판정 순서 그대로: 배치 표(GunModPlacements) Yes/No 가 먼저, 표에 없으면(Unknown) 부품의 장착 조건
    // (GunModHelper.AllowOnlyWeapon 이 넣은 총기 id 목록) → 목록이 없으면 모든 총기.
    [HarmonyPatch(typeof(GameItemElement), "GetTooltipBasic")]
    internal static class GunModFitsPatch
    {
        private static List<(string id, string name)> _guns;
        private static readonly Dictionary<string, string> Cache = new Dictionary<string, string>();

        private static void Postfix(GameItemElement __instance, RichTextBuilder __result)
        {
            try
            {
                if (__result == null || __instance == null || !__instance.IsTag("WEAPON_MOD_TAG")) return;
                string id = __instance.identifier;
                if (string.IsNullOrEmpty(id)) return;
                if (!Cache.TryGetValue(id, out string line))
                {
                    line = Build(__instance);
                    Cache[id] = line;
                }
                if (!string.IsNullOrEmpty(line)) __result.AddLine(line, true, RenderHandler.ColorPalette.LightBlue);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GunModFits] " + ex.Message);
            }
        }

        private static string Build(GameItem mod)
        {
            List<(string id, string name)> guns = Guns();
            if (guns.Count == 0) return null;
            HashSet<string> allow = AllowList(mod.mayInventoryAddItemFunc);
            var names = new List<string>();
            foreach (var g in guns)
            {
                bool fits;
                switch (GunModPlacements.GetFit(g.id, mod.identifier))
                {
                    case GunModFit.Yes: fits = true; break;
                    case GunModFit.No: fits = false; break;
                    default: fits = allow == null || allow.Contains(g.id); break;
                }
                if (fits && !names.Contains(g.name)) names.Add(g.name);
            }
            if (names.Count == 0) return PenLabelerAssist.Text.Get("gunmod_fits_none");
            if (names.Count == guns.Count) return PenLabelerAssist.Text.Get("gunmod_fits_all");
            return PenLabelerAssist.Text.Get("gunmod_fits", string.Join(", ", names));
        }

        // AllowOnlyWeapon 람다가 잡아 둔 weaponIds 를 꺼낸다. 배치 표 래퍼는 원래 함수를 codeMayAdd 로 잡고 있어 따라 내려간다.
        // 아는 모양이 없으면 null (= 제한 없음).
        private static HashSet<string> AllowList(Delegate func)
        {
            if (func == null) return null;
            HashSet<string> result = null;
            foreach (Delegate d in func.GetInvocationList())
            {
                object target = d.Target;
                if (target == null) continue;
                var t = Traverse.Create(target);
                if (t.Field("weaponIds").GetValue() is string[] ids)
                {
                    if (result == null) result = new HashSet<string>();
                    foreach (string s in ids) result.Add(s);
                }
                else if (t.Field("codeMayAdd").GetValue() is Delegate inner)
                {
                    HashSet<string> sub = AllowList(inner);
                    if (sub != null)
                    {
                        if (result == null) result = new HashSet<string>();
                        result.UnionWith(sub);
                    }
                }
            }
            return result;
        }

        private static List<(string id, string name)> Guns()
        {
            if (_guns != null) return _guns;
            var ids = new List<string>(DirectoryMaster.GetIdentifierList<GameItem>("GunsItemDirectory"));
            try
            {
                foreach (var src in GunModPlacements.Sources)
                {
                    foreach (var p in src.placements) if (!string.IsNullOrEmpty(p.gun) && !ids.Contains(p.gun)) ids.Add(p.gun);
                    foreach (var r in src.guns) if (!string.IsNullOrEmpty(r.gun) && !ids.Contains(r.gun)) ids.Add(r.gun);
                }
            }
            catch
            {
            }
            var list = new List<(string, string)>();
            foreach (string gid in ids)
            {
                try
                {
                    GameItem g = DirectoryMaster.Item(gid, false);
                    if (g == null || !g.IsTag("ADV_GUN_TAG") || g.IsTag("CONTAINER_TAG")) continue;
                    list.Add((gid, string.IsNullOrEmpty(g.name) ? gid : g.name));
                }
                catch
                {
                }
            }
            _guns = list;
            Debug.Log("[GunModFits] guns: " + list.Count);
            return _guns;
        }
    }
}
