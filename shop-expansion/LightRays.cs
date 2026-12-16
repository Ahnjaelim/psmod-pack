using System;
using UnityEngine;
using UnityEngine.UI;

namespace ShopExpansion
{
    // 0.11.20: 양식장 수조에 수면에서 비쳐 드는 빛 (사용자 참고 그림: 물속에서 올려다본 빛줄기).
    // 위쪽 수면이 은은하게 밝고, 비스듬히 퍼지는 빛줄기 몇 개가 천천히 흔들리며 밝아졌다 어두워진다. 물고기 위, 수조 유리 안에서만 보인다.
    internal class LightRays : MonoBehaviour
    {
        internal static readonly Rect Area = new Rect(274f, 270f, 1380f, 724f); // 수조 유리 (FishSwim.Area 와 같음)
        private const float SourceX = 960f;            // 빛이 들어오는 가운데 (덮개 x)
        private static readonly Color RayColor = new Color(0.86f, 0.98f, 1f, 1f);

        private class Ray
        {
            public RectTransform Rt; public Image Img;
            public float BaseAngle, BaseAlpha, Phase, Speed, SwayPhase;
            public float BaseX, DriftPhase, DriftSpeed, DriftAmp;
        }

        private Ray[] rays;
        private Image surface;
        private RawImage[] ripples; // 0.11.23: 수면 물결 무늬 (좌우로 흘러감)
        private static Texture2D rippleTex;
        private static Sprite raySprite, surfaceSprite;

        internal static GameObject Build(RectTransform parent)
        {
            var go = new GameObject("LightRays", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.anchoredPosition = Area.position;
            rt.sizeDelta = Area.size;
            go.AddComponent<RectMask2D>(); // 유리 밖으로 안 나가게
            go.AddComponent<LightRays>();
            return go;
        }

        private void Awake()
        {
            var rt = (RectTransform)transform;
            // 수면 쪽 밝은 띠
            var sgo = new GameObject("Surface", typeof(RectTransform));
            sgo.transform.SetParent(rt, false);
            var srt = (RectTransform)sgo.transform;
            srt.anchorMin = new Vector2(0f, 1f); srt.anchorMax = new Vector2(1f, 1f); srt.pivot = new Vector2(0.5f, 1f);
            srt.sizeDelta = new Vector2(0f, 280f);
            srt.anchoredPosition = Vector2.zero;
            surface = sgo.AddComponent<Image>();
            surface.sprite = SurfaceSprite();
            surface.raycastTarget = false;
            surface.color = new Color(RayColor.r, RayColor.g, RayColor.b, 0.16f);

            // 빛줄기: 위쪽 한 점에서 부채꼴로 퍼진다
            // 0.11.22: 너무 흐려서 안 느껴진다 → 더 많이, 더 굵게, 더 진하게, 바닥까지
            float[] xs = { 380f, 520f, 640f, 760f, 870f, 960f, 1060f, 1170f, 1290f, 1420f, 1560f };
            float[] ws = { 110f, 160f, 90f, 200f, 120f, 240f, 110f, 190f, 90f, 170f, 120f };
            rays = new Ray[xs.Length];
            for (int i = 0; i < xs.Length; i++)
            {
                var go = new GameObject("Ray", typeof(RectTransform));
                go.transform.SetParent(rt, false);
                var r = (RectTransform)go.transform;
                r.anchorMin = r.anchorMax = Vector2.zero;
                r.pivot = new Vector2(0.5f, 1f);
                r.anchoredPosition = new Vector2(xs[i] - Area.x, Area.height + 10f);
                r.sizeDelta = new Vector2(ws[i], UnityEngine.Random.Range(700f, 860f));
                var img = go.AddComponent<Image>();
                img.sprite = RaySprite();
                img.raycastTarget = false;
                rays[i] = new Ray
                {
                    Rt = r, Img = img,
                    BaseX = xs[i] - Area.x,
                    DriftPhase = UnityEngine.Random.value * 6.28f,
                    DriftSpeed = UnityEngine.Random.Range(0.25f, 0.45f),
                    DriftAmp = UnityEngine.Random.Range(30f, 60f),
                    BaseAngle = -(xs[i] - SourceX) / 600f * 18f, // 가운데에서 멀수록 바깥으로 기운다
                    BaseAlpha = UnityEngine.Random.Range(0.20f, 0.34f),
                    Phase = UnityEngine.Random.value * 6.28f,
                    Speed = UnityEngine.Random.Range(0.7f, 1.3f),
                    SwayPhase = UnityEngine.Random.value * 6.28f,
                };
            }
        }

        private void BuildRipples(RectTransform rt)
        {
            ripples = new RawImage[2];
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject("Ripple", typeof(RectTransform));
                go.transform.SetParent(rt, false);
                var r = (RectTransform)go.transform;
                r.anchorMin = new Vector2(0f, 1f); r.anchorMax = new Vector2(1f, 1f); r.pivot = new Vector2(0.5f, 1f);
                r.sizeDelta = new Vector2(0f, i == 0 ? 150f : 110f);
                r.anchoredPosition = Vector2.zero;
                var img = go.AddComponent<RawImage>();
                img.texture = RippleTex();
                img.raycastTarget = false;
                img.color = new Color(RayColor.r, RayColor.g, RayColor.b, i == 0 ? 0.22f : 0.16f);
                img.uvRect = new Rect(0f, 0f, i == 0 ? 2.2f : 3.1f, 1f);
                ripples[i] = img;
            }
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            if (ripples == null) BuildRipples((RectTransform)transform);
            // 수면 물결: 두 겹이 서로 반대로, 다른 속도로 흘러간다
            for (int i = 0; i < ripples.Length; i++)
            {
                Rect uv = ripples[i].uvRect;
                uv.x = (i == 0 ? 1f : -1f) * t * (i == 0 ? 0.035f : 0.05f);
                ripples[i].uvRect = uv;
            }
            if (rays != null)
                foreach (Ray r in rays)
                {
                    // 밝기: 느린 숨결 + 빠른 반짝임 (수면이 일렁이며 빛이 끊겼다 이어지는 느낌)
                    float pulse = 0.55f + 0.3f * Mathf.Sin(t * r.Speed + r.Phase) + 0.15f * Mathf.Sin(t * r.Speed * 3.1f + r.Phase * 2f);
                    Color c = RayColor; c.a = r.BaseAlpha * pulse;
                    r.Img.color = c;
                    r.Rt.localRotation = Quaternion.Euler(0f, 0f, r.BaseAngle + Mathf.Sin(t * 0.45f + r.SwayPhase) * 5f);
                    // 좌우로 천천히 흘러간다
                    Vector2 p = r.Rt.anchoredPosition;
                    p.x = r.BaseX + Mathf.Sin(t * r.DriftSpeed + r.DriftPhase) * r.DriftAmp;
                    r.Rt.anchoredPosition = p;
                }
            if (surface != null)
            {
                Color c = surface.color; c.a = 0.26f + 0.06f * Mathf.Sin(t * 0.7f);
                surface.color = c;
            }
        }

