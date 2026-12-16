using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BetterGunAssembly
{
    // 총기 부품 도감: 게임 문서 아이템(종이 책)으로 만든 부품 목록. (개인 편의성 패치 2.46.4 에서 옮겨 옴)
    //  - 게임의 모드용 종이 책 API(ModHelper.RegisterPaperBook)로 등록한다. 아이템 id = pqt_gun_parts_book.
    //  - 내용은 게임 데이터에서 직접 만든다: 부품마다 아이콘, 이름, 부위, 능력치(툴팁과 같은 값), 기본가, 장착 가능한 총.
    //    장착 가능 여부는 각 총의 실제 부품 칸이 그 부품을 받는지(칸 규칙 + 부품의 총 제한)로 판정한다.
    //  - 세이브에 든 책 아이템이 사라지지 않게 모드 켤 때 빈 책을 먼저 등록하고, 게임을 불러온 뒤 내용을 채워 다시 등록한다.
    //  - 세이브마다 한 번, 가게 인벤에 책을 한 권 넣어 준다 (모드 데이터 gun_parts_book_given).
    internal static class GunPartsBook
    {
        private const string BookId = "gun_parts_book";
        // 개인 편의성 패치 시절 id 그대로 (세이브에 든 책이 사라지지 않게)
        private const string ItemId = "pqt_gun_parts_book";
        // 2.45.1: 키를 바꿈. 2.45.0 은 메인 인벤이 꽉 차 있으면 책을 못 넣고도 "줬음"으로 표시했다.
        private const string GivenKey = "gun_parts_book_given2";
        private const string Title = "총기 부품 도감";

        private const float W = 314f, H = 402f; // 게임 기본 수첩 크기 (2배로 표시)
        private const float Left = 20f, Right = 294f;
        private const string Ink = "#2B2622", Faint = "#79746E", Plus = "#2E6B2E", Minus = "#9A3B1E";

        private static bool filled, hooked;
        private static List<Part> parts = new List<Part>(); // 표에 그릴 부품 (게임 불러온 뒤 채움)

        private static string ModId => BetterGunAssemblyMod.ModId;

        // 모드 켤 때: 빈 책 등록 (세이브의 책 아이템을 되살릴 수 있게 아이템 id 를 먼저 등록)
        // 0.4.1: 도감(문서 아이템)은 일단 꺼 둠 (user). 부품 자료(Collect)는 조립 창 부품 목록이 계속 쓴다. 다시 켜려면 true
        internal static readonly bool BookEnabled = false;

        internal static void Register()
        {
            if (!BookEnabled) return;
            try
            {
                if (!filled) ModHelper.RegisterPaperBook(ModId, NewBook(false));
                if (!hooked)
                {
                    hooked = true;
                    ModHelper.OnPaperOpened(ModId, BookId, ui =>
                    {
                        try { AttachTable(ui); }
                        catch (Exception ex) { Debug.LogWarning("[BetterGunAssembly] gun parts table: " + ex); }
                    });
                }
            }
            catch (Exception ex) { Debug.LogWarning("[BetterGunAssembly] gun parts book register: " + ex.Message); }
        }

        // 게임 불러온 뒤: 내용 채우기 + 세이브당 한 권 지급
        internal static void OnGameLoadedLate()
        {
            try
            {
                if (!filled)
                {
                    List<Part> list = Collect();
                    if (list.Count > 0)
                    {
                        parts = list;
                        if (BookEnabled) ModHelper.RegisterPaperBook(ModId, NewBook(true));
                        filled = true;
                    }
                }
            }
            catch (Exception ex) { Debug.LogWarning("[BetterGunAssembly] gun parts book build: " + ex.Message); }

            if (!BookEnabled) return;
            try
            {
                if (ModHelper.GetModData(ModId, GivenKey) == "1") return;
                // 이미 가게 어딘가에 있으면 안 준다
                if (PlayerStore.Instance.FindAllItem().Any(i => i.identifier == ItemId))
                {
                    ModHelper.SetModData(ModId, GivenKey, "1");
                    return;
                }
                GameItem book = ModHelper.SpawnPaperItem(ModId, BookId);
                if (book == null) return;
                ModHelper.SetItemOwnerShip(book, true);
                // 메인 인벤 → 뒤 카운터 → 앞 카운터 순서로, 실제로 들어간 곳이 있을 때만 "줬음"
                Action<GameItem>[] places = { ModHelper.MoveItemToInventory, ModHelper.MoveItemToBackCounter, ModHelper.MoveItemToFrontCounter };
                foreach (var put in places)
                {
                    try { put(book); } catch { }
                    if (book.parentInventory != null) break;
                }
                if (book.parentInventory != null)
                {
                    ModHelper.SetModData(ModId, GivenKey, "1");
                    Debug.Log("[BetterGunAssembly] gun parts book given");
                }
                else
                {
                    Debug.LogWarning("[BetterGunAssembly] gun parts book: no room anywhere, will try again next load");
                    try { book.Destroy(); } catch { }
                }
            }
            catch (Exception ex) { Debug.LogWarning("[BetterGunAssembly] gun parts book give: " + ex.Message); }
        }

        // ---- 데이터 ----

        internal class Part
        {
            public string Id;
            public string Name, Atlas, SpriteName, Slot;
            public string[] StatCells; // StatTags 순서, 능력치 열마다 한 칸
            public int[] Flat, Pct;    // StatTags 순서 원래 숫자 (고정값 / 퍼센트)
            public HashSet<string> Guns = new HashSet<string>(); // 끼울 수 있는 총 id
            public int W = 1, H = 1; // 칸 수 (돌리지 않은 모양). 조립 창 칸 크기 고정용 (0.4.6)
            public int SlotOrder;
            public long Value;
        }

        // 조립 창 옆 부품 목록(GunPartsPanel)이 쓰는 것들
        internal static List<Part> ForGun(string gunId) =>
            string.IsNullOrEmpty(gunId) ? new List<Part>() : parts.Where(p => p.Guns.Contains(gunId)).ToList();
        internal static int StatCount => StatTags.Length;
        internal static string StatName(int c) => GunHelper.IDToString(StatTags[c].pct);
        internal static string SlotTag(int slotOrder) => slotOrder >= 0 && slotOrder < Slots.Length ? Slots[slotOrder].tag : null;

        private static readonly (string tag, string name)[] Slots =
        {
            ("MOD_RAIL_TAG", "상부 레일 (조준경)"),
            ("MOD_BARREL_TAG", "총구"),
            ("MOD_MAGAZINE_TAG", "탄창"),
            ("MOD_UNDER_RAIL_TAG", "하부 레일"),
            ("MOD_STOCK_TAG", "개머리판"),
            ("MOD_SPECIAL_TAG", "내부 부품"),
        };

        private static readonly (string pct, string flat)[] StatTags =
        {
            ("GUN_FIREPOWER_TAG", "MOD_BASE_FIREPOWER_TAG"),
            ("GUN_STYLE_TAG", "MOD_BASE_STYLE_TAG"),
            ("GUN_RELIABILITY_TAG", "MOD_BASE_RELIABILITY_TAG"),
            ("GUN_RECOIL_TAG", "MOD_BASE_RECOIL_TAG"),
            ("GUN_ERGONOMICS_TAG", "MOD_BASE_ERGONOMICS_TAG"),
            ("GUN_ACCURACY_TAG", "MOD_BASE_ACCURACY_TAG"),
        };

        // 2.46.3: 총 선택 상자용. 부품 칸이 있는 총 (id, 이름)
        private static List<(string id, string name)> guns = new List<(string id, string name)>();

        private static List<Part> Collect()
        {
            var parts = new List<Part>();
            GunModDirectory modDir = Object.FindObjectOfType<GunModDirectory>();
            if (modDir?.factoryDictionary == null) return parts;
            GunsItemDirectory gunDir = Object.FindObjectOfType<GunsItemDirectory>();

            var made = new List<GameItem>();
            var gunSlots = new List<(string id, List<GameSlotInventory> slots)>();
            guns = new List<(string id, string name)>();
            try
            {
                // 시험용 총: 실제 부품 칸이 그 부품을 받는지로 장착 가능 여부를 판정한다
                if (gunDir?.factoryDictionary != null)
                    foreach (string id in gunDir.factoryDictionary.Keys.ToList())
                    {
                        GameItem gun = Make(id, made);
                        if (gun == null || !gun.IsTag("ADV_GUN_TAG") || gun.contentWindow == null) continue;
                        var slots = GraphUtils.FindAllChildrenType<GameSlotInventory>(gun.contentWindow);
                        if (slots.Count == 0) continue;
                        gunSlots.Add((id, slots));
                        gunNames[id] = gun.GetDisplayName();
                    }

                foreach (string id in modDir.factoryDictionary.Keys.ToList())
                {
                    GameItem mod = Make(id, made);
                    if (mod == null || !mod.IsTag("WEAPON_MOD_TAG")) continue;

                    int slotOrder = Slots.Length;
                    for (int s = 0; s < Slots.Length; s++)
                        if (mod.IsTag(Slots[s].tag)) { slotOrder = s; break; }

                    var gunIds = new HashSet<string>();
                    foreach (var g in gunSlots)
                        if (g.slots.Any(slot => Accepts(slot, mod))) gunIds.Add(g.id);

                    parts.Add(new Part
                    {
                        Guns = gunIds,
                        Id = id,
                        Name = mod.GetDisplayName(),
                        Atlas = mod.spriteAtlasPath,
                        SpriteName = mod.spritePath,
                        Slot = slotOrder < Slots.Length ? Slots[slotOrder].name : "기타",
                        SlotOrder = slotOrder,
                        StatCells = StatTags.Select(t => StatCell(mod, t.pct, t.flat)).ToArray(),
                        Flat = StatTags.Select(t => mod.GetTagReadonly(t.flat).GetInt()).ToArray(),
                        Pct = StatTags.Select(t => mod.GetTagReadonly(t.pct).GetInt()).ToArray(),
                        Value = mod.unitValue,
                        W = Mathf.Max(1, mod.modifiedShape != null ? mod.modifiedShape.globalWidth : 1),
                        H = Mathf.Max(1, mod.modifiedShape != null ? mod.modifiedShape.globalHeight : 1),
                    });
                }
            }
            finally
            {
                foreach (GameItem i in made)
                {
                    try { i.Destroy(); } catch { }
                }
            }
            // 부품이 하나라도 맞는 총만 선택 상자에 (이름은 지우기 전에 읽어 둔 것)
            foreach (var g in gunSlots)
                if (parts.Any(p => p.Guns.Contains(g.id))) guns.Add((g.id, gunNames.TryGetValue(g.id, out string n) ? n : g.id));
            return parts.OrderBy(p => p.SlotOrder).ToList();
        }

        private static readonly Dictionary<string, string> gunNames = new Dictionary<string, string>();

        // 게임 GameSlotInventory 의 칸 검사 중 "규칙" 부분만 (칸이 비었는지, 크기 등은 안 본다)
        private static bool Accepts(GameSlotInventory slot, GameItem mod)
        {
            try { return AnyTrue(mod.mayInventoryAddItemFunc, mod, slot) && AnyTrue(slot.mayInventoryAddItemFunc, mod, slot); }
            catch { return false; }
        }

        // 게임과 같은 판정: 함수가 없으면 통과, 여러 개면 하나라도 true 면 통과
        private static bool AnyTrue(Func<GameItem, GameInventory, bool> f, GameItem item, GameInventory inv)
        {
            if (f == null) return true;
            foreach (Delegate d in f.GetInvocationList())
                if (((Func<GameItem, GameInventory, bool>)d)(item, inv)) return true;
            return false;
        }

        private static GameItem Make(string id, List<GameItem> made)
        {
            try
            {
                GameItem item = DirectoryMaster.Create<GameItem>(id);
                if (item == null) return null;
                made.Add(item);
                ModHelper.SetItemOwnerShip(item, true); // 총 칸 규칙이 "내 총 / 내 부품"만 받는다
                return item;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[BetterGunAssembly] gun parts book: " + id + ": " + ex.Message);
                return null;
            }
        }

        // 능력치 한 칸: 고정값(+8)과 퍼센트(+15%)를 위아래로. 둘 다 0 이면 빈칸.
        private static string StatCell(GameItem mod, string pct, string flat)
        {
            int f = mod.GetTagReadonly(flat).GetInt();
            int p = mod.GetTagReadonly(pct).GetInt();
            var bits = new List<string>();
            if (f != 0) bits.Add(Colored((f > 0 ? "+" : "") + f, f > 0));
            if (p != 0) bits.Add(Colored((p > 0 ? "+" : "") + p + "%", p > 0));
            return string.Join("\n", bits);
        }

        private static string Colored(string s, bool good) => "<color=" + (good ? Plus : Minus) + ">" + s + "</color>";

        // ---- 책 ----
        // 2.46.0: 쪽 넘기기 대신 한 쪽에 표 하나. 게임 종이 UI에는 스크롤이 없어서, 책이 열릴 때 쪽 위에 Unity ScrollRect 표를 직접 붙인다.

        private const string TableName = "PQT_GunPartsTable";
        private const float TX = 18f, TY = 38f, TW = 280f, TH = 336f; // 표 자리 (수첩 설계 좌표)
        private const float FontSize = 6.5f;                         // 설계 단위 (화면 2배 = 13px)
        // 2.46.1 열: 아이콘 | 이름 | 능력치 6개(화력·스타일·신뢰성·반동·인체공학·명중률) | 기본가. 장착 가능한 총 열은 뺐다.
        private const float IconX = 0f, IconW = 16f, NameX = 19f, NameW = 58f, StatX = 79f, StatW = 27f, PriceX = 243f, PriceW = 32f;

        private static PaperBookData NewBook(bool withParts)
        {
            var book = new PaperBookData
            {
                id = BookId,
                title = Title,
                background = "notebook_manual",
                designWidth = W,
                designHeight = H,
                width = W * 2f,
                height = H * 2f,
                item = new PaperItemData
                {
                    id = ItemId,
                    name = Title,
                    description = "총기 부품의 능력치와 장착 가능한 총을 정리한 수첩.",
                    value = 0,
                    important = false,
                },
            };
            book.chrome = PaperStarters.DefaultChrome(new Vector2(W, H), 2f, flip: false, pageIndicator: false);
            var page = new PaperPageData { name = "1" };
            page.elements.Add(new PaperElementData
            {
                type = "text", x = Left, y = 16, w = 200, h = 18, text = Title, style = "header",
                fontSize = 13, color = Ink, align = "left", valign = "top", wrap = false,
            });
            if (!withParts)
                page.elements.Add(new PaperElementData
                {
                    type = "text", x = Left, y = 44, w = Right - Left, h = 40, text = "게임을 불러오면 부품 목록이 채워집니다.",
                    style = "body", fontSize = 10, color = Faint, align = "left", valign = "top", wrap = true,
                });
            book.pages.Add(page);
            return book;
        }

        // 2.46.2: 능력치 머리칸 체크박스 = 필터. 켠 능력치를 모두 바꾸는 부품만 보인다 (여러 개 켜면 AND). 책을 닫아도 유지.
        private static readonly bool[] statFilter = new bool[6];
        private const float HeadH = 19f, BodyY = 22f;

        private static void AttachTable(PaperUI ui)
        {
            if (ui?.Content == null || parts.Count == 0) return;
            if (ui.Content.Find(TableName) != null) return;
            TextMeshProUGUI sample = ui.Content.GetComponentsInChildren<TextMeshProUGUI>(true).FirstOrDefault();

            RectTransform root = Rect(TableName, ui.Content, TX, TY, TW, TH);

            // 머리줄 (고정): 능력치마다 체크박스 + 이름
            for (int c = 1; c < StatTags.Length; c += 2) Stripe(root, StatX + c * StatW, 0, StatW, HeadH);
            Cell(root, sample, NameX, 8, NameW, 10, "<b>이름</b>", Faint, TextAlignmentOptions.TopLeft);
            Cell(root, sample, PriceX, 8, PriceW, 10, "<b>기본가</b>", Faint, TextAlignmentOptions.TopRight);
            var boxes = new Image[StatTags.Length];
            Action refill = null;
            for (int c = 0; c < StatTags.Length; c++)
            {
                int col = c;
                float x = StatX + c * StatW;
                Cell(root, sample, x, 8, StatW - 2f, 10, "<b>" + GunHelper.IDToString(StatTags[c].pct) + "</b>", Faint, TextAlignmentOptions.TopRight);
                // 머리칸 전체가 누르는 자리
                RectTransform hitRt = Rect("filter", root, x, 0, StatW, HeadH);
                var hitImg = hitRt.gameObject.AddComponent<Image>();
                hitImg.color = new Color(0, 0, 0, 0);
                var btn = hitRt.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                // 체크박스: 테두리 + 안쪽 채움
                RectTransform box = Rect("box", hitRt, StatW - 8f, 1f, 6f, 6f);
                var border = box.gameObject.AddComponent<Image>();
                border.color = Hex(Ink, 0.7f);
                border.raycastTarget = false;
                RectTransform inner = Rect("inner", box, 0.8f, 0.8f, 4.4f, 4.4f);
                var innerImg = inner.gameObject.AddComponent<Image>();
                innerImg.raycastTarget = false;
                boxes[c] = innerImg;
                btn.onClick.AddListener(() =>
                {
                    statFilter[col] = !statFilter[col];
                    try { AudioManager.Instance?.Play("interface_click"); } catch { }
                    refill?.Invoke();
                });
            }
            Bar(root, 0, HeadH + 0.5f, TW - 4, 0.6f, Hex(Ink, 0.5f));
            BuildGunSelect(root, sample, () => refill?.Invoke());

            // 스크롤 영역
            RectTransform viewport = Rect("viewport", root, 0, BodyY, TW - 5, TH - BodyY);
            var hit = viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0); // 휠/끌기를 받는 투명 판
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform rows = Rect("rows", viewport, 0, 0, TW - 5, 0);

            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = rows;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.inertia = false;
            scroll.scrollSensitivity = 14f;

            // 스크롤 막대
            RectTransform track = Rect("scrollbar", root, TW - 3, BodyY, 3, TH - BodyY);
            var trackImg = track.gameObject.AddComponent<Image>();
            trackImg.color = Hex(Ink, 0.08f);
            RectTransform area = Stretch("area", track);
            RectTransform handle = Stretch("handle", area);
            var handleImg = handle.gameObject.AddComponent<Image>();
            handleImg.color = Hex(Ink, 0.45f);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = handle;
            bar.targetGraphic = handleImg;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

            refill = () =>
            {
                for (int c = 0; c < boxes.Length; c++)
                    boxes[c].color = statFilter[c] ? Hex(Ink, 0.85f) : Hex("#F3EBDD", 1f);
                FillRows(rows, sample);
                scroll.verticalNormalizedPosition = 1f;
            };
            refill();
        }

        private static void FillRows(RectTransform rows, TextMeshProUGUI sample)
        {
            for (int i = rows.childCount - 1; i >= 0; i--) Object.Destroy(rows.GetChild(i).gameObject);
            rows.DetachChildren();

            float y = 0f;
            foreach (var group in parts.GroupBy(p => p.Slot))
            {
                List<Part> shown = group.Where(Passes).ToList();
                if (shown.Count == 0) continue;
                Bar(rows, 0, y, TW - 5, 11, Hex("#B8A98F", 0.35f));
                Cell(rows, sample, 2, y + 1.5f, TW - 9, 10, "<b>" + group.Key + "</b>", Ink, TextAlignmentOptions.TopLeft);
                y += 13f;
                foreach (Part p in shown)
                {
                    float h = 16f;
                    h = Mathf.Max(h, Cell(rows, sample, NameX, y + 1, NameW, 0, p.Name, Ink, TextAlignmentOptions.TopLeft) + 2);
                    for (int c = 0; c < p.StatCells.Length; c++)
                    {
                        if (p.StatCells[c].Length > 0)
                            h = Mathf.Max(h, Cell(rows, sample, StatX + c * StatW, y + 1, StatW - 2f, 0, p.StatCells[c], Ink, TextAlignmentOptions.TopRight) + 2);
                    }
                    Cell(rows, sample, PriceX, y + 1, PriceW, 0, p.Value.ToString("N0"), Faint, TextAlignmentOptions.TopRight);
                    Icon(rows, p, IconX, y + 1, IconW, 14);
                    Bar(rows, 0, y + h, TW - 5, 0.4f, Hex("#C9BFAE", 1f));
                    y += h + 1.5f;
                }
                y += 3f;
            }
            if (y == 0f)
            {
                Cell(rows, sample, 2, 4, TW - 9, 0, gunFilter != null ? "이 총에 맞으면서 고른 능력치를 모두 올려 주는 부품이 없습니다." : "고른 능력치를 모두 올려 주는 부품이 없습니다.", Faint, TextAlignmentOptions.TopLeft);
                y = 20f;
            }
            rows.sizeDelta = new Vector2(TW - 5, y);
            rows.anchoredPosition = Vector2.zero;
            // 능력치 열 구분: 한 열 건너 옅은 세로 띠 (글 뒤에 깔리게 맨 앞 자식으로)
            for (int c = 1; c < StatTags.Length; c += 2) Stripe(rows, StatX + c * StatW, 0, StatW, y).SetAsFirstSibling();
        }

        private static string gunFilter; // null = 모든 총

        private static bool Passes(Part p)
        {
            if (gunFilter != null && !p.Guns.Contains(gunFilter)) return false;
            for (int c = 0; c < statFilter.Length && c < p.StatCells.Length; c++)
                if (statFilter[c] && p.Flat[c] <= 0 && p.Pct[c] <= 0) return false;
            return true;
        }

        // 표 위(제목 오른쪽) 총 선택 상자: 누르면 아래로 목록이 펼쳐지고, 고르면 접힌다.
        private const float SelX = 150f, SelY = -21f, SelW = 128f, SelH = 13f, OptH = 11f;

        private static void BuildGunSelect(RectTransform root, TextMeshProUGUI sample, Action refill)
        {
            if (guns.Count == 0) return;
            Cell(root, sample, SelX - 22, SelY + 3, 20, 10, "총기", Faint, TextAlignmentOptions.TopRight);
            RectTransform sel = Rect("gun_select", root, SelX, SelY, SelW, SelH);
            var selImg = sel.gameObject.AddComponent<Image>();
            selImg.color = Hex(Ink, 0.6f);
            RectTransform face = Rect("face", sel, 0.6f, 0.6f, SelW - 1.2f, SelH - 1.2f);
            var faceImg = face.gameObject.AddComponent<Image>();
            faceImg.color = Hex("#F3EBDD", 1f);
            faceImg.raycastTarget = false;
            var label = MakeText(sel, sample, 4, 2.5f, SelW - 16, 9, "", Ink, TextAlignmentOptions.TopLeft);
            MakeText(sel, sample, SelW - 11, 2.5f, 8, 9, "▼", Faint, TextAlignmentOptions.Top);
            Action relabel = () => label.text = gunFilter == null ? "모든 총" : (guns.FirstOrDefault(g => g.id == gunFilter).name ?? gunFilter);
            relabel();

            // 펼친 목록 (처음엔 숨김, 표 위에 겹치게 맨 마지막 자식)
            var options = new List<(string id, string name)> { (null, "모든 총") };
            options.AddRange(guns);
            RectTransform list = Rect("gun_options", root, SelX, SelY + SelH, SelW, options.Count * OptH + 1.2f);
            var listImg = list.gameObject.AddComponent<Image>();
            listImg.color = Hex(Ink, 0.6f);
            for (int i = 0; i < options.Count; i++)
            {
                var opt = options[i];
                RectTransform row = Rect("option", list, 0.6f, 0.6f + i * OptH, SelW - 1.2f, OptH);
                var rowImg = row.gameObject.AddComponent<Image>();
                rowImg.color = Hex("#F3EBDD", 1f);
                var b = row.gameObject.AddComponent<Button>();
                var cb = b.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = Hex("#D9CBB2", 1f);
                cb.pressedColor = Hex("#C9BFAE", 1f);
                cb.selectedColor = Color.white;
                b.colors = cb;
                b.targetGraphic = rowImg;
                MakeText(row, sample, 4, 1.5f, SelW - 8, 9, opt.name, Ink, TextAlignmentOptions.TopLeft);
                b.onClick.AddListener(() =>
                {
                    gunFilter = opt.id;
                    list.gameObject.SetActive(false);
                    relabel();
                    try { AudioManager.Instance?.Play("interface_click"); } catch { }
                    refill();
                });
            }
            list.SetAsLastSibling();
            list.gameObject.SetActive(false);

            var selBtn = sel.gameObject.AddComponent<Button>();
            selBtn.transition = Selectable.Transition.None;
            selBtn.onClick.AddListener(() =>
            {
                list.gameObject.SetActive(!list.gameObject.activeSelf);
                if (list.gameObject.activeSelf) list.SetAsLastSibling();
                try { AudioManager.Instance?.Play("interface_click"); } catch { }
            });
        }

        private static TextMeshProUGUI MakeText(Transform parent, TextMeshProUGUI sample, float x, float y, float w, float h, string text, string color, TextAlignmentOptions align)
        {
            RectTransform rt = Rect("text", parent, x, y, w, h);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (sample != null) { t.font = sample.font; t.fontSharedMaterial = sample.fontSharedMaterial; }
            t.fontSize = FontSize;
            t.richText = true;
            t.enableWordWrapping = false;
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.alignment = align;
            t.raycastTarget = false;
            t.color = Hex(color, 1f);
            t.text = text;
            return t;
        }

        private static RectTransform Stripe(Transform parent, float x, float y, float w, float h)
        {
            RectTransform rt = Rect("stripe", parent, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = Hex("#B8A98F", 0.14f);
            img.raycastTarget = false;
            return rt;
        }

        private static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            PaperUI.SetRect(rt, x, y, w, h);
            return rt;
        }

        private static RectTransform Stretch(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        // 글칸. h = 0 이면 글 높이에 맞춘다. 실제 높이를 돌려준다.
        private static float Cell(Transform parent, TextMeshProUGUI sample, float x, float y, float w, float h, string text, string color, TextAlignmentOptions align)
        {
            RectTransform rt = Rect("cell", parent, x, y, w, 10);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (sample != null) { t.font = sample.font; t.fontSharedMaterial = sample.fontSharedMaterial; }
            t.fontSize = FontSize;
            t.richText = true;
            t.enableWordWrapping = true;
            t.alignment = align;
            t.raycastTarget = false;
            t.color = Hex(color, 1f);
            t.text = text;
            float ph = h > 0 ? h : Mathf.Ceil(t.GetPreferredValues(text, w, 0f).y);
            rt.sizeDelta = new Vector2(w, ph);
            return ph;
        }

        private static void Icon(Transform parent, Part p, float x, float y, float w, float h)
        {
            if (string.IsNullOrEmpty(p.Atlas) || string.IsNullOrEmpty(p.SpriteName)) return;
            Sprite sp = RenderHandler.TryLoadFromAtlas(p.Atlas, p.SpriteName);
            if (sp == null) return;
            var img = Rect("icon", parent, x, y, w, h).gameObject.AddComponent<Image>();
            img.sprite = sp;
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        private static void Bar(Transform parent, float x, float y, float w, float h, Color c)
        {
            var img = Rect("bar", parent, x, y, w, h).gameObject.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = false;
        }

        private static Color Hex(string hex, float alpha)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            c.a = alpha;
            return c;
        }
    }
}
