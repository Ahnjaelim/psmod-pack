using System;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AppraisalEnhancer
{
    // 이뮤니백스 주사기 검사 메모 (1.2.0): 돋보기로 이뮤니백스를 볼 때 추궁 창 오른쪽에 정답 조건을 적어 둔다.
    //   정상 일련번호 범위, 리콜 배치 번호, 정상 제조사/모델명. 값은 게임 상수(InsInjectorHelper)를 그대로 읽는다.
    [HarmonyPatch(typeof(InspectionUIManager), "Update")]
    internal static class InjectorMemoPatch
    {
        private const string Name = "PSMP_InjectorMemo";
        private const float Gap = 8f, Width = 300f, Pad = 10f;
        private static GameObject _box;
        private static TextMeshProUGUI _text;
        private static bool _failed;

        private static void Postfix(InspectionUIManager __instance)
        {
            if (_failed || __instance == null) return;
            try
            {
                GameItem item = __instance.currentInspectingItem;
                GameObject confront = __instance.confrontPanel;
                bool show = item != null && confront != null && confront.activeInHierarchy
                            && __instance.panel != null && __instance.panel.activeInHierarchy
                            && item.IsTag(InsInjectorHelper.INS_INJECTOR_TAG);
                if (!show)
                {
                    if (_box != null && _box.activeSelf) _box.SetActive(false);
                    return;
                }
                if (_box == null || _box.transform.parent != confront.transform) Build(__instance, confront);
                if (!_box.activeSelf) _box.SetActive(true);
            }
            catch (Exception ex)
            {
                _failed = true;
                Debug.LogWarning("[InjectorMemo] disabled: " + ex.Message);
                if (_box != null) _box.SetActive(false);
            }
        }

        private static string MemoText()
        {
            int[] prefixes = (int[])InsInjectorHelper.RECALLED_PREFIX.Clone();
            Array.Sort(prefixes);
            return "<b>" + Txt.Get("injector_memo_title") + "</b>\n"
                 + Txt.Get("injector_memo_serial") + "\n"
                 + "<color=#E05050>" + Txt.Get("injector_memo_recall", string.Join(", ", prefixes)) + "</color>\n"
                 + Txt.Get("injector_memo_company", InsInjectorHelper.CORRECT_COMPANY, InsInjectorHelper.CORRECT_MODEL);
        }

        private static void Build(InspectionUIManager ui, GameObject confront)
        {
            if (_box != null) UnityEngine.Object.Destroy(_box);
            _box = new GameObject(Name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            var rt = (RectTransform)_box.transform;
            rt.SetParent(confront.transform, false);
            _box.GetComponent<LayoutElement>().ignoreLayout = true;
            // 추궁 창 오른쪽 바깥, 위쪽 맞춤
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(Gap, 0f);
            var bg = _box.GetComponent<Image>();
            bg.color = new Color(0.08f, 0.09f, 0.12f, 0.88f);
            bg.raycastTarget = false;

            var go = new GameObject("Text", typeof(RectTransform));
            var trt = (RectTransform)go.transform;
            trt.SetParent(rt, false);
            trt.anchorMin = new Vector2(0f, 0f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.offsetMin = new Vector2(Pad, Pad);
            trt.offsetMax = new Vector2(-Pad, -Pad);
            _text = go.AddComponent<TextMeshProUGUI>();
            TMP_Text src = ui.confrontTitleTMP;
            if (src != null)
            {
                _text.font = src.font;
                _text.fontSharedMaterial = src.fontSharedMaterial;
            }
            _text.fontSize = src != null && src.fontSize > 0f ? Mathf.Max(14f, src.fontSize * 0.75f) : 18f;
            _text.color = new Color(0.92f, 0.92f, 0.88f, 1f);
            _text.enableWordWrapping = true;
            _text.alignment = TextAlignmentOptions.TopLeft;
            _text.raycastTarget = false;
            _text.text = MemoText();

            float h = _text.GetPreferredValues(_text.text, Width - Pad * 2f, 0f).y + Pad * 2f;
            rt.sizeDelta = new Vector2(Width, Mathf.Ceil(h));

            // 다른 창 요소에 가리지 않게 맨 위에 그린다 (클릭은 받지 않음)
            Canvas parentCanvas = confront.GetComponentInParent<Canvas>();
            Canvas own = _box.AddComponent<Canvas>();
            own.overrideSorting = true;
            own.sortingOrder = parentCanvas != null ? parentCanvas.rootCanvas.sortingOrder + 60 : 600;
            if (parentCanvas != null) own.sortingLayerID = parentCanvas.rootCanvas.sortingLayerID;
            _box.SetActive(false);
        }
    }
}
