using System;
using UnityEngine;

namespace MapExtension
{
    // 분점 개보수 I~III (본점 "가게 개보수"와 같은 방식, 단계마다 매력도 +150).
    // 0.44.10: 조 와일드 네트워크에서 빼고 분점 모니터 [업그레이드] 탭에서 산다. 산 단계 = BranchSite.Renovation (분점 저장 데이터).
    // 예전 세이브의 네트워크 업그레이드(VME_BRANCH_RENOVATION_*)는 불러올 때 한 번 옮겨 온다 (LegacyCount).
    internal static class BranchRenovation
    {
        internal const int Levels = 3;
        internal const int PerLevel = 150;            // 본점 개보수와 같음 (NetworkUpgradeList.RENOVATION_ATTRACTIVENESS)
        private static readonly int[] BaseCost = { 500, 750, 1000 }; // 본점 개보수 비용
        internal static readonly string[] Roman = { "I", "II", "III" };

        private static string LegacyId(BranchSite b, int level) => "VME_BRANCH_RENOVATION_" + b.Key.ToUpperInvariant() + (level + 1);

        // 분점 개설 비용에 비례 (하층민 6000 → 본점과 같은 500/750/1000)
        internal static int Cost(BranchSite b, int level)
        {
            float k = Mathf.Max(1f, b.Price / 6000f);
            return Mathf.RoundToInt(BaseCost[level] * k / 50f) * 50;
        }

        internal static bool Bought(BranchSite b, int level) => b != null && level < b.Renovation;

        internal static int Bonus(BranchSite b) => b != null ? Mathf.Clamp(b.Renovation, 0, Levels) * PerLevel : 0;

        // 예전 네트워크 업그레이드로 산 단계 수 (게임 세이브의 networkUpgrade 에 남아 있으면)
        internal static int LegacyCount(BranchSite b)
        {
            int n = 0;
            for (int lv = 0; lv < Levels; lv++)
            {
                try
                {
                    var dict = PlayerStore.Instance != null ? PlayerStore.Instance.networkUpgrade : null;
                    if (dict != null && dict.ContainsKey(LegacyId(b, lv)) && dict[LegacyId(b, lv)].IsUnlocked()) n = lv + 1;
                }
                catch { }
            }
            return n;
        }

        // 다음 단계 구매. 성공/실패 문구를 돌려준다.
        internal static string Buy(BranchSite b)
        {
            if (b == null || !b.Owned) return null;
            if (b.Renovation >= Levels) return "개보수를 모두 마쳤다.";
            int cost = Cost(b, b.Renovation);
            int cash = PlayerStore.Instance != null ? PlayerStore.Instance.GetCash() : 0;
            if (cash < cost) return "돈이 모자란다. (필요 " + cost + " ₵, 가진 돈 " + cash + " ₵)";
            ModHelper.AddCredit(-cost);
            b.Renovation++;
            return b.Name + " 개보수 " + Roman[b.Renovation - 1] + " 완료: 분점 매력도 +" + PerLevel;
        }
    }
}
