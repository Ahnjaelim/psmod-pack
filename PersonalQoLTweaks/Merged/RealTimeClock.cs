using System;
using TMPro;
using UnityEngine;

namespace RealTimeClock
{
    // 화면 오른쪽 아래에 현재 실제 시간(PC 시계)을 띄운다. 클릭을 막지 않는다.
    internal static class RealTimeClockModule
    {
        private static GameObject _root;

        internal static void Ensure()
        {
            try
            {
                if (_root != null) return;
                _root = new GameObject("PQT_RealTimeClock");
                UnityEngine.Object.DontDestroyOnLoad(_root);
                var canvas = _root.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 32000;
                var scaler = _root.AddComponent<UnityEngine.UI.CanvasScaler>();
                scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 1f;

                var go = new GameObject("Text", typeof(RectTransform));
                var rt = (RectTransform)go.transform;
                rt.SetParent(_root.transform, false);
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
                rt.anchoredPosition = new Vector2(-12f, 6f);
                rt.sizeDelta = new Vector2(200f, 32f);
                var tmp = go.AddComponent<TextMeshProUGUI>();
                TMP_FontAsset font = FontLoader.Instance != null ? FontLoader.Instance.westernFont : null;
                if (font != null) tmp.font = font;
                tmp.fontSize = 22f;
                tmp.color = new Color(1f, 1f, 1f, 0.85f);
                tmp.alignment = TextAlignmentOptions.BottomRight;
                tmp.enableWordWrapping = false;
                tmp.raycastTarget = false;
                tmp.outlineWidth = 0.2f;
                tmp.outlineColor = new Color32(0, 0, 0, 200);
                go.AddComponent<ClockTicker>().Text = tmp;
            }
            catch (Exception ex) { Debug.LogWarning("[RealTimeClock] " + ex.Message); }
        }

        internal static void Dispose()
        {
            if (_root != null) UnityEngine.Object.Destroy(_root);
            _root = null;
        }
    }

    internal class ClockTicker : MonoBehaviour
    {
        internal TextMeshProUGUI Text;
        private int _last = -1;

        private void Update()
        {
            if (Text == null) return;
            DateTime now = DateTime.Now;
            int key = now.Hour * 60 + now.Minute;
            if (key == _last) return;
            _last = key;
            Text.text = now.ToString("HH:mm");
        }
    }
}
