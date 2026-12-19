using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace ChargerAutoEject
{
    // 2.49.0: 자고 일어나면(PlayerStore.BeginDay) 건전지 충전기(recharger)에서 다 찬 건전지를 꺼내 앞 카운터에 놓는다.
    // 앞 카운터가 꽉 차면 뒤 테이블, 거기도 꽉 차면 쓰레기통(2.49.1), 그것도 꽉 차면 충전기에 그대로 둔다. 숨김 보관함 안의 충전기는 건드리지 않는다.
    [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.BeginDay))]
    internal static class BeginDayPatch
    {
        private static void Postfix()
        {
            try
            {
                if (PlayerStore.Instance == null || EmporiumEntry.Instance == null) return;
                List<GameItem> full = new List<GameItem>();
                foreach (GameItem item in PlayerStore.Instance.FindAllItem(true))
                {
                    if (item == null || !item.IsTag("power_source_item")) continue;
                    GameItem charger = item.parentInventory?.GetParentItem();
                    if (charger == null || charger.identifier != "recharger") continue;
                    if (HiddenStashHelper.IsInStash(charger)) continue;
                    if (!PowerHelper.IsPowerSourceFull(item)) continue;
                    full.Add(item);
                }
                int moved = 0;
                foreach (GameItem battery in full)
                {
                    GameInventory from = battery.parentInventory;
                    GameItem charger = from.GetParentItem();
                    Action<GameItem>[] places = { ModHelper.MoveItemToFrontCounter, ModHelper.MoveItemToBackCounter, ToTrashcan, ModHelper.MoveItemToTrash };
                    foreach (var put in places)
                    {
                        try { put(battery); } catch { }
                        if (battery.parentInventory != from) { moved++; break; }
                    }
                    try { charger?.Validate(); } catch { }
                }
                if (moved > 0) Debug.Log("[ChargerAutoEject] moved " + moved + " charged batteries to the counter");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ChargerAutoEject] " + ex.Message);
            }
        }

        // 쓰레기통 아이템 안의 10x10 칸. (trashInvElement는 쓰레기통 아이템 자체가 놓인 슬롯이라 직접 넣는다.)
        // 주의: 청소 서비스를 쓰면 밤(EndNight → HandleJanitorial → ClearTrash)에 안의 물건이 지워진다.
        private static void ToTrashcan(GameItem item)
        {
            var inv = EmporiumEntry.Instance?.trashcanInvElement;
            if (inv != null) GraphUtils.TryAcceptAll(inv, item);
        }
    }
}
