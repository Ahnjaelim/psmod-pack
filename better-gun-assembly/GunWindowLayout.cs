using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BetterGunAssembly
{
    // 총기 조립 창(총 더블클릭) 배치 바꾸기: 게임 회색 칸(MachineryPanel) 모양은 그대로, 위치만 총 주변으로.
    //
    //            [레일]
    //   [총열]  ( 총 그림 )  [개머리판]
    //       [총열 하부] [탄창]
    //                [특수1][특수2][특수3]
    //
    //  - 게임 창 = MachineryPanelRow 하나에 칸 8개를 5열로 놓은 것 (GunModHelper.CreateGunModWindow).
    //    칸 순서/인벤은 건드리지 않고 Validate 를 우리 배치로 바꾼다 (가게 증축 대형 수조 창과 같은 방식: 프리픽스로 게임 배치 대신).
    //  - 가운데 총 그림 = 인벤에 놓인 총 아이템 그림(rotator 아래 배경 + 부품 그림들)을 그대로 복사해 크게. 부품을 넣고 빼면 다시 그린다.
    internal static class GunWindowLayout
    {
        internal const string Stock = "mech_gun_tag_stock", Rail = "mech_gun_tag_rail", Magazine = "mech_gun_tag_magazine",
            Under = "mech_gun_tag_underbarrel", Barrel = "mech_gun_tag_barrel",
            Special1 = "mech_gun_tag_special1", Special2 = "mech_gun_tag_special2", Special3 = "mech_gun_tag_special3";

        internal const int Gap = 6;
        internal const int Pad = 10; // 0.3.7: 왼쪽 칸 판 안쪽 여백
        internal const string ViewName = "BGA_GunView";

        internal static bool IsGunRow(MachineryPanelRow row)
        {
            try { return row != null && row.GetPanel(Rail) != null && row.GetPanel(Special3) != null && row.GetPanel(Stock) != null; }
            catch { return false; }
        }

        private static bool layingOut;
        private static int frameSeen = -1, callsThisFrame;
        private static bool warnedLoop;

        internal static void Relayout(MachineryPanelRow row)
        {
            if (layingOut) return;
            if (Time.frameCount != frameSeen) { frameSeen = Time.frameCount; callsThisFrame = 0; }
            if (++callsThisFrame > 30)
            {
                if (!warnedLoop) { warnedLoop = true; Debug.LogWarning("[BetterGunAssembly] gun window relayout called too often in one frame; skipping"); }
                return;
            }
            layingOut = true;
            try
            {
                string[] roles = { Stock, Rail, Magazine, Under, Barrel, Special1, Special2, Special3 };
                var p = new Dictionary<string, MachineryPanel>();
                foreach (string r in roles)
                {
                    MachineryPanel panel = row.GetPanel(r);
                    if (panel == null) return;
                    ShrinkToNatural(panel);
                    p[r] = panel;
                }
                // 0.4.11: 칸마다 크기 따로 = 그 칸에 맞는 가장 큰 부품 (특수 칸은 작게). 총 자리는 실제 총 그림 크기
                Dictionary<string, Vector2Int> sz = SlotSizes(row, p, out int gunW, out int gunH);
                foreach (var kv in p) kv.Value.ResizePixels(sz[kv.Key].x, sz[kv.Key].y);
                int W(string r) => sz[r].x;
                int H(string r) => sz[r].y;

                // 레일 위 / 총열 왼쪽 / 개머리판 오른쪽 / 하부·탄창 아래 / 특수 맨 아래, 총 그림 기준으로 바짝
                const int LineGap = 14;                    // 칸 ↔ 총 그림 사이 (연결선 자리)
                int bandH = Mathf.Max(gunH, Mathf.Max(H(Barrel), H(Stock)));
                int midW = W(Stock) + LineGap + gunW + LineGap + W(Barrel); // 0.4.13: 총구가 오른쪽 → 개머리판 왼쪽, 총열 오른쪽
                int lowW = W(Under) + Gap + W(Magazine);
                int specW = W(Special1) + W(Special2) + W(Special3) + 2 * Gap;
                int contentW = Mathf.Max(Mathf.Max(midW, lowW), Mathf.Max(specW, W(Rail)));
                int midX = Pad + (contentW - midW) / 2;
                int gunX = midX + W(Stock) + LineGap;
                int gunCx = gunX + gunW / 2;
                int y0 = Pad, y1 = y0 + H(Rail) + LineGap, y2 = y1 + bandH + LineGap;
                int y3 = y2 + Mathf.Max(H(Under), H(Magazine)) + Gap;
                int lowX = Mathf.Clamp(gunCx - lowW / 2, Pad, Pad + contentW - lowW);
                int specX = Pad + (contentW - specW) / 2;
                var at = new Dictionary<string, Vector2Int>
                {
                    [Rail] = new Vector2Int(Mathf.Clamp(gunCx - W(Rail) / 2, Pad, Pad + contentW - W(Rail)), y0),
                    [Stock] = new Vector2Int(midX, y1 + (bandH - H(Stock)) / 2),
                    [Barrel] = new Vector2Int(gunX + gunW + LineGap, y1 + (bandH - H(Barrel)) / 2),
                    [Under] = new Vector2Int(lowX, y2),
                    [Magazine] = new Vector2Int(lowX + W(Under) + Gap, y2),
                    [Special1] = new Vector2Int(specX, y3),
                    [Special2] = new Vector2Int(specX + W(Special1) + Gap, y3),
                    [Special3] = new Vector2Int(specX + W(Special1) + W(Special2) + 2 * Gap, y3),
                };
                int slotsW = Pad + contentW + Pad;
                // 0.3.2: 오른쪽 부품 목록도 같은 창 안 (칸 판을 넓혀서 창 바탕이 둘 다 덮게)
                GunPartsPanel.PW = 160f; // 0.4.9: 1:1 대신 좁게 고정 (user)
                int width = slotsW + GunPartsPanel.FrameW;
                int height = y3 + Mathf.Max(H(Special1), Mathf.Max(H(Special2), H(Special3))) + Pad;

                foreach (var kv in at) Put(p[kv.Key], kv.Value.x, kv.Value.y);

                HideSeparators(row);
                // 칸 사이 배경: 게임은 구분선 뒤 받침(separatorBackings, 칸 색)으로 메운다. 0.2.1: 받침 하나를 창 전체 크기로
                Traverse.Create(row).Method("PlaceSeparator", 0, 0, 0, 0, 0, 0, width, height).GetValue();

                Traverse.Create(row).Property("widthPixels").SetValue(width);
                Traverse.Create(row).Property("heightPixels").SetValue(height);
                MachineryStyle.Place(row.inner, 0, 0, width, height);

                // 가운데 총 그림 + 연결선
                var view = new Rect(gunX, y1, gunW, bandH);
                GunView.Ensure(row, view, slotsW, height, at.ToDictionary(kv => kv.Key, kv => PanelRect(kv.Value.x, kv.Value.y, W(kv.Key), H(kv.Key))));

                row.handler.parent?.FindParentElement<GraphNodeStorage>()?.Validate();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[BetterGunAssembly] gun window relayout: " + ex);
            }
            finally
            {
                layingOut = false;
            }
        }

        // 0.4.6: 칸 크기 고정 (부품을 넣고 빼도 창이 줄었다 늘었다 하지 않게). 0.4.11: 칸마다 따로.
        //  칸 크기 = 빈 칸 여백 + 그 칸에 맞는 (이 총에 끼울 수 있는) 가장 큰 부품 모양(칸 수 x 격자). 지금 든 부품이 더 크면 그만큼.
        //  총 자리 = 실제 총 그림(부품 포함)의 몸통 중심 기준 좌우/위아래 큰 쪽 x2. 둘 다 그 총에선 줄이지 않는다
        private static readonly Dictionary<string, Vector2Int> sticky = new Dictionary<string, Vector2Int>();

        private static Dictionary<string, Vector2Int> SlotSizes(MachineryPanelRow row, Dictionary<string, MachineryPanel> p, out int gunW, out int gunH)
        {
            int grid = UISettings.current.gridSize;
            var sz = p.ToDictionary(kv => kv.Key, kv => new Vector2Int(kv.Value.widthPixels, kv.Value.heightPixels));
            gunW = 3 * grid;
            gunH = 2 * grid;
            try
            {
                PixelWindow win = row.handler?.FindParentElement<PixelWindow>();
                if (win == null) return sz;
                List<GameSlotInventory> slots = GraphUtils.FindAllChildrenType<GameSlotInventory>(win);
                GameItem gun = slots.Select(s => s.GetParentItem()).FirstOrDefault(g => g != null);
                if (gun == null) return sz;
                List<GunPartsBook.Part> parts = GunPartsBook.ForGun(gun.identifier);
                foreach (var kv in p)
                {
                    MachineryPanel panel = kv.Value;
                    GameSlotInventory slot = slots.FirstOrDefault(s => s.handler != null && s.handler.transform.IsChildOf(panel.handler.transform));
                    if (slot == null) continue;
                    int extraW = panel.widthPixels - slot.widthPixels, extraH = panel.heightPixels - slot.heightPixels;
                    string tag = GunPartsPanel.RoleTag(kv.Key);
                    int cw = 1, ch = 1;
                    foreach (GunPartsBook.Part part in parts)
                        if (GunPartsBook.SlotTag(part.SlotOrder) == tag) { cw = Mathf.Max(cw, part.W); ch = Mathf.Max(ch, part.H); }
                    sz[kv.Key] = Keep(gun.identifier + "/" + kv.Key, Mathf.Max(panel.widthPixels, extraW + cw * grid), Mathf.Max(panel.heightPixels, extraH + ch * grid));
                }
                // 특수 1~3 은 같은 크기로
                int sw = Mathf.Max(sz[Special1].x, Mathf.Max(sz[Special2].x, sz[Special3].x));
                int sh = Mathf.Max(sz[Special1].y, Mathf.Max(sz[Special2].y, sz[Special3].y));
                sz[Special1] = sz[Special2] = sz[Special3] = new Vector2Int(sw, sh);

                Vector2 half = GunView.HalfExtents(gun as GameItemElement);
                Vector2Int g = Keep(gun.identifier + "/gun", Mathf.Max(gunW, Mathf.CeilToInt(half.x * 2f)), Mathf.Max(grid, Mathf.CeilToInt(half.y * 2f)));
                gunW = g.x;
                gunH = g.y;
            }
            catch (Exception ex) { Debug.LogWarning("[BetterGunAssembly] slot sizes: " + ex.Message); }
            return sz;
        }

        private static Vector2Int Keep(string key, int w, int h)
        {
            if (sticky.TryGetValue(key, out Vector2Int old)) { w = Mathf.Max(w, old.x); h = Mathf.Max(h, old.y); }
            return sticky[key] = new Vector2Int(w, h);
        }

        private static Rect PanelRect(int x, int y, int w, int h) => new Rect(x, y, w, h);

        private static void Put(MachineryPanel panel, int x, int y)
        {
            panel.handler.rectTransform.anchoredPosition = new Vector2(x, -y);
        }

        private static void ShrinkToNatural(MachineryPanel p)
        {
            MachineryContainerUtils.TryResize(p.content, 0, 0);
            p.ResizePixels(0, 0);
        }

        private static void HideSeparators(MachineryPanelRow row)
        {
            foreach (string f in new[] { "separators", "separatorBackings" })
            {
                if (Traverse.Create(row).Field(f).GetValue() is System.Collections.IList list)
                    foreach (object o in list)
                        if (o is TreeNodeRender t && t.image != null) t.image.enabled = false;
            }
        }
    }

    // 게임 배치(5열 격자)를 건너뛰고 우리 배치만 (총기 조립 창일 때만)
    [HarmonyPatch(typeof(MachineryPanelRow), nameof(MachineryPanelRow.Validate))]
    internal static class GunWindowLayoutPatch
    {
        private static bool Prefix(MachineryPanelRow __instance)
        {
            if (!GunWindowLayout.IsGunRow(__instance)) return true;
            GunWindowLayout.Relayout(__instance);
            return false;
        }
    }

    // 가운데 총 그림: 총 아이템(GameItemElement)의 rotator 바로 아래 그림들(배경 + 부품)을 복사해 크게 그린다.
    // 0.2초마다 그림 목록이 바뀌었는지 보고 바뀌었으면 다시 만든다. 연결선(칸 → 총 그림 가장자리)도 같이.
    internal class GunView : MonoBehaviour
    {
        private const float Pad = 6f;
        private static readonly Color LineColor = new Color(0.75f, 0.75f, 0.75f, 0.45f);

        private MachineryPanelRow row;
        private Rect view;                          // row 좌표 (픽셀, 위에서 아래로 +)
        private Dictionary<string, Rect> panels;
        private RectTransform gunRoot;
        private readonly List<GameObject> lines = new List<GameObject>();
        private string signature = "";
        private float nextCheck;

        internal static void Ensure(MachineryPanelRow row, Rect view, int rowW, int rowH, Dictionary<string, Rect> panels)
        {
            RectTransform parent = row.inner.rectTransform;
            Transform existing = parent.Find(GunWindowLayout.ViewName);
            GunView gv;
            if (existing != null) gv = existing.GetComponent<GunView>();
            else
            {
                var go = new GameObject(GunWindowLayout.ViewName, typeof(RectTransform));
                go.transform.SetParent(parent, false);
                gv = go.AddComponent<GunView>();
            }
            gv.row = row;
            gv.view = view;
            gv.panels = panels;
            var rt = (RectTransform)gv.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
            rt.localScale = Vector3.one;
            gv.transform.SetAsLastSibling(); // 칸과 겹치지 않는 자리라 맨 위에 둬도 클릭을 막지 않는다 (raycast 끔)
            gv.signature = "";              // 배치가 바뀌었으니 다시 그리기
            gv.Refresh();
            // 0.3.0: 창 오른쪽 맞는 부품 목록 + 칸 이름표 누르면 그 칸 부품만
            try { GunPartsPanel.Ensure(row, panels, () => gv.FindGun(), rowW, rowH); }
            catch (Exception ex) { Debug.LogWarning("[BetterGunAssembly] parts panel: " + ex); }
        }

        private void Update()
        {
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 0.2f;
            Refresh();
        }

        internal GameItemElement FindGun()
        {
            try
            {
                PixelWindow win = row?.handler?.FindParentElement<PixelWindow>();
                if (win == null) return null;
                foreach (GameSlotInventory slot in GraphUtils.FindAllChildrenType<GameSlotInventory>(win))
                    if (slot.GetParentItem() is GameItemElement g) return g;
            }
            catch { }
            return null;
        }

        // 총 그림 범위의 반폭/반높이 (몸통 = 첫 그림 중심 기준, 큰 쪽). Rebuild 와 같은 계산
        internal static Vector2 HalfExtents(GameItemElement gun)
        {
            List<RectTransform> src = Sources(gun);
            if (src.Count == 0) return Vector2.zero;
            var corners = new Vector3[4];
            src[0].GetLocalCorners(corners);
            Matrix4x4 bm = Matrix4x4.TRS(src[0].localPosition, src[0].localRotation, src[0].localScale);
            Vector3 b0 = bm.MultiplyPoint3x4(corners[0]), b2 = bm.MultiplyPoint3x4(corners[2]);
            Vector2 c = new Vector2((b0.x + b2.x) / 2f, (b0.y + b2.y) / 2f);
            float hx = 0f, hy = 0f;
            foreach (RectTransform t in src)
            {
                t.GetLocalCorners(corners);
                Matrix4x4 m = Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale);
                foreach (Vector3 k in corners)
                {
                    Vector3 q = m.MultiplyPoint3x4(k);
                    hx = Mathf.Max(hx, Mathf.Abs(q.x - c.x));
                    hy = Mathf.Max(hy, Mathf.Abs(q.y - c.y));
                }
            }
            return new Vector2(hx, hy);
        }

        private static List<RectTransform> Sources(GameItemElement gun)
        {
            var list = new List<RectTransform>();
            RectTransform rot = gun?.rotator?.rectTransform;
            if (rot == null) return list;
            for (int i = 0; i < rot.childCount; i++)
            {
                var c = rot.GetChild(i) as RectTransform;
                if (c == null || !c.gameObject.activeSelf) continue;
                var img = c.GetComponent<Image>();
                if (img == null || !img.enabled || img.sprite == null) continue;
                list.Add(c);
            }
            return list;
        }

        private void Refresh()
        {
            if (row == null) return;
            GameItemElement gun = FindGun();
            List<RectTransform> src = Sources(gun);
            var sb = new StringBuilder();
            foreach (RectTransform c in src)
                sb.Append(c.GetComponent<Image>().sprite.name).Append('@').Append(c.localPosition).Append(c.localEulerAngles).Append(c.localScale).Append('|');
            string sig = sb.ToString();
            if (sig == signature && gunRoot != null) return;
            signature = sig;
            Rebuild(src);
        }

        private void Rebuild(List<RectTransform> src)
        {
            if (gunRoot != null) Destroy(gunRoot.gameObject);
            foreach (GameObject l in lines) if (l != null) Destroy(l);
            lines.Clear();

            var rootGo = new GameObject("gun", typeof(RectTransform));
            rootGo.transform.SetParent(transform, false);
            gunRoot = (RectTransform)rootGo.transform;
            gunRoot.anchorMin = gunRoot.anchorMax = new Vector2(0f, 1f);
            gunRoot.pivot = new Vector2(0.5f, 0.5f);
            gunRoot.sizeDelta = Vector2.zero;

            // 그림들의 범위 (rotator 좌표)
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            var corners = new Vector3[4];
            foreach (RectTransform c in src)
            {
                c.GetLocalCorners(corners);
                Matrix4x4 m = Matrix4x4.TRS(c.localPosition, c.localRotation, c.localScale);
                foreach (Vector3 k in corners)
                {
                    Vector3 q = m.MultiplyPoint3x4(k);
                    minX = Mathf.Min(minX, q.x); maxX = Mathf.Max(maxX, q.x);
                    minY = Mathf.Min(minY, q.y); maxY = Mathf.Max(maxY, q.y);
                }
            }

            Rect gunRect = view; // 그림이 없으면 연결선은 가운데 칸 가장자리로
            if (src.Count > 0 && maxX > minX && maxY > minY)
            {
                // 0.2.1: 인벤과 같은 크기(1배)로 고정, 가운데는 총 몸통(첫 그림 = 배경) 기준 → 부품을 넣어도 크기·위치가 안 바뀐다
                const float s = 1f;
                gunRoot.localScale = Vector3.one;
                RectTransform body = src[0];
                body.GetLocalCorners(corners);
                Matrix4x4 bm = Matrix4x4.TRS(body.localPosition, body.localRotation, body.localScale);
                Vector3 b0 = bm.MultiplyPoint3x4(corners[0]), b2 = bm.MultiplyPoint3x4(corners[2]);
                Vector2 center = new Vector2((b0.x + b2.x) / 2f, (b0.y + b2.y) / 2f);
                Vector2 viewCenter = new Vector2(view.x + view.width / 2f, -(view.y + view.height / 2f));
                gunRoot.anchoredPosition = viewCenter - center * s;
                // 연결선용 총 그림 범위 (row 좌표, 아래로 +)
                float left = viewCenter.x + (minX - center.x) * s, right = viewCenter.x + (maxX - center.x) * s;
                float top = -(viewCenter.y + (maxY - center.y) * s), bottom = -(viewCenter.y + (minY - center.y) * s);
                gunRect = Rect.MinMaxRect(left, top, right, bottom);

                foreach (RectTransform c in src)
                {
                    Image from = c.GetComponent<Image>();
                    var go = new GameObject("part", typeof(RectTransform));
                    go.transform.SetParent(gunRoot, false);
                    var rt = (RectTransform)go.transform;
                    rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.pivot = c.pivot;
                    rt.sizeDelta = c.rect.size;
                    rt.localPosition = c.localPosition;
                    rt.localRotation = c.localRotation;
                    rt.localScale = c.localScale;
                    var img = go.AddComponent<Image>();
                    img.sprite = from.sprite;
                    img.color = from.color;
                    img.material = from.material;
                    img.type = from.type;
                    img.raycastTarget = false;
                }
            }

            // 0.4.5: 총 그림 위에 마우스 → 그 총의 게임 툴팁 (GunTooltipPatch)
            if (src.Count > 0)
            {
                var hov = new GameObject("BGA_GunHover", typeof(RectTransform));
                hov.transform.SetParent(transform, false);
                var hrt = (RectTransform)hov.transform;
                hrt.anchorMin = hrt.anchorMax = new Vector2(0f, 1f);
                hrt.pivot = new Vector2(0f, 1f);
                hrt.anchoredPosition = new Vector2(gunRect.x, -gunRect.y);
                hrt.sizeDelta = new Vector2(gunRect.width, gunRect.height);
                hov.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
                hov.AddComponent<GunHover>().view = this;
                lines.Add(hov);
            }

            // 연결선: 칸 가장자리 가운데 → 총 그림 가장자리
            if (panels == null) return;
            float gx0 = gunRect.xMin, gx1 = gunRect.xMax, gy0 = gunRect.yMin, gy1 = gunRect.yMax;
            if (panels.TryGetValue(GunWindowLayout.Rail, out Rect r)) VLine(r.center.x, r.yMax, gy0);
            if (panels.TryGetValue(GunWindowLayout.Stock, out r)) HLine(r.center.y, r.xMax, gx0);
            if (panels.TryGetValue(GunWindowLayout.Barrel, out r)) HLine(r.center.y, gx1, r.xMin);
            // 0.4.12: 아래 칸들은 대각선 (칸 위 가운데 → 총 아래 가장자리, 총 가운데 쪽으로 모이게)
            float gcx = (gx0 + gx1) / 2f;
            if (panels.TryGetValue(GunWindowLayout.Under, out r)) SLine(new Vector2(r.center.x, r.yMin), new Vector2(Mathf.Clamp(Mathf.Lerp(gcx, r.center.x, 0.5f), gx0 + 2, gx1 - 2), gy1));
            if (panels.TryGetValue(GunWindowLayout.Magazine, out r)) SLine(new Vector2(r.center.x, r.yMin), new Vector2(Mathf.Clamp(Mathf.Lerp(gcx, r.center.x, 0.5f), gx0 + 2, gx1 - 2), gy1));
        }

        private void VLine(float x, float yFrom, float yTo)
        {
            if (yTo <= yFrom) return;
            Line(new Rect(Mathf.Round(x), yFrom, 1f, yTo - yFrom));
        }

        private void HLine(float y, float xFrom, float xTo)
        {
            if (xTo <= xFrom) return;
            Line(new Rect(xFrom, Mathf.Round(y), xTo - xFrom, 1f));
        }

        // 기운 선 (row 좌표, 아래로 +). 1픽셀 두께 판을 돌려서
        private void SLine(Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 1f) return;
            if (Mathf.Abs(d.x) < 1f) { VLine(a.x, Mathf.Min(a.y, b.y), Mathf.Max(a.y, b.y)); return; }
            var go = new GameObject("line", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(a.x, -a.y);
            rt.sizeDelta = new Vector2(len, 1f);
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg);
            var img = go.AddComponent<Image>();
            img.color = LineColor;
            img.raycastTarget = false;
            lines.Add(go);
        }

        private void Line(Rect r)
        {
            var go = new GameObject("line", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(r.x, -r.y);
            rt.sizeDelta = new Vector2(r.width, r.height);
            var img = go.AddComponent<Image>();
            img.color = LineColor;
            img.raycastTarget = false;
            lines.Add(go);
        }
    }

    internal class GunHover : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        internal static GunView Current;
        internal GunView view;
        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) => Current = view;
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) { if (Current == view) Current = null; }
        private void OnDisable() { if (Current == view) Current = null; }
    }

    // 게임 ItemTooltipHandler 는 매 프레임 마우스 아래 아이템을 찾아 툴팁을 띄우고 없으면 숨긴다.
    // 그 뒤에 아무것도 못 찾았고 총 그림 위면 총 툴팁 (Shift 자세히 보기 포함). 가게 증축 수조 툴팁과 같은 방식
    [HarmonyPatch(typeof(ItemTooltipHandler), "OnEventUpdate")]
    internal static class GunTooltipPatch
    {
        private static void Postfix(ItemTooltipHandler __instance)
        {
            GunView gv = GunHover.Current;
            if (gv == null) return;
            try
            {
                if (UIDragHandler.isDraggingAnyUI || (ItemMouseDragHandler.current != null && ItemMouseDragHandler.current.IsDraggingItem)) return;
                if (Traverse.Create(__instance).Field("currentTooltipListener").GetValue() != null) return;
                if (!(gv.FindGun() is TooltipListener gun) || !gun.HasTooltip()) return;
                bool adv = Traverse.Create(__instance).Field("advanced").GetValue() is bool ab && ab;
                OverlayHandler.current.ShowTooltip(Input.mousePosition, __instance.tooltipTranslation,
                    adv ? gun.GetTooltipAdvanced() : gun.GetTooltip(), 60);
            }
            catch (Exception ex)
            {
                GunHover.Current = null;
                Debug.LogWarning("[BetterGunAssembly] gun tooltip: " + ex.Message);
            }
        }
    }
}
