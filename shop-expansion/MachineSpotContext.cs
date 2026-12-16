using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ShopExpansion
{
    // 0.11.6: 방 바닥의 기계 그림(급이기/도축기/냉동고)을 오른쪽 마우스로 누르면 = 그 기계의 게임 오른쪽 메뉴
    // (급이기 [전환] = 자동 섞기 켜기/끄기 등). 게임은 마우스 아래 아이템이 없으면 메뉴를 안 여니, 그때 우리가 그 기계로 연다.
    [HarmonyPatch(typeof(ItemContextHandler), "OnEventPress")]
    internal static class MachineSpotContextPatch
    {
        private static void Postfix(ItemContextHandler __instance, ISet<KeyCode> keysPressed)
        {
            if (!Rooms.InRoom || keysPressed == null || !keysPressed.Contains(__instance.triggerKey)) return;
            try
            {
                if (ItemSelectHandler.current.IsEquipped || ItemPinHelper.BlocksClicks || ItemMouseDragHandler.current.IsDraggingItem) return;
                var t = Traverse.Create(__instance);
                if (t.Field("currentItem").GetValue() != null) return; // 게임이 이미 메뉴를 엶
                Vector2 mouse = Input.mousePosition;
                if (TankDropPatch.OverAnyWindow(mouse)) return;
                GameItem m = MachineSpot.At(mouse);
                if (m == null) return;
                InputActionManager.current.ResetAfter(__instance);
                (t.Field("sortWindow").GetValue() as PixelWindow)?.Hide();
                t.Field("currentInventory").SetValue(null);
                t.Field("currentItem").SetValue(m);
                t.Method("UpdateConditions").GetValue();
                t.Method("UpdateSelectButtonColor", new Type[] { typeof(RichTextElement) }).GetValue(new object[] { null });
                t.Method("EqualizeButtonWidths").GetValue();
                (t.Field("contextButtons").GetValue() as GridPixelElement)?.Validate();
                var win = t.Field("contextWindow").GetValue() as PixelWindow;
                if (win == null) return;
                win.Validate();
                win.Show(mouse, __instance.contextTranslation);
                t.Field("delayFrame").SetValue(true);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ShopExpansion] machine context menu: " + ex.Message);
            }
        }
    }
}
