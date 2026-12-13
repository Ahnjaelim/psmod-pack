using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TradeEnhancer
{
    // 흥정 버튼 (0.10.23): 게임의 오른쪽 위 흥정 말풍선은 숨겼으니, 거래창 스타일(민트 테두리) 버튼을 따로 단다.
    //  - 보이는 조건 = 게임 흥정 버튼이 켜져 있을 때 (게임이 SetActive 로 정함: 흥정 가능 손님, 가게 안, 흥정 소개됨 등)
    //  - 누르면 게임 흥정 버튼 클릭과 똑같이 (흥정 창 열기/닫기)
    //  - 흥정 창(-10% 같은 가격 조정)은 게임 것 그대로, 자리만 거래창 오른쪽 옆으로
    internal partial class ClientWindow
    {
        private RectTransform bargainBtn;
        private Image bargainFace;
        private TextMeshProUGUI bargainLabel;
        private bool bargainHover;

        private void UpdateBargainButton(RectTransform prt, NegotiationTabletFrame f)
        {
            Button game = f != null ? f.bargainButton : null;
            if (game == null) { HideBargainButton(); return; }
            if (bargainBtn == null || bargainBtn.parent != prt) BuildBargainButton(prt, f);

            bool on = game.gameObject.activeSelf; // 게임이 정한 "흥정 가능"
            if (bargainBtn.gameObject.activeSelf != on) bargainBtn.gameObject.SetActive(on);
            if (!on) return;
            if (bargainBtn.GetSiblingIndex() != prt.childCount - 1 && crtFlash == null) bargainBtn.SetAsLastSibling();
            Place(bargainBtn, TabletW - BargainBtnRight - BargainBtnW, BargainBtnY, BargainBtnW, BargainBtnH, false);

            bool open = BargainUIManager.Instance != null && BargainUIManager.Instance.IsOpen;
            bargainFace.color = open ? Mint : (bargainHover ? ButtonHoverColor : ButtonBgColor);
            bargainLabel.color = open ? BargainOpenTextColor : Mint;
            string label = SafeLabel();
            if (bargainLabel.text != label) bargainLabel.text = label;

            if (open) PlaceBargainPanel(prt);
        }

        private static string SafeLabel()
        {
            try
            {
                string s = LocHelper.GetLocalizedUI("bargain_ui_title");
                if (!string.IsNullOrEmpty(s) && !s.StartsWith("bargain_")) return s;
            }
            catch { }
            return "흥정";
        }

        private void BuildBargainButton(RectTransform prt, NegotiationTabletFrame f)
        {
            if (bargainBtn != null) Destroy(bargainBtn.gameObject);
            var go = new GameObject("VME_BargainButton", typeof(RectTransform));
            bargainBtn = (RectTransform)go.transform;
            bargainBtn.SetParent(prt, false);

            bargainFace = go.AddComponent<Image>();
            bargainFace.color = ButtonBgColor;
            var btn = go.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = bargainFace;
            btn.onClick.AddListener(() =>
            {
                try { f.bargainButton.onClick.Invoke(); } catch (System.Exception ex) { Debug.LogWarning("[TradeEnhancer] bargain: " + ex.Message); }
            });
            var hov = go.AddComponent<HoverFlag>();
            hov.onChange = h => bargainHover = h;

            // 테두리 (거래창 큰 버튼과 같은 민트 선)
            Border(bargainBtn, 2f);

            var tgo = new GameObject("Label", typeof(RectTransform));
            var tr = (RectTransform)tgo.transform;
            tr.SetParent(bargainBtn, false);
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
            tr.offsetMin = tr.offsetMax = Vector2.zero;
            bargainLabel = tgo.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset pixel = f.sectionHeader != null ? f.sectionHeader.font : null;
            if (pixel != null) bargainLabel.font = pixel;
            bargainLabel.fontSize = BargainBtnFont;
            bargainLabel.alignment = TextAlignmentOptions.Center;
            bargainLabel.raycastTarget = false;
            bargainLabel.color = Mint;
            bargainLabel.text = SafeLabel();
        }

        private void Border(RectTransform box, float w)
        {
            void L(Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
            {
                var go = new GameObject("Edge", typeof(RectTransform));
                var r = (RectTransform)go.transform;
                r.SetParent(box, false);
                r.anchorMin = aMin; r.anchorMax = aMax; r.offsetMin = oMin; r.offsetMax = oMax;
                var img = go.AddComponent<Image>();
                img.color = Mint;
                img.raycastTarget = false;
            }
            L(new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -w), Vector2.zero);
            L(new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, w));
            L(new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(w, 0f));
            L(new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-w, 0f), Vector2.zero);
        }

        private void HideBargainButton()
        {
            if (bargainBtn != null && bargainBtn.gameObject.activeSelf) bargainBtn.gameObject.SetActive(false);
        }

        private void DestroyBargainButton()
        {
            if (bargainBtn != null) Destroy(bargainBtn.gameObject);
            bargainBtn = null;
            bargainHover = false;
        }

        // 게임 흥정 창: 원래는 게임 거래창(644 폭) 오른쪽에 붙음. 우리 거래창은 더 넓으니 우리 거래창 오른쪽 옆으로 옮긴다.
        // 창은 ZoomFollower 가 거래창 기준 오프셋(baseLocalOffset)으로 따라다니므로 그 오프셋만 바꿔 준다.
        private void PlaceBargainPanel(RectTransform prt)
        {
            GameObject panel = BargainUIManager.Instance.uiObject;
            if (panel == null) return;
            var follower = panel.GetComponent<ZoomFollower>();
            var pr = panel.transform as RectTransform;
            if (follower == null || pr == null || follower.target != prt) return;
            Rect tr = prt.rect, r = pr.rect;
            // 거래창 로컬 좌표: 흥정 창 왼쪽 = 거래창 오른쪽 + 간격, 위쪽 맞춤 (두 창 배율이 같아 단위도 같음)
            float x = tr.xMax + BargainPanelGap + r.width * pr.pivot.x;
            float y = tr.yMax - BargainPanelTop - r.height * (1f - pr.pivot.y);
            var want = new Vector3(x, y, 0f);
            var tv = Traverse.Create(follower).Field("baseLocalOffset");
            if (tv.GetValue() is Vector3 cur && (cur - want).sqrMagnitude < 0.01f) return;
            tv.SetValue(want);
            panel.transform.position = prt.TransformPoint(want); // 이번 프레임에 바로
        }

        // 마우스가 올라와 있는지 (버튼 바탕색용)
        private class HoverFlag : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
        {
            public System.Action<bool> onChange;
            public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) => onChange?.Invoke(true);
            public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) => onChange?.Invoke(false);
            private void OnDisable() => onChange?.Invoke(false);
        }
    }
}
