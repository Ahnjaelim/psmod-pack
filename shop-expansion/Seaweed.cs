using System;
using UnityEngine;
using UnityEngine.UI;

namespace ShopExpansion
{
    // 0.11.17: 양식장 유리 수조 바닥에 해초/산호 그림 (img/seaweed-01..07.png, 사용자 제공).
    // 물고기보다 먼저(아래에) 그린다. 뒷줄은 작고 물빛이 더 섞이고, 앞줄은 크고 선명하게. 하늘하늘한 해초는 살짝 흔들린다.
    internal static class Seaweed
    {
        // 그림, 가운데 x(1920x1080 덮개 단위), 크기 배율, 좌우 뒤집기, 앞줄 여부, 흔들림
        private struct Plant
        {
            public string File; public float X; public float Scale; public bool Flip; public bool Front; public bool Sway;
            public Plant(string f, float x, float s, bool flip, bool front, bool sway) { File = f; X = x; Scale = s; Flip = flip; Front = front; Sway = sway; }
        }

        private static readonly Plant[] Plants =
        {
            // 뒷줄 (작게, 흐리게) → 앞줄. 왼쪽/오른쪽 무리, 가운데는 물고기가 잘 보이게 낮게
            new Plant("img/seaweed-06.png", 520f, 0.8f, false, false, false),
            new Plant("img/seaweed-07.png", 770f, 0.85f, false, false, true),
            new Plant("img/seaweed-06.png", 1190f, 0.65f, true, false, false),
            new Plant("img/seaweed-07.png", 1600f, 0.8f, true, false, true),
            new Plant("img/seaweed-01.png", 325f, 1.1f, false, true, true),
            new Plant("img/seaweed-03.png", 410f, 0.95f, false, true, false),
            new Plant("img/seaweed-02.png", 565f, 0.9f, true, true, true),
            new Plant("img/seaweed-05.png", 905f, 0.8f, false, true, false),
            new Plant("img/seaweed-04.png", 1075f, 0.7f, false, true, false),
            new Plant("img/seaweed-02.png", 1360f, 0.95f, false, true, true),
            new Plant("img/seaweed-03.png", 1450f, 0.85f, true, true, false),
            new Plant("img/seaweed-01.png", 1540f, 1.0f, true, true, true),
        };

        private const float BaseY = 272f;        // 유리 아래 가장자리 바로 위
        private const float ArtToCover = 0.75f;  // 그림은 2560x1440 배경 기준 픽셀 → 1920x1080 덮개 단위
        private static readonly Color BackTint = new Color(0.62f, 0.82f, 0.95f, 0.85f);
        private static readonly Color FrontTint = new Color(0.85f, 0.95f, 1f, 1f);

        internal static GameObject Build(RectTransform parent, Func<string, Sprite> load)
        {
            var layer = new GameObject("Seaweed", typeof(RectTransform));
            layer.transform.SetParent(parent, false);
            var lr = (RectTransform)layer.transform;
            lr.anchorMin = lr.anchorMax = lr.pivot = Vector2.zero;
            lr.anchoredPosition = Vector2.zero;
            lr.sizeDelta = new Vector2(1920f, 1080f);
            foreach (Plant p in Plants)
            {
                try
                {
                    Sprite sp = load(p.File);
                    if (sp == null) continue;
                    var go = new GameObject("Plant", typeof(RectTransform));
                    go.transform.SetParent(lr, false);
                    var rt = (RectTransform)go.transform;
                    rt.anchorMin = rt.anchorMax = Vector2.zero;
                    rt.pivot = new Vector2(0.5f, 0f); // 바닥 가운데에서 자란다 (흔들림 축)
                    rt.sizeDelta = new Vector2(sp.rect.width, sp.rect.height) * ArtToCover * p.Scale;
                    rt.anchoredPosition = new Vector2(p.X, BaseY);
                    if (p.Flip) rt.localScale = new Vector3(-1f, 1f, 1f);
                    var img = go.AddComponent<Image>();
                    img.sprite = sp;
                    img.raycastTarget = false;
                    img.color = p.Front ? FrontTint : BackTint;
                    if (p.Sway) go.AddComponent<SeaweedSway>();
                }
                catch (Exception ex) { Debug.LogWarning("[ShopExpansion] seaweed " + p.File + ": " + ex.Message); }
            }
            return layer;
        }
    }

    // 바닥을 축으로 천천히 좌우로 흔들린다
    internal class SeaweedSway : MonoBehaviour
    {
        private float phase, speed, amp;

        private void Awake()
        {
            phase = UnityEngine.Random.value * 6.28f;
            speed = UnityEngine.Random.Range(0.6f, 0.9f);
            amp = UnityEngine.Random.Range(2f, 3.5f);
        }

        private void Update()
        {
            float a = Mathf.Sin(Time.unscaledTime * speed + phase) * amp;
            transform.localRotation = Quaternion.Euler(0f, 0f, a);
        }
    }
}
