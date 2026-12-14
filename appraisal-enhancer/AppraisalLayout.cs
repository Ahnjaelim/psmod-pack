using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AppraisalEnhancer
{
    // 감정 창 세로 배치 (1.1.0): 게임 감정 상자(AppraisalPanel)를 감정(돋보기) 창 왼쪽에 세로로 길게 붙이고 안을 다시 놓는다.
    //   감정서비스            ← 게임 제목 (PanelTitle)
    //   [케이스] ㅁ균열 ...   ← 감정 계산기 (AppraisalCalculator, 배경 없이 이 상자 안)
    //   [기본 300] [최저 90]  ← 기본/최저 버튼 줄 (AppraisalPresets)
    //        420              ← 게임 입력 칸, 크게 (±버튼 줄은 숨김)
    //    [감정가 보내기]      ← 게임 버튼
    // 게임 프리팹 구조 (level1): AppraisalPanel { PanelTitle, LayoutGroup { -20 -10 -5 -1 InputField(TMP) +1 +5 +10 +20 }, buttonSend }
    // 숫자는 아래 상수. 위치는 매 프레임 감정 창 크기에 맞춘다.
    internal static class AppraisalLayout
    {
        // ---- 조정용 숫자 (감정 상자 단위) ----
        private const float Overlap = 130f;      // 상자 오른쪽 끝 = 감정 창 왼쪽 + 이만큼 (창 그림의 투명 여백 + 테두리에 살짝 겹침)
        private const float TopInset = 150f;     // 상자 위쪽 = 감정 창 위쪽에서 이만큼 아래
        private const float BottomInset = 150f;  // 상자 아래쪽 = 감정 창 아래쪽에서 이만큼 위
        private const float MinWidth = 330f;     // 상자 최소 폭
        private const float Pad = 24f;           // 상자 안 좌우 여백
        private const float PadTop = 18f, TitleH = 44f;
        private const float CalcPadX = 14f;      // 계산기 자체 안쪽 여백 (AppraisalCalculator 의 Pad) → 글자 줄을 제목과 맞추려고 빼 준다
        private const float RowH = 34f, RowGap = 10f;
        private const float SendW = 190f, SendH = 54f, PadBottom = 22f;
        private const float ValueH = 64f, ValueFont = 46f, ValueGap = 10f;
        private static Color ValueColor = new Color(0.18f, 0.18f, 0.16f, 1f); // 체크된 항목과 같은 진한 회색

        private static readonly Vector3[] C = new Vector3[4];
        private static RectTransform _window;
        private static RectTransform _input, _title, _send;
        private static GameObject _oldRow;
        private static TextMeshProUGUI _value; // 큰 감정가 글자 (게임 입력 칸 글자가 안 보여서 따로 그린다, 1.1.3)

        private static TMP_FontAsset AccentFont()
        {
            try
            {
                var fl = FontLoader.Instance;
                var loc = UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale;
                return fl != null && loc != null ? fl.GetFontByRole(FontLoader.FontRole.Lubrifont, loc) : null;
            }
            catch { return null; }
        }
        private static bool _logged;
        private static bool _failed;

        internal static void Apply(InspectionUIManager ui, RectTransform calc, GameObject presetRow)
        {
            if (_failed || ui == null || ui.appraisalPanel == null) return;
            try
            {
                var panel = (RectTransform)ui.appraisalPanel.transform;
                if (!Grab(ui, panel)) return;
                if (_window == null) _window = AppraisalCalculator.FindWindowOf(panel);
                if (_window == null) return;

                // ---- 상자 크기/자리 (부모 좌표) ----
                var parent = (RectTransform)panel.parent;
                _window.GetWorldCorners(C);
                Vector3 wBL = parent.InverseTransformPoint(C[0]), wTR = parent.InverseTransformPoint(C[2]);
                float scale = panel.localScale.x > 0f ? panel.localScale.x : 1f;

                float calcW = calc != null ? calc.rect.width - CalcPadX * 2f : 0f;
                float calcH = calc != null ? calc.rect.height : 0f;
                float w = Mathf.Max(MinWidth, calcW + Pad * 2f);
                float content = PadTop + TitleH + calcH + (presetRow != null && presetRow.activeSelf ? RowH + RowGap : 0f)
                                + ValueH + ValueGap + SendH + PadBottom + 20f;
                float right = wBL.x + Overlap * scale;
                float top = wTR.y - TopInset * scale;
                float h = Mathf.Max(content, (top - (wBL.y + BottomInset * scale)) / scale);

                Set(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1f, 1f), new Vector2(w, h));
                Vector2 anchorRef = Vector2.Lerp(parent.rect.min, parent.rect.max, 0.5f);
                Vector2 pos = new Vector2(right, top) - anchorRef;
                if (panel.anchoredPosition != pos) panel.anchoredPosition = pos;

                // ---- 안쪽 (상자 왼쪽 위 기준, y 아래로 +) ----
                float y = PadTop;
                if (_title != null) { TopLeft(_title, Pad, y, w - Pad * 2f, TitleH); }
                y += TitleH;
                if (calc != null)
                {
                    TopLeft(calc, Pad - CalcPadX, y, calc.sizeDelta.x, calc.sizeDelta.y, keepSize: true);
                    y += calcH;
                }
                if (presetRow != null && presetRow.activeSelf)
                {
                    TopLeft((RectTransform)presetRow.transform, Pad, y + RowGap * 0.5f, w - Pad * 2f, RowH);
                }

                // 아래에서부터: 보내기 버튼, 그 위 값
                if (_send != null) Bottom(_send, PadBottom, SendW, SendH);
                if (_input != null) Bottom(_input, PadBottom + SendH + ValueGap, w - Pad * 2f, ValueH);
                UpdateValue(ui, w);
            }
            catch (System.Exception ex)
            {
                _failed = true;
                Debug.LogWarning("[AppraisalLayout] disabled: " + ex.Message);
            }
        }

        // 처음 한 번: 부품 찾기, 입력 칸을 ±버튼 줄 밖(상자 바로 밑)으로 빼고 ±버튼 줄 숨김, 입력 칸 크게
        private static bool Grab(InspectionUIManager ui, RectTransform panel)
        {
            if (_input != null && _input.parent == panel) return true;
            TMP_InputField field = ui.apprisalServiceInputField;
            if (field == null) { _failed = true; Debug.LogWarning("[AppraisalLayout] input field not found"); return false; }
            _input = (RectTransform)field.transform;
            _title = panel.Find("PanelTitle") as RectTransform;
            _send = panel.Find("buttonSend") as RectTransform;
            Transform oldRow = _input.parent;
            _input.SetParent(panel, false);
            if (oldRow != null && oldRow != panel)
            {
                _oldRow = oldRow.gameObject;
                _oldRow.SetActive(false); // -20 ~ +20 버튼 줄
            }

            // 값: 테두리 없이 큰 글자, 가운데
            foreach (Graphic g in field.GetComponents<Graphic>()) { var c = g.color; c.a = 0f; g.color = c; } // 칸 바탕 투명 (클릭은 그대로)
            field.pointSize = ValueFont;
            if (field.textComponent != null)
            {
                field.textComponent.alignment = TextAlignmentOptions.Center;
                field.textComponent.enableAutoSizing = false;
                field.textComponent.fontSize = ValueFont;
                field.textComponent.fontStyle = FontStyles.Bold;
            }
            if (field.placeholder is TMP_Text ph) ph.alignment = TextAlignmentOptions.Center;
            if (_title != null && _title.TryGetComponent(out TMP_Text tt)) tt.alignment = TextAlignmentOptions.MidlineLeft;
            // 상자를 돋보기 창 옆으로 옮기면 창 그림(투명 여백 포함)이 상자 위에 그려져 클릭을 가로챈다 (보내기 버튼 안 눌림)
            // → 상자 전체를 자체 Canvas 로 맨 위에 그리고 클릭도 직접 받는다 (계산기는 그 안에서 +50 위)
            if (panel.GetComponent<Canvas>() == null)
            {
                Canvas parentCanvas = panel.parent != null ? panel.parent.GetComponentInParent<Canvas>() : null;
                Canvas own = panel.gameObject.AddComponent<Canvas>();
                own.overrideSorting = true;
                if (parentCanvas != null)
                {
                    Canvas root = parentCanvas.rootCanvas;
                    own.sortingLayerID = root.sortingLayerID;
                    own.sortingOrder = Mathf.Max(parentCanvas.sortingOrder, root.sortingOrder) + 40;
                }
                else own.sortingOrder = 490;
                panel.gameObject.AddComponent<GraphicRaycaster>();
            }
            Debug.Log("[AppraisalLayout] vertical appraisal box on");
            return true;
        }

        // 평소: 우리 큰 글자에 입력 칸 값을 그대로 보여 준다. 입력 칸을 눌러 고치는 동안엔 게임 입력 칸 글자를 보인다.
        private static void UpdateValue(InspectionUIManager ui, float w)
        {
            TMP_InputField field = ui.apprisalServiceInputField;
            if (field == null || _input == null) return;
            var panel = (RectTransform)ui.appraisalPanel.transform;
            if (_value == null || _value.transform.parent != panel)
            {
                var go = new GameObject("PSMP_AppraisalValue", typeof(RectTransform));
                var r = (RectTransform)go.transform;
                r.SetParent(panel, false);
                _value = go.AddComponent<TextMeshProUGUI>();
                // 글꼴·재질·색은 입력 칸 글자에서 그대로 가져온다 (버튼 글자는 TMP 가 아닐 수 있어 글꼴 없이 안 보였음)
                // 1.1.7: 제목(감정 서비스)·보내기 버튼과 같은 게임 픽셀 글꼴과 제목 색으로 통일
                TMP_Text src = _title != null ? _title.GetComponent<TMP_Text>() : null;
                if (src == null) src = field.textComponent;
                if (src != null)
                {
                    _value.font = src.font;
                    _value.fontSharedMaterial = src.fontSharedMaterial;
                }
                if (src != null && src != field.textComponent) ValueColor = src.color;
                _value.color = ValueColor;
                _value.fontStyle = FontStyles.Normal;
                if (field.textComponent != null && src != null && src != field.textComponent)
                {
                    field.textComponent.font = src.font;
                    field.textComponent.fontSharedMaterial = src.fontSharedMaterial;
                    field.textComponent.fontStyle = FontStyles.Normal;
                }
                // 1.1.8: 감정가 숫자는 게임 강조용 글꼴(장식 역할 Lubrifont, 한국어 패치에선 물마루)로
                TMP_FontAsset accent = AccentFont();
                if (accent != null)
                {
                    _value.font = accent;
                    _value.fontSharedMaterial = accent.material;
                }
                Debug.Log("[AppraisalLayout] value label font=" + (_value.font != null ? _value.font.name : "null") + " color=" + _value.color);
                _value.fontSize = ValueFont;
                _value.enableAutoSizing = false;
                _value.enableWordWrapping = false;
                _value.alignment = TextAlignmentOptions.Center;
                _value.raycastTarget = false; // 클릭은 뒤의 입력 칸이 받는다
            }
            Bottom((RectTransform)_value.transform, PadBottom + SendH + ValueGap, w - Pad * 2f, ValueH);
            if (_value.transform.GetSiblingIndex() != panel.childCount - 1) _value.transform.SetAsLastSibling();
            bool editing = ui.isEditingAppraisalField || field.isFocused;
            string text = field.text ?? "";
            if (_value.text != text) _value.text = text;
            if (_value.gameObject.activeSelf == editing) _value.gameObject.SetActive(!editing);
            if (field.textComponent != null)
            {
                Color c = ValueColor;
                c.a = editing ? 1f : 0f;
                if (field.textComponent.color != c) field.textComponent.color = c;
            }
            if (!_logged)
            {
                _logged = true;
                var tc = field.textComponent;
                Debug.Log("[AppraisalLayout] value field: active=" + field.gameObject.activeInHierarchy + " rect=" + _input.rect +
                          " text='" + text + "' textComp=" + (tc != null ? tc.name + " size=" + tc.fontSize + " color=" + tc.color + " rect=" + tc.rectTransform.rect : "null"));
            }
        }

        private static void Set(RectTransform r, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 size)
        {
            if (r.anchorMin != aMin) r.anchorMin = aMin;
            if (r.anchorMax != aMax) r.anchorMax = aMax;
            if (r.pivot != pivot) r.pivot = pivot;
            if (r.sizeDelta != size) r.sizeDelta = size;
        }

        private static void TopLeft(RectTransform r, float x, float y, float w, float h, bool keepSize = false)
        {
            var tl = new Vector2(0f, 1f);
            Set(r, tl, tl, tl, keepSize ? r.sizeDelta : new Vector2(w, h));
            var p = new Vector2(x, -y);
            if (r.anchoredPosition != p) r.anchoredPosition = p;
        }

        private static void Bottom(RectTransform r, float y, float w, float h)
        {
            var b = new Vector2(0.5f, 0f);
            Set(r, b, b, b, new Vector2(w, h));
            var p = new Vector2(0f, y);
            if (r.anchoredPosition != p) r.anchoredPosition = p;
        }
    }
}
