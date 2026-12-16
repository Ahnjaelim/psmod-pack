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
        private static readonly Color RayColor = new Color(0.78f, 0.96f, 1f, 1f);

        private class Ray
        {
            public RectTransform Rt; public Image Img;
            public float BaseAngle, BaseAlpha, Phase, Speed, SwayPhase;
        }

        private Ray[] rays;
        private Image surface;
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
            srt.sizeDelta = new Vector2(0f, 220f);
            srt.anchoredPosition = Vector2.zero;
            surface = sgo.AddComponent<Image>();
            surface.sprite = SurfaceSprite();
            surface.raycastTarget = false;
            surface.color = new Color(RayColor.r, RayColor.g, RayColor.b, 0.16f);

            // 빛줄기: 위쪽 한 점에서 부채꼴로 퍼진다
            float[] xs = { 520f, 700f, 840f, 960f, 1090f, 1230f, 1420f };
            float[] ws = { 90f, 150f, 70f, 190f, 80f, 140f, 100f };
            rays = new Ray[xs.Length];
            for (int i = 0; i < xs.Length; i++)
            {
                var go = new GameObject("Ray", typeof(RectTransform));
                go.transform.SetParent(rt, false);
                var r = (RectTransform)go.transform;
                r.anchorMin = r.anchorMax = Vector2.zero;
                r.pivot = new Vector2(0.5f, 1f);
                r.anchoredPosition = new Vector2(xs[i] - Area.x, Area.height + 10f);
                r.sizeDelta = new Vector2(ws[i], UnityEngine.Random.Range(560f, 760f));
                var img = go.AddComponent<Image>();
                img.sprite = RaySprite();
                img.raycastTarget = false;
                rays[i] = new Ray
                {
                    Rt = r, Img = img,
                    BaseAngle = -(xs[i] - SourceX) / 460f * 16f, // 가운데에서 멀수록 바깥으로 기운다
                    BaseAlpha = UnityEngine.Random.Range(0.07f, 0.14f),
                    Phase = UnityEngine.Random.value * 6.28f,
                    Speed = UnityEngine.Random.Range(0.25f, 0.5f),
                    SwayPhase = UnityEngine.Random.value * 6.28f,
                };
            }
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            if (rays != null)
                foreach (Ray r in rays)
                {
                    float pulse = 0.55f + 0.45f * Mathf.Sin(t * r.Speed + r.Phase);
                    Color c = RayColor; c.a = r.BaseAlpha * pulse;
                    r.Img.color = c;
                    r.Rt.localRotation = Quaternion.Euler(0f, 0f, r.BaseAngle + Mathf.Sin(t * 0.3f + r.SwayPhase) * 1.5f);
                }
            if (surface != null)
            {
                Color c = surface.color; c.a = 0.13f + 0.04f * Mathf.Sin(t * 0.7f);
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
                float fy = Mathf.Pow(v, 1.6f);
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W * 2f - 1f;  // -1..1
                    float fx = Mathf.Exp(-u * u * 3.2f);
                    px[y * W + x] = new Color32(255, 255, 255, (byte)(255f * fx * fy));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            raySprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 1f), 100f);
            return raySprite;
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
                byte a = (byte)(255f * Mathf.Pow(v, 2f));
                for (int x = 0; x < W; x++) px[y * W + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px);
            tex.Apply();
            surfaceSprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 1f), 100f);
            return surfaceSprite;
        }
    }
}
