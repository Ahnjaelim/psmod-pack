using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace ShopExpansion
{
    // 호퍼가 숨김 인벤(수족관 등 방 기계 안)에서도 작동하게 한다.
    // 게임은 짝 호퍼를 PlayerStore.FindAllItem() 에서만 찾고, 밤 처리(RunWindow)도 거기서만 돈다.
    // 숨김 인벤은 FindAllItem 에 일부러 안 넣으므로(손님 요청·가게 가치 제외), 호퍼 함수 세 곳에만 숨김 인벤을 더해 준다.
    internal static class HiddenHoppers
    {
        internal static IEnumerable<GameItem> Owned(Func<GameItem, bool> pick)
        {
            List<GameItem> all;
            try { all = HiddenStore.AllItems(); }
            catch (Exception ex) { Debug.LogWarning("[ShopExpansion] hidden hoppers: " + ex.Message); yield break; }
            foreach (GameItem i in all)
                if (i != null && GeneralHelper.IsItemOwned(i) && pick(i)) yield return i;
        }
    }

    // 수조 안 투입 호퍼 → 가게 배출 호퍼는 원래 찾아진다. 가게 투입 호퍼 → 수조 안 배출 호퍼를 찾게 한다.
    [HarmonyPatch(typeof(HopperHelper), nameof(HopperHelper.FindOutlet))]
    internal static class HopperFindOutletPatch
    {
        private static void Postfix(GameItem intake, ref GameItem __result)
        {
            if (__result != null || intake == null) return;
            int id = intake.GetTagReadonly("HOPPER_LINK_INT").GetInt();
            if (id == 0) return;
            __result = HiddenHoppers.Owned(i => i.uniqueId == id && HopperHelper.IsOutlet(i)).FirstOrDefault();
        }
    }

    // 배출 호퍼에 연결된 투입 호퍼 목록에 수조 안 투입 호퍼도 넣는다 (툴팁 "연결됨", 배출 호퍼 클릭 실행)
    [HarmonyPatch(typeof(HopperHelper), nameof(HopperHelper.FindIntakesOf))]
    internal static class HopperFindIntakesPatch
    {
        private static void Postfix(GameItem outlet, List<GameItem> __result)
        {
            if (outlet == null || outlet.uniqueId == 0 || __result == null) return;
            foreach (GameItem i in HiddenHoppers.Owned(i => HopperHelper.IsIntake(i)
                && i.GetTagReadonly("HOPPER_LINK_INT").GetInt() == outlet.uniqueId))
                if (!__result.Contains(i)) __result.Add(i);
        }
    }

    // 밤 처리: 같은 단계(기계 전 / 기계 후 / 맨 끝)에 수조 안 투입 호퍼도 돌린다
    [HarmonyPatch(typeof(HopperHelper), nameof(HopperHelper.RunWindow))]
    internal static class HopperRunWindowPatch
    {
        private static void Postfix(int window)
        {
            foreach (GameItem i in HiddenHoppers.Owned(i => HopperHelper.IsIntake(i)
                    && HopperHelper.WindowOf(HopperHelper.GetOrder(i)) == window)
                .OrderBy(HopperHelper.GetOrder).ThenBy(i => i.uniqueId).ToList())
            {
                try { HopperHelper.RunAndRecord(i); }
                catch (Exception ex) { Debug.LogWarning("[ShopExpansion] hidden hopper run: " + ex.Message); }
            }
        }
    }
}
