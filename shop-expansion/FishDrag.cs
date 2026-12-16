using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ShopExpansion
{
    // 0.11.4: 양식장 배경에서 헤엄치는 물고기를 눌러 끌면 = 대형 수조 안의 그 물고기 아이템을 게임 드래그로 집는다.
    // 게임은 누를 때 마우스 아래 아이템(currentItem)을 잡아 두고, 일정 거리 움직이면 StartDrag 로 집는다.
    // 수조 창이 닫혀 있으면 마우스 아래에 아이템이 없으니, 그때 헤엄치는 물고기를 currentItem 으로 넣어 준다.
    // 집으면 드래그 그림(fakeMiddle)이 숨은 수조 창 자리에서 시작하므로 마우스 아래로 옮긴다.
    [HarmonyPatch(typeof(ItemMouseDragHandler), "OnEventPress")]
    internal static class FishDragPressPatch
    {
        internal static GameItem Picked; // 이번에 헤엄치는 물고기에서 잡은 아이템

        private static void Postfix(ItemMouseDragHandler __instance, ISet<KeyCode> keysPressed)
        {
            Picked = null;
            if (!Rooms.InRoom || __instance.IsDraggingItem) return;
            try
            {
                var t = Traverse.Create(__instance);
                if (t.Field("currentItem").GetValue() != null) return; // 게임이 이미 아이템을 잡음 (열린 창 위 등)
                if (!keysPressed.Contains(__instance.key) || ItemPinHelper.BlocksClicks) return;
                Vector2 mouse = Input.mousePosition;
                if (TankDropPatch.OverAnyWindow(mouse)) return;
                if (!(FishSwim.FishAt(mouse) is GameItemElement fish) || fish.parentInventory == null) return;
                t.Field("currentItem").SetValue(fish);
                Picked = fish;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ShopExpansion] fish drag press: " + ex.Message);
            }
        }
    }

    [HarmonyPatch(typeof(ItemMouseDragHandler), "StartDrag")]
    internal static class FishDragStartPatch
    {
        private static void Postfix(ItemMouseDragHandler __instance)
        {
            GameItem picked = FishDragPressPatch.Picked;
            FishDragPressPatch.Picked = null;
            if (!__instance.IsDraggingItem || !(__instance.GetCurrentItem() is GameItemElement e)) return;
            try
            {
                // 0.11.14: 수조 창이 닫힌 채 수조 안 물고기를 집었으면(헤엄치는 물고기에서 집음) 드래그 그림을 바로 마우스 아래에.
                // 게임은 매 프레임 원래 자리(숨은 수조 창)에서 마우스 쪽으로 미끄러지듯 따라오게 해서 "숨은 데서 가져오는" 느낌이 났다.
                if (e != picked && !FromClosedTank(e)) return;
                Held = e;
                PinToMouse(e);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ShopExpansion] fish drag start: " + ex.Message);
            }
        }

        // 0.11.15: 헤엄치는 물고기에서 집은 동안은 드래그 그림을 매 프레임 마우스에 딱 붙인다.
        // 게임은 그림이 마우스를 살짝 늦게 따라오게(미끄러지듯) 그리는데, 숨은 창에서 시작한 그림은 처음 크기가 안 맞아 끌려오는 느낌이 났다.
        internal static GameItemElement Held;

        internal static void PinToMouse(GameItemElement e)
        {
            // fakeMiddle 은 필드가 아니라 공개 속성 (0.11.15 는 Traverse.Field 로 찾아 늘 null → 고정이 안 됐다)
            TreeNodeRender mid = e.fakeMiddle;
            RectTransform parent = mid?.parent != null ? mid.parent.rectTransform : mid?.rectTransform.parent as RectTransform;
            if (parent == null) return;
            Vector2 v = parent.InverseTransformPoint(Input.mousePosition);
            e.SetCenteredPosition(v.x, v.y);
        }

        private static bool FromClosedTank(GameItem e)
        {
            if (!Rooms.InRoom) return false;
            GameItem tank = AquaTank.Get(Rooms.Current);
            if (tank == null || e.parentInventory != MachineRAS.GetTankGrid(tank)) return false;
            PixelWindow w = tank.contentWindow;
            return w == null || w.handler == null || !w.handler.gameObject.activeInHierarchy;
        }
    }

    // 0.11.10: 여러 개 고르기 처리기는 아이템이 없는 곳을 누르면 선택 영역(사각형)을 그리기 시작하고,
    // 그게 시작되면 다른 처리기(우리 물고기 집기)를 초기화한다 → 헤엄치는 물고기 위에서 누르면 영역 그리기를 취소한다.
    [HarmonyPatch(typeof(ItemMultiSelectHandler), "OnEventPress")]
    internal static class FishDragNoBandPatch
    {
        private static void Postfix(ItemMultiSelectHandler __instance)
        {
            if (!Rooms.InRoom) return;
            try
            {
                Vector2 mouse = Input.mousePosition;
                if (TankDropPatch.OverAnyWindow(mouse) || FishSwim.FishAt(mouse) == null) return;
                var f = Traverse.Create(__instance).Field("state");
                object cur = f.GetValue();
                if (cur == null || cur.ToString() != "PendingBand") return;
                f.SetValue(Enum.Parse(cur.GetType(), "Idle"));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ShopExpansion] fish drag band: " + ex.Message);
            }
        }
    }

    [HarmonyPatch(typeof(ItemMouseDragHandler), "OnEventUpdate")]
    internal static class FishDragFollowPatch
    {
        private static void Postfix(ItemMouseDragHandler __instance)
        {
            GameItemElement h = FishDragStartPatch.Held;
            if (h == null) return;
            try
            {
                if (!__instance.IsDraggingItem || __instance.GetCurrentItem() != h) { FishDragStartPatch.Held = null; return; }
                FishDragStartPatch.PinToMouse(h);
            }
            catch { FishDragStartPatch.Held = null; }
        }
    }
}
