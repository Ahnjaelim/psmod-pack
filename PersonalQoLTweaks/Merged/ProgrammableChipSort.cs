using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ProgrammableChipSort
{
    // 프로그래밍 가능한 3D 프린터 칩 창 목록:
    //  - 칩 그림(아이템 그림 이름)으로 카테고리를 나누고, 카테고리 순서 → 이름순으로 보여 준다 (칩에 저장된 순서는 그대로).
    //  - 카테고리가 바뀌는 곳에 카테고리 줄을 넣는다.
    //  - 각 줄 앞에 칩 그림.
    // 게임 데이터엔 칩 카테고리가 없어서, 게임이 칩마다 정해 둔 그림(printer_chip_pistol, printer_chip2~8)을 기준으로 삼는다. 이름은 임의.
    internal static class ChipInfo
    {
        internal struct Info { public Sprite Sprite; public int Group; public string Name; }

        // 그림 이름 → (순서, 카테고리 키)
        private static readonly Dictionary<string, (int order, string key)> Groups = new Dictionary<string, (int, string)>
        {
            { "printer_chip_pistol", (0, "chip_cat_gun") },
            { "printer_chip4", (1, "chip_cat_parts_adv") },
            { "printer_chip2", (2, "chip_cat_parts_basic") },
            { "printer_chip3", (3, "chip_cat_mag22") },
            { "printer_chip6", (4, "chip_cat_melee") },
            { "printer_chip8", (5, "chip_cat_ammo") },
            { "printer_chip7", (6, "chip_cat_glass") },
        };
        internal const int OtherGroup = 99;

        private static readonly Dictionary<string, Info> Cache = new Dictionary<string, Info>();

        internal static Info Get(string id)
        {
            if (Cache.TryGetValue(id, out Info cached)) return cached;
            var info = new Info { Group = OtherGroup, Name = ProgrammableChipHelper.GetRecipeName(id) ?? id };
            if (DirectoryMaster.Has<GameItem>(id))
            {
                GameItem item = DirectoryMaster.Create<GameItem>(id);
                if (item != null)
                {
                    try
                    {
                        string sprite = item.spritePath;
                        if (!string.IsNullOrEmpty(item.spriteAtlasPath) && !string.IsNullOrEmpty(sprite))
                            info.Sprite = RenderHandler.TryLoadFromAtlas(item.spriteAtlasPath, sprite);
                        if (sprite != null && Groups.TryGetValue(sprite, out var g)) info.Group = g.order;
                    }
                    finally
                    {
                        item.Destroy();
                    }
                }
            }
            Cache[id] = info;
            return info;
        }

        internal static string GroupName(int group)
        {
            foreach (var kv in Groups)
                if (kv.Value.order == group) return PenLabelerAssist.Text.Get(kv.Value.key);
            return PenLabelerAssist.Text.Get("chip_cat_other");
        }
    }

    [HarmonyPatch(typeof(ProgrammableChipHelper), "OpenWindow", new Type[] { typeof(GameItem), typeof(bool) })]
    internal static class OpenWindowPatch
    {
        internal static GameItem Building;
        internal static int LastGroup = -1;
        internal static bool Grouped = true; // [정렬] 버튼으로 전환 (카테고리 ↔ 저장 순서), 이번 실행 동안 유지

        private static void Prefix(GameItem chip) { Building = chip; LastGroup = -1; }

        private static void Finalizer() { Building = null; }
    }

    // 창을 그리는 동안만 목록 순서를 카테고리 → 이름순으로 (저장된 메모리는 건드리지 않는다)
    [HarmonyPatch(typeof(ProgrammableChipHelper), nameof(ProgrammableChipHelper.GetMemory))]
    internal static class GetMemoryPatch
    {
        private static void Postfix(GameItem chip, List<string> __result)
        {
            if (!OpenWindowPatch.Grouped || __result == null || __result.Count < 2 || chip == null || chip != OpenWindowPatch.Building) return;
            try
            {
                __result.Sort((a, b) =>
                {
                    ChipInfo.Info ia = ChipInfo.Get(a), ib = ChipInfo.Get(b);
                    if (ia.Group != ib.Group) return ia.Group.CompareTo(ib.Group);
                    int c = string.Compare(ia.Name, ib.Name, StringComparison.CurrentCultureIgnoreCase);
                    return c != 0 ? c : string.CompareOrdinal(a, b);
                });
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ProgrammableChipSort] sort: " + ex.Message);
            }
        }
    }

    [HarmonyPatch(typeof(ProgrammableChipHelper), "AddRow")]
    internal static class AddRowPatch
    {
        internal static string ChipId;
        internal static bool Active;

        private static void Prefix(CustomUIBuilder builder, string chipId, bool isActive)
        {
            ChipId = chipId;
            Active = isActive;
            try
            {
                int g = ChipInfo.Get(chipId).Group;
                if (OpenWindowPatch.Grouped && OpenWindowPatch.Building != null && g != OpenWindowPatch.LastGroup)
                {
                    OpenWindowPatch.LastGroup = g;
                    builder.AddLabel("<b><color=#C9A45C>" + ChipInfo.GroupName(g) + "</color></b>");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ProgrammableChipSort] header: " + ex.Message);
            }
        }

        private static void Finalizer() { ChipId = null; }
    }

    // AddRow 안의 BeginRow 바로 뒤에 칩 그림
    [HarmonyPatch(typeof(CustomUIBuilder), nameof(CustomUIBuilder.BeginRow))]
    internal static class BeginRowPatch
    {
        private const float IconH = 26f;
        private static readonly Color ActiveBg = new Color(0.36f, 0.78f, 0.62f, 0.28f); // 활성 줄 바탕 (연한 민트)

        private static void Postfix(CustomUIBuilder __instance)
        {
            string id = AddRowPatch.ChipId;
            if (id == null) return;
            AddRowPatch.ChipId = null; // 한 줄에 한 번만
            try
            {
                RectTransform row = __instance.CurrentContainer;
                if (row != null && row.GetComponent<UnityEngine.UI.Graphic>() == null)
                {
                    // 2.36.0: 활성 중인 줄 바탕 강조. 2.37.0: 줄 전체가 마우스를 받아 칩 툴팁을 띄운다 (비활성 줄은 투명 바탕)
                    var bg = row.gameObject.AddComponent<UnityEngine.UI.Image>();
                    bg.color = AddRowPatch.Active ? ActiveBg : new Color(0f, 0f, 0f, 0f);
                    bg.raycastTarget = true;
                    row.gameObject.AddComponent<ChipRowTooltip>().ChipId = id;
                }
                Sprite sp = ChipInfo.Get(id).Sprite;
                if (sp == null) { __instance.AddSpace(IconH); return; }
                float w = sp.rect.height > 0f ? IconH * sp.rect.width / sp.rect.height : IconH;
                __instance.AddImage(sp, w, IconH);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ProgrammableChipSort] icon: " + ex.Message);
            }
        }
    }

    // 아래 버튼 줄([가진 칩 모두 스캔] 뒤)에 정렬 전환 버튼
    [HarmonyPatch(typeof(CustomUIBuilder), nameof(CustomUIBuilder.AddButton))]
    internal static class AddButtonPatch
    {
        private static bool _adding;

        private static void Postfix(CustomUIBuilder __instance, string text)
        {
            GameItem chip = OpenWindowPatch.Building;
            if (chip == null || _adding) return;
            try
            {
                if (text != LocHelper.GetLocalizedUIOrDefault("ui_programmable_chip_btn_scan_all", "Scan All Owned Chips")) return;
                _adding = true;
                string label = PenLabelerAssist.Text.Get(OpenWindowPatch.Grouped ? "chip_sort_mode_category" : "chip_sort_mode_saved");
                __instance.AddButton(label, () =>
                {
                    OpenWindowPatch.Grouped = !OpenWindowPatch.Grouped;
                    EmporiumAudioPlayer.Instance?.PlayMatched();
                    Traverse.Create(typeof(ProgrammableChipHelper)).Method("Rebuild", chip).GetValue();
                });
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ProgrammableChipSort] button: " + ex.Message);
            }
            finally
            {
                _adding = false;
            }
        }
    }

    // 2.37.0: 목록 줄에 마우스를 올리면 그 칩 아이템의 게임 툴팁을 띄운다
    internal class ChipRowTooltip : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        internal string ChipId;
        private bool _hover;
        private static readonly Dictionary<string, RichText> Cache = new Dictionary<string, RichText>();

        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) { _hover = true; }
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) { Hide(); }
        private void OnDisable() { Hide(); }

        private void Hide()
        {
            if (!_hover) return;
            _hover = false;
            if (OverlayHandler.current != null) OverlayHandler.current.HideTooltip();
        }

        // 게임 아이템 툴팁 처리기가 매 프레임 "아래에 아이템 없음 → 숨김"을 하므로 그 뒤(LateUpdate)에 다시 띄운다
        private void LateUpdate()
        {
            if (!_hover || OverlayHandler.current == null || string.IsNullOrEmpty(ChipId)) return;
            RichText rt = Get(ChipId);
            if (rt != null) OverlayHandler.current.ShowTooltip(Input.mousePosition, new Vector2(32f, 0f), rt, 60);
        }

        private static RichText Get(string id)
        {
            if (Cache.TryGetValue(id, out RichText cached)) return cached;
            RichText rt = null;
            try
            {
                if (DirectoryMaster.Has<GameItem>(id))
                {
                    GameItem item = DirectoryMaster.Create<GameItem>(id);
                    if (item != null)
                    {
                        try { if (item is TooltipListener tl) rt = tl.GetTooltip(); }
                        finally { item.Destroy(); }
                    }
                }
            }
            catch (Exception ex) { Debug.LogWarning("[ProgrammableChipSort] tooltip " + id + ": " + ex.Message); }
            Cache[id] = rt;
            return rt;
        }
    }
}