        // 가로: 가운데가 밝고 양옆으로 부드럽게, 세로: 위가 밝고 아래로 사라짐
        private static Sprite RaySprite()
        {
            if (raySprite != null) return raySprite;
            const int W = 32, H = 128;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
            {
                float v = y / (H - 1f);                 // 0 = 아래, 1 = 위
                float fy = Mathf.Pow(v, 0.9f);
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W * 2f - 1f;  // -1..1
                    float fx = Mathf.Exp(-u * u * 2.6f);
                    px[y * W + x] = new Color32(255, 255, 255, (byte)(255f * fx * fy));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            raySprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 1f), 100f);
            return raySprite;
        }

        // 가로로 반복되는 물결 무늬 (세로: 위가 진하고 아래로 사라짐)
        private static Texture2D RippleTex()
        {
            if (rippleTex != null) return rippleTex;
            const int W = 256, H = 64;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
            {
                float v = y / (H - 1f);
                float fy = Mathf.Pow(v, 1.5f);
                for (int x = 0; x < W; x++)
                {
                    float u = x / (float)W * Mathf.PI * 2f;
                    // 여러 주기를 섞은 밝은 물결 줄 (주기가 W 에 딱 맞아 이음매 없음)
                    float w = Mathf.Sin(u * 3f + Mathf.Sin(u * 2f + v * 4f) * 1.2f) * 0.5f
                            + Mathf.Sin(u * 7f - v * 6f + Mathf.Sin(u * 5f) * 0.8f) * 0.35f
                            + Mathf.Sin(u * 13f + v * 9f) * 0.15f;
                    float a = Mathf.Clamp01((w + 0.25f) * 1.4f);
                    a = a * a;
                    px[y * W + x] = new Color32(255, 255, 255, (byte)(255f * a * fy));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            rippleTex = tex;
            return rippleTex;
        }

        private static Sprite SurfaceSprite()
        {
            if (surfaceSprite != null) return surfaceSprite;
            const int W = 4, H = 64;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
            {
                float v = y / (H - 1f);
                byte a = (byte)(255f * Mathf.Pow(v, 1.4f));
                for (int x = 0; x < W; x++) px[y * W + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px);
            tex.Apply();
            surfaceSprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 1f), 100f);
            return surfaceSprite;
        }
    }
}
