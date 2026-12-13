using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TradeEnhancer
{
    // 재고 페이지 선택기 (게임 1.0.1.5 새 기능, "재고 페이지: 2/2" + < >): 게임은 관심사 줄(infoHost) 안에 만든다.
    // 우리 거래창에선 왼쪽 칸이 좁아 겹치므로 거래창 가운데 아래(버튼 줄 바로 아래)로 옮긴다 (0.10.25).
    // 0.10.33: 컴팩트 모양 [<] 1/5 [>] (민트 테두리 칸 + 검정 20% 바탕, 글자는 숫자만).
    // 게임이 목록을 고칠 때마다 새로 만들므로 매 프레임 자리/모양을 다시 잡는다.
    internal partial class ClientWindow
    {
        private static readonly Regex PageNums = new Regex(@"(\d+)\s*/\s*(\d+)");

        private void PlaceStockPages(RectTransform prt, NegotiationTabletFrame f)
        {
            if (f == null || f.infoHost == null) return;
            // 게임은 누를 때마다 지우고 새로 만든다. 지운 것(Destroy)은 프레임 끝까지 남아 있어서 Find 는 옛것만 찾고
            // 새것이 한 프레임 원래 자리에 보였다 (0.10.30) → 같은 이름 전부 옮긴다
            foreach (Transform child in f.infoHost)
                if (child.name == "StockPages") PlaceOne(prt, f, child as RectTransform);
        }

        private void PlaceOne(RectTransform prt, NegotiationTabletFrame f, RectTransform r)
        {
            if (r == null) return;
            float w = PageArrow * 2f + PageGap * 2f + PageLabelW;
            CompactPages(r, f, w);
            var tl = new Vector2(0f, 1f);
            if (r.pivot != tl) r.pivot = tl;
            Rect tr = prt.rect;
            var local = new Vector3(tr.xMin + (TabletW - w) * 0.5f, tr.yMax - StockPagesY, 0f);
            Vector3 want = prt.TransformPoint(local);
            if ((r.position - want).sqrMagnitude > 1e-6f) r.position = want;
        }

        private void CompactPages(RectTransform root, NegotiationTabletFrame f, float w)
        {
            var size = new Vector2(w, PageArrow);
            if (root.sizeDelta != size) root.sizeDelta = size;
            TMP_FontAsset pixel = f.sectionHeader != null ? f.sectionHeader.font : null;
            Arrow(root.Find("Prev") as RectTransform, 0f, "<", pixel);
            Arrow(root.Find("Next") as RectTransform, PageArrow + PageGap * 2f + PageLabelW, ">", pixel);

            var label = root.Find("Label")?.GetComponent<TMP_Text>();
            if (label == null) return;
            Place(label.rectTransform, PageArrow + PageGap, 0f, PageLabelW, PageArrow, false);
            Match m = PageNums.Match(label.text ?? "");
            if (m.Success)
            {
                string s = m.Groups[1].Value + "/" + m.Groups[2].Value;
                if (label.text != s) label.text = s;
            }
            if (pixel != null && label.font != pixel) label.font = pixel;
            if (label.enableAutoSizing) label.enableAutoSizing = false;
            if (label.fontSize != PageFont) label.fontSize = PageFont;
            if (label.color != SoftWhite) label.color = SoftWhite;
            if (label.alignment != TextAlignmentOptions.Center) label.alignment = TextAlignmentOptions.Center;
        }

        // 게임 화살표 그림 버튼 → 민트 테두리 칸 + 가운데 글자. 끝 페이지(누를 수 없음)는 흐리게
        private void Arrow(RectTransform r, float x, string glyph, TMP_FontAsset pixel)
        {
            if (r == null) return;
            Place(r, x, 0f, PageArrow, PageArrow, false);
            var btn = r.GetComponent<Button>();
            var img = r.GetComponent<Image>();
            if (btn != null && btn.transition != Selectable.Transition.None) btn.transition = Selectable.Transition.None;
            if (img != null)
            {
                if (img.sprite != null) img.sprite = null;
                if (img.color != ButtonBgColor) img.color = ButtonBgColor;
            }
            bool on = btn == null || btn.interactable;
            Color c = on ? Mint : new Color(Mint.r, Mint.g, Mint.b, 0.3f);

            Transform deco = r.Find("VME_Arrow");
            if (deco == null)
            {
                var go = new GameObject("VME_Arrow", typeof(RectTransform));
                var d = (RectTransform)go.transform;
                d.SetParent(r, false);
                d.anchorMin = Vector2.zero; d.anchorMax = Vector2.one;
                d.offsetMin = d.offsetMax = Vector2.zero;
                Border(d, 2f);
                var tgo = new GameObject("Glyph", typeof(RectTransform));
                var tr = (RectTransform)tgo.transform;
                tr.SetParent(d, false);
                tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
                tr.offsetMin = tr.offsetMax = Vector2.zero;
                var t = tgo.AddComponent<TextMeshProUGUI>();
                if (pixel != null) t.font = pixel;
                t.fontSize = PageFont;
                t.alignment = TextAlignmentOptions.Center;
                t.raycastTarget = false;
                t.text = glyph;
                deco = d;
            }
            foreach (Graphic g in deco.GetComponentsInChildren<Graphic>(true))
                if (g.color != c) g.color = c;
        }
    }
}
