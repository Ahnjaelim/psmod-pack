using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ShopExpansion
{
    // 방 배경의 수조 자리에 아이템을 끌어다 놓으면 = 대형 수조 기계(숨김 인벤) 위에 놓은 것으로 게임이 처리하게 한다.
    // 게임 ItemMouseDragHandler 는 드래그 중 마우스 아래 아이템을 lastItem 에 담아 두고, 놓을 때(EndDrag) 그 아이템에
    //   넣기(칸에 들어갈 수 있으면) / 겹치기 / 대상 지정(전자 부품 → 효율 업그레이드 등)을 한다.
    // → 놓는 순간 게임이 아무것도 못 찾았고 마우스가 수조 자리 위(다른 창 위가 아님)면 lastItem 을 대형 수조로 바꿔 준다.
    [HarmonyPatch(typeof(ItemMouseDragHandler), "EndDrag")]
    internal static class TankDropPatch
    {
        private static void Prefix(ItemMouseDragHandler __instance, bool cancelled)
        {
            if (cancelled || !Rooms.InRoom) return;
            try
            {
                var t = Traverse.Create(__instance);
                Vector2 mouse = Input.mousePosition;
                bool overTank = RoomPanel.IsOverTankSpot(mouse);
                object li = t.Field("lastItem").GetValue(), lv = t.Field("lastInventory").GetValue();
                if (li != null || lv != null)
                {
                    if (overTank) Debug.Log("[ShopExpansion] tank drop skipped: game target item=" + (li as GameItem)?.identifier + " inv=" + lv?.GetType().Name);
                    return;
                }
                if (OverAnyWindow(mouse))
                {
                    if (overTank) Debug.Log("[ShopExpansion] tank drop skipped: over window " + WindowAt(mouse));
                    return;
                }
                // 수조 자리 → 대형 수조, 기계 그림(급이기/도축기/냉동고) → 그 기계
                GameItem target = RoomPanel.IsOverTankSpot(mouse) ? AquaTank.Get(Rooms.Current) : MachineSpot.At(mouse);
                if (target == null || target == __instance.GetCurrentItem()) return;
                // 0.11.7: 물고기는 수조 칸(물고기 칸)에 바로 넣는다. 수조 전체로 넘기면 게임이 앞 칸부터 찾아서
                // 급이기(먹이 저장) 같은 다른 칸에 들어갈 수 있다. 다 못 넣으면 남은 건 원래 방식으로.
                GameItem item = __instance.GetCurrentItem();
                if (item != null && target.identifier == ShopItems.AquaTank && (item.IsTag("FISH_ITEM_TAG") || item.IsTag("FISH_GROUP_TAG")))
                {
                    GameInventory grid = MachineRAS.GetTankGrid(target);
                    int rem = t.Field("currentRemove").GetValue() is int r ? r : 0;
                    if (grid != null && rem > 0)
                    {
                        int before = rem;
                        for (int k = 0; k < 40 && rem > 0; k++)
                        {
                            SlotMarker slot = grid.TryFindOneValidInventorySlot(item);
                            if (slot == null || slot.numTransfer < 1) break;
                            rem -= slot.TryAcceptOnce(rem);
                        }
                        t.Field("currentRemove").SetValue(rem);
                        Debug.Log("[ShopExpansion] tank drop fish " + item.identifier + ": left " + rem);
                        if (rem < before) Splash();
                        if (rem <= 0) return;
                    }
                }
                t.Field("lastItem").SetValue(target);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ShopExpansion] tank drop: " + ex.Message);
            }
        }

        // 수조 자리 위에 열린 창(수조 창 등)이 있으면 그 창에 놓은 것 → 우리가 가로채지 않는다
        // 0.11.13: 물고기를 수조에 넣으면 물 튀는 소리 (Sounds/water-splash.mp3, 게임이 모드 Sounds 폴더를 불러 둔다)
        internal static void Splash()
        {
            try { ModHelper.PlaySound(ShopExpansionMod.ModId, "water-splash"); } catch { }
        }

        private static string WindowAt(Vector2 mouse)
        {
            foreach (PixelWindow w in WindowsHandler.current.visibleWindows)
            {
                try
                {
                    if (w?.handler == null || !w.handler.gameObject.activeInHierarchy) continue;
                    if (RectTransformUtility.RectangleContainsScreenPoint(w.rectTransform, mouse, null))
                        return w.handler.gameObject.name + " / " + w.rectTransform.rect.size;
                }
                catch { }
            }
            return "?";
        }

        internal static bool OverAnyWindow(Vector2 mouse)
        {
            if (WindowsHandler.current?.visibleWindows == null) return false;
            foreach (PixelWindow w in WindowsHandler.current.visibleWindows)
            {
                try
                {
                    if (w?.handler == null || !w.handler.gameObject.activeInHierarchy) continue;
                    if (RectTransformUtility.RectangleContainsScreenPoint(w.rectTransform, mouse, null)) return true;
                }
                catch { }
            }
            return false;
        }
    }

    // 0.11.9: 여러 개 골라 끌기(Ctrl+A 등, ItemMultiSelectHandler)로 수조 자리/기계 그림에 놓을 때도 같은 처리.
    // 게임이 마우스 아래에서 아무것도 못 찾을 때만 우리가 먼저 넣는다. 원래 함수는 그대로 돌며 뒷정리를 한다.
    [HarmonyPatch(typeof(ItemMultiSelectHandler), "EndGroupDrag")]
    internal static class TankGroupDropPatch
    {
        private static void Prefix(ItemMultiSelectHandler __instance)
        {
            if (!Rooms.InRoom) return;
            try
            {
                Vector2 mouse = Input.mousePosition;
                if (TankDropPatch.OverAnyWindow(mouse)) return;
                if (RenderHandler.RaycastElement<GameItem>(mouse) != null) return;
                if (RenderHandler.RaycastFindParentElement<GameInventory>(mouse) != null) return;
                if (MachineryTabs.FindDropInventoryAt(mouse) != null) return;
                GameItem target = RoomPanel.IsOverTankSpot(mouse) ? AquaTank.Get(Rooms.Current) : MachineSpot.At(mouse);
                if (target == null) return;
                var items = Traverse.Create(__instance).Field("selectedItems").GetValue() as List<GameItemElement>;
                if (items == null || items.Count == 0) return;
                GameInventory grid = target.identifier == ShopItems.AquaTank ? MachineRAS.GetTankGrid(target) : null;
                int moved = 0;
                foreach (GameItemElement item in new List<GameItemElement>(items))
                {
                    if (item == null || item == target || item.IsDestroyed() || item.parentInventory == null || !item.MayRemove() || item.MaxNumRemove() < 1) continue;
                    GameInventory from = item.parentInventory;
                    if (grid != null && (item.IsTag("FISH_ITEM_TAG") || item.IsTag("FISH_GROUP_TAG")))
                    {
                        if (from != grid) GraphUtils.TryAcceptAll(grid, item);
                    }
                    else if (GeneralHelper.MayPlayerInsertInto(target) && target.MayHaveValidInventorySlot(item))
                        GraphUtils.TryAcceptAll(target, item);
                    if (item.IsDestroyed() || item.parentInventory != from) moved++;
                }
                Debug.Log("[ShopExpansion] group drop into " + target.identifier + ": " + moved + "/" + items.Count);
                if (moved > 0 && grid != null) TankDropPatch.Splash();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ShopExpansion] group tank drop: " + ex.Message);
            }
        }
    }
}
