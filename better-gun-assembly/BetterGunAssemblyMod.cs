using System;
using UnityEngine;

namespace BetterGunAssembly
{
    // 더 나은 총기 조립: 총기 조립 편의 기능 (개인 편의성 패치 2.46.4 에서 분리).
    //  - GunPartsBook.cs: 총기 부품 도감 (문서 아이템, 스크롤 표 + 능력치 필터 + 총 선택)
    // Harmony 패치는 모드 로더가 이 어셈블리에 PatchAll 로 적용한다.
    public class BetterGunAssemblyMod : IMod
    {
        internal const string ModId = "better-gun-assembly";

        public void Init(ModManifest manifest)
        {
            Debug.Log("[BetterGunAssembly] init v" + (manifest != null ? manifest.ModVersion : "?"));
        }

        public void OnEnable()
        {
            GunPartsBook.Register();
            ModHook.OnGameLoadedLate += OnGameLoadedLate;
        }

        public void OnDisable()
        {
            ModHook.OnGameLoadedLate -= OnGameLoadedLate;
        }

        private static void OnGameLoadedLate()
        {
            try { GunPartsBook.OnGameLoadedLate(); }
            catch (Exception ex) { Debug.LogWarning("[BetterGunAssembly] " + ex.Message); }
        }
    }
}
