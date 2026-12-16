using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BetterGunAssembly
{
    // 총기 조립 창 오른쪽에 붙는 "맞는 부품" 목록 (0.3.0, 1단계: 목록 + 보유 수 + 칸 필터).
    //  - 창(PixelWindow) 안에 자식으로 붙여서 창과 같이 움직이고 같이 닫힌다. 게임 기계 창 색(MachineryStyle)을 쓴다.
    //  - 내용: 총기 도감(GunPartsBook)이 계산한 "이 총에 맞는 부품"을 부위별로. 바뀌는 능력치만 한 줄, 보유 수 (가게 전체, 총에 끼운 건 뺌).
    //  - [전체] / [보유만] 버튼. 조립 창의 칸 이름표를 누르면 그 칸 부품만 (다시 누르면 전체).
    internal class GunPartsPanel : MonoBehaviour
    {
        private const string PanelName = "BGA_PartsPanel", PickName = "BGA_SlotPick";
        // 0.3.8: 안쪽 폭은 왼쪽 칸 판 폭에 맞춘다 (1:1). GunWindowLayout 이 배치 전에 정한다
        internal static float PW = 190f;
        private float builtW;
        // 0.3.4: 게임 칸(MachineryPanel)과 같은 테두리 + 이름표 판 안에 넣는다. 판 안쪽 여백 = 게임 값 (좌우/아래 4, 위 18)
        internal const int FramePad = 4, FrameTop = 18;
        internal static int FrameW => (int)PW + FramePad * 2;
        // 0.3.3: 위쪽 = 체크박스 세 줄 (보유 중 | 능력치 3개씩 두 줄). 탭 두 개는 없앴다.
        private const float TabsY = 2f, CheckH = 10f, ListY = 37f, Margin = 2f;
        private const float NameSize = 7f, SmallSize = 6f;

        private static readonly Color Plus = Hex("9cdb73"), Minus = Hex("dba873"), Dim = Hex("79746e");

        private static bool ownedOnly;      // 창을 다시 열어도 유지
        private string slotFilter;          // 칸 역할 키 (mech_gun_tag_...), null = 전체

        private Func<GameItemElement> findGun;
        private MachineryPanel frame;
        private MachineryPanel leftFrame; // 0.4.2: 왼쪽 칸 판도 같은 테두리 (이름표 없음)
        private MachineryPanelRow rowRef;
        private TextMeshProUGUI sample;
        private RectTransform rows;
        private ScrollRect scroll;
        private TextMeshProUGUI filterLabel;
        private Image ownedBox;
        private readonly Image[] statBoxes = new Image[6];
        // 능력치 필터: 켠 능력치를 모두 바꾸는 부품만 (총기 도감과 같은 규칙, 창을 다시 열어도 유지)
        private static readonly bool[] statFilter = new bool[6];
        private readonly Dictionary<string, Image> pickMarks = new Dictionary<string, Image>();
        // 0.3.9: 목록 줄에 마우스를 올리면 왼쪽 그 부품 칸이 살짝 밝아진다
        private readonly Dictionary<string, Image> slotGlows = new Dictionary<string, Image>();
        private string shownKey = "";
        private float nextCheck;

        // 0.3.1: 창 뿌리(PixelWindow.rectTransform)는 크기가 0 이라 거기 붙이면 높이 0 으로 찌그러졌다.
        //        크기를 아는 칸 배치 판(row.inner) 오른쪽 바깥에 직접 좌표로 붙인다. 위로 창 제목줄(TOP_PADDING)만큼 올린다.
        internal static void Ensure(MachineryPanelRow row, Dictionary<string, Rect> slotRects, Func<GameItemElement> findGun, int rowW, int rowH)
        {
            if (row?.inner == null) return;
            RectTransform host = row.inner.rectTransform;
            Transform existing = host.Find(PanelName);
            GunPartsPanel panel = existing != null ? existing.GetComponent<GunPartsPanel>() : null;
            if (panel != null && panel.builtW != PW)
            {
                // 폭이 바뀌면 새로 만든다 (안쪽 조각들이 폭 기준으로 놓여 있어서)
                if (panel.frame != null) Destroy(panel.frame.handler.gameObject);
                if (panel.leftFrame != null) Destroy(panel.leftFrame.handler.gameObject);
                panel.gameObject.name = PanelName + "_old";
                Destroy(panel.gameObject);
                panel = null;
            }
            if (panel == null) { panel = Create(host); panel.builtW = PW; }
            var prt = (RectTransform)panel.transform;
            prt.anchorMin = prt.anchorMax = new Vector2(0f, 1f);
            prt.pivot = new Vector2(0f, 1f);
            // 0.3.2: 같은 창 안, 칸들 오른쪽 (rowW = 칸들 폭)
            int fx = rowW; // 0.3.7: rowW 에 왼쪽 판 오른쪽 여백(Pad)까지 들어 있다
            if (panel.frame == null)
            {
                panel.frame = new MachineryPanel("부품 목록");
                panel.frame.handler.SetParent(row.inner);
                panel.frame.handler.gameObject.name = "BGA_PartsFrame";
            }
            if (panel.leftFrame == null)
            {
                panel.leftFrame = new MachineryPanel();
                panel.leftFrame.handler.SetParent(row.inner);
                panel.leftFrame.handler.gameObject.name = "BGA_SlotsFrame";
            }
            panel.leftFrame.ResizePixels(rowW, rowH);
            MachineryStyle.Place(panel.leftFrame.handler, 0, 0, rowW, rowH);
            panel.leftFrame.handler.transform.SetAsFirstSibling(); // 칸들 / 총 그림 뒤
            panel.frame.ResizePixels(FrameW, rowH);
            MachineryStyle.Place(panel.frame.handler, fx, 0, FrameW, rowH);
            panel.frame.handler.transform.SetAsLastSibling();
            prt.anchoredPosition = new Vector2(fx + FramePad, -FrameTop);
            prt.sizeDelta = new Vector2(PW, rowH - FrameTop - FramePad);
            panel.transform.SetAsLastSibling();
            panel.findGun = findGun;
            panel.rowRef = row;
            panel.BuildSlotPicks(row, slotRects);
            panel.shownKey = "";
            panel.Refresh();
        }

        private static GunPartsPanel Create(RectTransform host)
        {
            var go = new GameObject(PanelName, typeof(RectTransform));
            go.transform.SetParent(host, false);
            var rt = (RectTransform)go.transform;

            var p = go.AddComponent<GunPartsPanel>();
            p.sample = host.GetComponentsInChildren<TextMeshProUGUI>(true).FirstOrDefault();

            // 테두리 + 바탕 (게임 기계 창 색)
            // 바탕은 창 것을 그대로 (투명 판: 뒤로 클릭이 새지 않게만)
            go.AddComponent<Image>().color = new Color(0, 0, 0, 0); // 0.3.5: 판 회색 그대로 (투명, 뒤로 클릭만 막음)
            RectTransform face = Stretch("face", rt, 0f);


            p.ownedBox = p.Check(face, 2, TabsY, 60, "보유 중", () => { ownedOnly = !ownedOnly; p.Refresh(true); });
            p.filterLabel = p.Text(face, 66, TabsY + 1, PW - 70, 10, "", SmallSize, MachineryStyle.BODY_TEXT, TextAlignmentOptions.TopRight);
            for (int c = 0; c < GunPartsBook.StatCount && c < 6; c++)
            {
                int col = c;
                float cx = 2 + (c % 3) * (PW / 3f), cy = TabsY + 11 + (c / 3) * 11;
                p.statBoxes[c] = p.Check(face, cx, cy, PW / 3f - 4, GunPartsBook.StatName(c), () => { statFilter[col] = !statFilter[col]; p.Refresh(true); });
            }
            Bar(face, 0, ListY - 3, PW, 1, MachineryStyle.RULE);

            // 스크롤 목록
            RectTransform viewport = TopLeft("viewport", face, Margin, ListY, PW - 2 - Margin * 2 - 4, 0);
            viewport.anchorMin = new Vector2(0f, 0f);
            viewport.anchorMax = new Vector2(0f, 1f);
            viewport.offsetMin = new Vector2(Margin, Margin);
            viewport.offsetMax = new Vector2(Margin + PW - 2 - Margin * 2 - 4, -ListY);
            viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            viewport.gameObject.AddComponent<RectMask2D>();
            p.rows = TopLeft("rows", viewport, 0, 0, viewport.sizeDelta.x, 0);
            p.rows.sizeDelta = new Vector2(PW - 2 - Margin * 2 - 4, 0);

            p.scroll = viewport.gameObject.AddComponent<ScrollRect>();
            p.scroll.content = p.rows;
            p.scroll.viewport = viewport;
            p.scroll.horizontal = false;
            p.scroll.movementType = ScrollRect.MovementType.Clamped;
            p.scroll.inertia = false;
            p.scroll.scrollSensitivity = 20f;

            RectTransform track = TopLeft("scrollbar", face, 0, ListY, 3, 0);
            track.anchorMin = new Vector2(1f, 0f);
            track.anchorMax = new Vector2(1f, 1f);
            track.pivot = new Vector2(1f, 1f);
            track.offsetMin = new Vector2(-Margin - 3, Margin);
            track.offsetMax = new Vector2(-Margin, -ListY);
            track.gameObject.AddComponent<Image>().color = MachineryStyle.CELL_COLOR;
            RectTransform handle = Stretch("handle", Stretch("area", track, 0f), 0f);
            var hImg = handle.gameObject.AddComponent<Image>();
            hImg.color = MachineryStyle.SLIDER_FILL;
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = handle;
            bar.targetGraphic = hImg;
            p.scroll.verticalScrollbar = bar;
            p.scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            return p;
        }

        // 조립 창 칸 이름표 위 투명 버튼 (이름표 줄만 덮어서 아이템 넣는 칸은 안 가린다)
        private void BuildSlotPicks(MachineryPanelRow row, Dictionary<string, Rect> slotRects)
        {
            RectTransform parent = row.inner.rectTransform;
            Transform old = parent.Find(PickName);
            if (old != null) Destroy(old.gameObject);
            pickMarks.Clear();
            slotGlows.Clear();
            var holder = new GameObject(PickName, typeof(RectTransform));
            holder.transform.SetParent(parent, false);
            var hrt = (RectTransform)holder.transform;
            hrt.anchorMin = hrt.anchorMax = new Vector2(0f, 1f);
            hrt.pivot = new Vector2(0f, 1f);
            hrt.anchoredPosition = Vector2.zero;
            hrt.sizeDelta = Vector2.zero;
            holder.transform.SetAsLastSibling();
            foreach (var kv in slotRects)
            {
                string role = kv.Key;
                Rect r = kv.Value;
                var glow = TopLeft("glow", hrt, r.x, r.y, r.width, r.height).gameObject.AddComponent<Image>();
                glow.color = new Color(1f, 0.95f, 0.6f, 0f);
                glow.raycastTarget = false;
                slotGlows[role] = glow;
                RectTransform b = TopLeft("pick", hrt, r.x, r.y, r.width, MachineryStyle.CONTENT_Y);
                var img = b.gameObject.AddComponent<Image>();
                img.color = new Color(1f, 1f, 1f, 0f);
                var btn = b.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() =>
                {
                    slotFilter = slotFilter == role ? null : role;
                    try { AudioManager.Instance?.Play("interface_click"); } catch { }
                    Refresh(true);
                });
                pickMarks[role] = img;
            }
        }

        // 0.3.2: 창이 막 열릴 땐 아직 숨김 상태라 글 높이가 0 으로 재져서 줄이 겹쳤다 → 보일 때만 그리고, 켜질 때 다음 프레임에 다시
        private void OnEnable()
        {
            shownKey = "";
            nextCheck = 0f;
        }

        // 0.4.5: 한 번 → 더블클릭 (user). 같은 부품을 0.35초 안에 두 번 (끌지 않고) 누르면 탈착
        private GameItem lastClickItem;
        private float lastClickTime;
        // 0.4.4: 왼쪽 칸에 끼워진 부품을 (끌지 않고) 한 번 누르면 탈착 → 메인 인벤.
        //        게임 끌기는 누른 채 움직여야 시작되고, 그냥 눌렀다 떼는 건 게임이 아무것도 안 한다
        private GameItem pressItem;
        private Vector3 pressPos;
        private bool pressDragged;

        private void WatchSlotClicks()
        {
            try
            {
                var drag = ItemMouseDragHandler.current;
                if (Input.GetMouseButtonDown(0))
                {
                    pressItem = null;
                    pressDragged = false;
                    if (ItemPinHelper.BlocksClicks || (drag != null && drag.IsDraggingItem)) return;
                    pressPos = Input.mousePosition;
                    GameItemElement el = RenderHandler.RaycastElement<GameItemElement>(pressPos);
                    if (el != null && IsInThisGun(el)) pressItem = el;
                }
                else if (pressItem != null && Input.GetMouseButton(0))
                {
                    if (drag != null && drag.IsDraggingItem) pressDragged = true;
                    float th = drag != null ? Mathf.Max(2f, drag.dragThreshold) : 4f;
                    if ((Input.mousePosition - pressPos).magnitude >= th) pressDragged = true;
                }
                else if (pressItem != null && Input.GetMouseButtonUp(0))
                {
                    GameItem it = pressItem;
                    pressItem = null;
                    if (pressDragged || !IsInThisGun(it)) { lastClickItem = null; return; }
                    if (lastClickItem != it || Time.unscaledTime - lastClickTime > 0.35f)
                    {
                        lastClickItem = it;
                        lastClickTime = Time.unscaledTime;
                        return;
                    }
                    lastClickItem = null;
                    var from = it.parentInventory;
                    PutAway(it);
                    if (it.parentInventory != from)
                    {
                        try { AudioManager.Instance?.Play("interface_click"); } catch { }
                        Refresh(true);
                    }
                }
            }
            catch (Exception ex) { pressItem = null; Debug.LogWarning("[BetterGunAssembly] detach: " + ex.Message); }
        }

        private bool IsInThisGun(GameItem it)
        {
            GameItemElement gun = findGun?.Invoke();
            return gun != null && it != gun && it.parentInventory is GameSlotInventory s && s.GetParentItem() == gun;
        }

        private void Update()
        {
            WatchSlotClicks();
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 1f; // 보유 수는 1초마다 다시 센다
            Refresh();
        }

        private void Refresh(bool force = false)
        {
            GameItemElement gun = null;
            try { gun = findGun?.Invoke(); } catch { }
            string gunId = gun?.identifier;
            List<GunPartsBook.Part> list = GunPartsBook.ForGun(gunId);
            Dictionary<string, int> owned = CountOwned(list);
            string key = gunId + "|" + ownedOnly + "|" + slotFilter + "|" + string.Join("", statFilter.Select(b => b ? "1" : "0")) + "|" + string.Join(",", owned.Select(k => k.Key + k.Value));
            if (!force && key == shownKey) return;
            if (!gameObject.activeInHierarchy) { shownKey = ""; return; }
            shownKey = key;

            SetCheck(ownedBox, ownedOnly);
            for (int c = 0; c < statBoxes.Length; c++) if (statBoxes[c] != null) SetCheck(statBoxes[c], statFilter[c]);
            foreach (var kv in pickMarks) kv.Value.color = kv.Key == slotFilter ? new Color(1f, 0.95f, 0.6f, 0.28f) : new Color(1f, 1f, 1f, 0f);
            filterLabel.text = slotFilter != null ? SlotName(slotFilter) + "만" : "";

            FillRows(list, owned);
        }

        private static Dictionary<string, int> CountOwned(List<GunPartsBook.Part> list)
        {
            var ids = new HashSet<string>(list.Select(p => p.Id));
            var count = ids.ToDictionary(i => i, i => 0);
            try
            {
                foreach (GameItem i in PlayerStore.Instance.FindAllItem())
                {
                    if (i == null || !ids.Contains(i.identifier)) continue;
                    // 총에 이미 끼운 부품은 빼고
                    if (i.parentInventory is GameSlotInventory s && s.GetParentItem() != null && s.GetParentItem().IsTag("ADV_GUN_TAG")) continue;
                    count[i.identifier] += Mathf.Max(1, i.unitCount);
                }
            }
            catch { }
            return count;
        }

        private void FillRows(List<GunPartsBook.Part> list, Dictionary<string, int> owned)
        {
            for (int i = rows.childCount - 1; i >= 0; i--) Destroy(rows.GetChild(i).gameObject);
            rows.DetachChildren();
            float w = rows.sizeDelta.x;
            float y = 0f;
            string wantTag = slotFilter != null ? RoleTag(slotFilter) : null;

            foreach (var group in list.GroupBy(p => p.SlotOrder).OrderBy(g => g.Key))
            {
                string tag = GunPartsBook.SlotTag(group.Key);
                if (wantTag != null && tag != wantTag) continue;
                List<GunPartsBook.Part> shown = group.Where(p => (!ownedOnly || owned.TryGetValue(p.Id, out int n) && n > 0) && PassesStats(p)).ToList();
                if (shown.Count == 0) continue;

                Bar(rows, 0, y, w, 11, MachineryStyle.LABEL_PLATE);
                Text(rows, 3, y + 1.5f, w - 6, 9, TagName(tag), SmallSize, MachineryStyle.LABEL_TEXT, TextAlignmentOptions.TopLeft);
                y += 13f;

                foreach (GunPartsBook.Part p in shown.OrderByDescending(p => owned.TryGetValue(p.Id, out int n) ? n : 0))
                {
                    int have = owned.TryGetValue(p.Id, out int c) ? c : 0;
                    float a = have > 0 ? 1f : 0.45f;
                    const float CountW = 30f, InstallW = 0f; // 0.4.7: [장착] 열 없앰 (줄 누르면 장착)
                    float textW = w - 22 - CountW - InstallW;
                    float nameH = Mathf.Ceil(Text(rows, 21, y + 2, textW, 0, p.Name, NameSize, Alpha(MachineryStyle.VALUE_TEXT, a), TextAlignmentOptions.TopLeft, wrap: true));
                    float statH = Mathf.Ceil(Text(rows, 21, y + 2 + nameH, w - 22 - CountW - 2, 0, StatLine(p, a), SmallSize, Alpha(MachineryStyle.BODY_TEXT, a), TextAlignmentOptions.TopLeft, wrap: true));
                    Text(rows, w - InstallW - CountW, y + 2, CountW - 2, 9, have > 0 ? "보유 " + have : "-", SmallSize, have > 0 ? MachineryStyle.VALUE_TEXT : Dim, TextAlignmentOptions.TopRight);
                    // 0.4.16: 기본 가격 (보유 수 아래)
                    Text(rows, w - InstallW - CountW - 6, y + 11, CountW + 4, 9, p.Value.ToString("N0") + " ₵", SmallSize, Alpha(MachineryStyle.BODY_TEXT, a), TextAlignmentOptions.TopRight);
                    Icon(rows, p, 2, y + 2, 16, 16, a);
                    float h = Mathf.Max(20f, nameH + statH + 4f);
                    // 0.3.6: 마우스 오버 시 줄이 살짝 밝아짐 (글 위에 덮는 반투명 판, 스크롤 끌기는 부모로 넘어감)
                    var hover = TopLeft("hover", rows, 0, y, w, h).gameObject.AddComponent<Image>();
                    hover.color = new Color(1f, 1f, 1f, 0f);
                    var rh = hover.gameObject.AddComponent<RowHover>();
                    rh.img = hover;
                    rh.onHover = on => GlowSlot(tag, on);
                    // 0.4.7: 재고가 있으면 줄 자체를 누르면 장착 (끌어서 스크롤하면 눌림으로 안 친다)
                    if (have > 0)
                    {
                        GunPartsBook.Part part = p;
                        var btn = hover.gameObject.AddComponent<Button>();
                        btn.transition = Selectable.Transition.None;
                        btn.onClick.AddListener(() => Install(part));
                    }
                    Bar(rows, 0, y + h, w, 1, MachineryStyle.RULE);
                    y += h + 1f;
                }
                y += 3f;
            }
            if (y == 0f)
            {
                Text(rows, 2, 4, w - 4, 0, "조건에 맞는 부품이 없습니다.", SmallSize, Dim, TextAlignmentOptions.TopLeft, wrap: true);
                y = 20f;
            }
            rows.sizeDelta = new Vector2(w, y);
            rows.anchoredPosition = Vector2.zero;
        }

        // 가게에 있는 그 부품 하나를 지금 총의 맞는 칸에 넣는다. 빈 칸 먼저, 없으면 같은 종류 칸의 부품을 메인 인벤으로 빼고 바꿔 낀다
        private void Install(GunPartsBook.Part part)
        {
            bool ok = false;
            try
            {
                GameItemElement gun = findGun?.Invoke();
                PixelWindow win = gun != null ? FindWindow() : null;
                if (gun == null || win == null) return;
                GameItem item = PlayerStore.Instance.FindAllItem().FirstOrDefault(i => i != null && i.identifier == part.Id && !IsMounted(i));
                if (item == null) return;
                List<GameSlotInventory> slots = GraphUtils.FindAllChildrenType<GameSlotInventory>(win).ToList();

                foreach (GameSlotInventory slot in slots)
                {
                    if (slot.childItems.Count > 0 || !GraphUtils.CanAccept(slot, item)) continue;
                    GraphUtils.TryAcceptOnce(slot, item, 1);
                    ok = true;
                    break;
                }
                if (!ok)
                {
                    string tag = GunPartsBook.SlotTag(part.SlotOrder);
                    foreach (GameSlotInventory slot in slots)
                    {
                        GameItem old = slot.childItems.FirstOrDefault();
                        if (old == null || tag == null || !old.IsTag(tag)) continue;
                        PutAway(old);
                        if (old.parentInventory == slot) continue; // 메인 인벤이 꽉 참
                        if (GraphUtils.CanAccept(slot, item))
                        {
                            GraphUtils.TryAcceptOnce(slot, item, 1);
                            ok = true;
                            break;
                        }
                        GraphUtils.TryAcceptOnce(slot, old, 1); // 못 끼우면 되돌림
                    }
                }
            }
            catch (Exception ex) { Debug.LogWarning("[BetterGunAssembly] install: " + ex); }
            if (ok) try { AudioManager.Instance?.Play("interface_click"); } catch { }
            Refresh(true);
        }

        // 0.4.10: 뗀 부품 놓을 곳 = 메인 인벤 → 앞 테이블(카운터) → 뒤 테이블. 인벤이 꽉 차도 떼어지게
        private static void PutAway(GameItem item)
        {
            var from = item.parentInventory;
            Action<GameItem>[] places = { ModHelper.MoveItemToInventory, ModHelper.MoveItemToFrontCounter, ModHelper.MoveItemToBackCounter };
            foreach (var put in places)
            {
                try { put(item); } catch { }
                if (item.parentInventory != from) return;
            }
        }

        private PixelWindow FindWindow()
        {
            try { return rowRef?.handler?.FindParentElement<PixelWindow>(); } catch { return null; }
        }

        private static bool IsMounted(GameItem i) =>
            i.parentInventory is GameSlotInventory s && s.GetParentItem() != null && s.GetParentItem().IsTag("ADV_GUN_TAG");

        private void GlowSlot(string tag, bool on)
        {
            foreach (var kv in slotGlows)
                if (kv.Value != null)
                    kv.Value.color = new Color(1f, 0.95f, 0.6f, on && RoleTag(kv.Key) == tag ? 0.12f : 0f);
        }

        private void OnDisable()
        {
            GlowSlot(null, false);
        }

        private static bool PassesStats(GunPartsBook.Part p)
        {
            for (int c = 0; c < statFilter.Length && c < p.Flat.Length; c++)
                if (statFilter[c] && p.Flat[c] <= 0 && p.Pct[c] <= 0) return false; // 0.4.15: 올려 주는 부품만
            return true;
        }

        // 바뀌는 능력치만: "명중률 +15%  반동 -5"
        private static string StatLine(GunPartsBook.Part p, float a)
        {
            var bits = new List<string>();
            for (int c = 0; c < GunPartsBook.StatCount && c < p.Flat.Length; c++)
            {
                var vals = new List<string>();
                if (p.Flat[c] != 0) vals.Add(Colored((p.Flat[c] > 0 ? "+" : "") + p.Flat[c], p.Flat[c] > 0, a));
                if (p.Pct[c] != 0) vals.Add(Colored((p.Pct[c] > 0 ? "+" : "") + p.Pct[c] + "%", p.Pct[c] > 0, a));
                if (vals.Count > 0) bits.Add(GunPartsBook.StatName(c) + " " + string.Join(" ", vals));
            }
            return bits.Count > 0 ? string.Join("   ", bits) : "능력치 변화 없음";
        }

        private static string Colored(string s, bool good, float a) =>
            "<color=#" + ColorUtility.ToHtmlStringRGBA(Alpha(good ? Plus : Minus, a)) + ">" + s + "</color>";

        internal static string RoleTag(string role)
        {
            if (role == GunWindowLayout.Rail) return "MOD_RAIL_TAG";
            if (role == GunWindowLayout.Barrel) return "MOD_BARREL_TAG";
            if (role == GunWindowLayout.Magazine) return "MOD_MAGAZINE_TAG";
            if (role == GunWindowLayout.Under) return "MOD_UNDER_RAIL_TAG";
            if (role == GunWindowLayout.Stock) return "MOD_STOCK_TAG";
            return "MOD_SPECIAL_TAG";
        }

        private static string TagName(string tag)
        {
            switch (tag)
            {
                case "MOD_RAIL_TAG": return SlotName(GunWindowLayout.Rail);
                case "MOD_BARREL_TAG": return SlotName(GunWindowLayout.Barrel);
                case "MOD_MAGAZINE_TAG": return SlotName(GunWindowLayout.Magazine);
                case "MOD_UNDER_RAIL_TAG": return SlotName(GunWindowLayout.Under);
                case "MOD_STOCK_TAG": return SlotName(GunWindowLayout.Stock);
                case "MOD_SPECIAL_TAG": return "특수";
                default: return "기타";
            }
        }

        // 조립 창 이름표와 같은 글 (특수 1~3 은 "특수")
        private static string SlotName(string role)
        {
            if (role == GunWindowLayout.Special1 || role == GunWindowLayout.Special2 || role == GunWindowLayout.Special3) return "특수";
            try { return LocHelper.GetLocalizedMechanic(role); } catch { return role; }
        }

        // ---- UI 조각 ----

        // 체크박스 + 글. 줄 전체가 누르는 자리. 안쪽 채움 Image 를 돌려준다 (SetCheck 로 켜고 끔)
        private Image Check(RectTransform parent, float x, float y, float w, string label, Action onClick)
        {
            RectTransform rt = TopLeft("check", parent, x, y, w, CheckH);
            rt.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                try { AudioManager.Instance?.Play("interface_click"); } catch { }
                onClick();
            });
            RectTransform box = TopLeft("box", rt, 0, 1.5f, 7, 7);
            var border = box.gameObject.AddComponent<Image>();
            border.color = MachineryStyle.LABEL_PLATE;
            border.raycastTarget = false;
            var inner = TopLeft("inner", box, 1, 1, 5, 5).gameObject.AddComponent<Image>();
            inner.raycastTarget = false;
            Text(rt, 10, 1, w - 10, 9, label, SmallSize, MachineryStyle.BODY_TEXT, TextAlignmentOptions.TopLeft);
            SetCheck(inner, false);
            return inner;
        }

        private static void SetCheck(Image inner, bool on) => inner.color = on ? MachineryStyle.PROGRESS_FILL : MachineryStyle.CELL_COLOR;

        private TextMeshProUGUI Text(RectTransform parent, float x, float y, float w, float h, string text, float size, Color color, TextAlignmentOptions align)
        {
            RectTransform rt = TopLeft("text", parent, x, y, w, h);
            var t = MakeTmp(rt, text, size, color, align, false);
            return t;
        }

        // 글칸 (h = 0 이면 글 높이에 맞춤). 실제 높이를 돌려준다.
        private float Text(RectTransform parent, float x, float y, float w, float h, string text, float size, Color color, TextAlignmentOptions align, bool wrap)
        {
            RectTransform rt = TopLeft("text", parent, x, y, w, 10);
            var t = MakeTmp(rt, text, size, color, align, wrap);
            float ph = h > 0 ? h : Mathf.Ceil(t.GetPreferredValues(text, w, 0f).y);
            rt.sizeDelta = new Vector2(w, ph);
            return ph;
        }

        private TextMeshProUGUI MakeTmp(RectTransform rt, string text, float size, Color color, TextAlignmentOptions align, bool wrap)
        {
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (sample != null) { t.font = sample.font; t.fontSharedMaterial = sample.fontSharedMaterial; }
            t.fontSize = size;
            t.richText = true;
            t.enableWordWrapping = wrap;
            if (!wrap) t.overflowMode = TextOverflowModes.Ellipsis;
            t.alignment = align;
            t.raycastTarget = false;
            t.color = color;
            t.text = text;
            return t;
        }

        private static void Icon(RectTransform parent, GunPartsBook.Part p, float x, float y, float w, float h, float a)
        {
            if (string.IsNullOrEmpty(p.Atlas) || string.IsNullOrEmpty(p.SpriteName)) return;
            Sprite sp = RenderHandler.TryLoadFromAtlas(p.Atlas, p.SpriteName);
            if (sp == null) return;
            var img = TopLeft("icon", parent, x, y, w, h).gameObject.AddComponent<Image>();
            img.sprite = sp;
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.color = new Color(1f, 1f, 1f, a);
        }

        private static void Bar(RectTransform parent, float x, float y, float w, float h, Color c)
        {
            var img = TopLeft("bar", parent, x, y, w, h).gameObject.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = false;
        }

        private static RectTransform TopLeft(string name, Transform parent, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        private static RectTransform Stretch(string name, Transform parent, float inset)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        private static Color Alpha(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color c);
            return c;
        }
    }

    // 목록 줄 마우스 오버 효과
    internal class RowHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        internal Image img;
        internal Action<bool> onHover;
        private bool on;

        public void OnPointerEnter(PointerEventData e) => Set(true);
        public void OnPointerExit(PointerEventData e) => Set(false);
        private void OnDisable() => Set(false);
        private void OnDestroy() { if (on) onHover?.Invoke(false); }

        private void Set(bool v)
        {
            on = v;
            if (img != null) img.color = new Color(1f, 1f, 1f, v ? 0.07f : 0f);
            onHover?.Invoke(v);
        }

        // 0.4.14: 줄이 다시 그려지거나(장착 / 1초마다 보유 수) 창이 움직이면 "나감"이 안 와서 강조가 남았다 → 매 프레임 마우스가 정말 위에 있는지 확인
        private void LateUpdate()
        {
            if (!on) return;
            Canvas canvas = GetComponentInParent<Canvas>();
            Camera cam = canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (!RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, Input.mousePosition, cam)) Set(false);
        }
    }
}
