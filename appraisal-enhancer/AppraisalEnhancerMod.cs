using System.Collections.Generic;
using UnityEngine;

namespace AppraisalEnhancer
{
    // 감정 개선 모드: 감정 서비스 창 꾸미기 (개인 편의성 패치에서 분리).
    //  - AppraisalPresets.cs: 가격 +/- 버튼 밑에 "기본 N" / "최저 N" 버튼 줄
    //  - AppraisalCalculator.cs: 감정 창 옆 계산기 상자 (직접 보고 체크 → 게임 식대로 값 계산)
    //  - AppraisalCalcTooltipBlock.cs: 계산기 상자 위에선 뒤 물건 툴팁 숨김
    // Harmony 패치는 모드 로더가 이 어셈블리에 PatchAll 로 적용한다.
    public class AppraisalEnhancerMod : IMod
    {
        internal const string ModId = "appraisal-enhancer";

        public void Init(ModManifest manifest)
        {
            Debug.Log("[AppraisalEnhancer] init v" + (manifest != null ? manifest.ModVersion : "?"));
        }

        public void OnEnable() { }

        public void OnDisable() { }
    }

    // 이 모드의 Localization/<언어>.csv 에서 글자를 찾는다. 없으면 영어 기본값.
    internal static class Txt
    {
        private static readonly Dictionary<string, string> Defaults = new Dictionary<string, string>
        {
            { "appraisal_btn_base", "Base {0}" },
            { "appraisal_btn_min", "Min {0}" },
            { "injector_memo_title", "Immunivax check" },
            { "injector_memo_serial", "Serial: 7 digits, first 3 digits 125–455 (1250000–4559999)" },
            { "injector_memo_recall", "Recalled batches (first 3 digits): {0}" },
            { "injector_memo_company", "Maker: {0} / Model: {1}" },
        };

        internal static string Get(string key, params object[] args)
        {
            if (string.IsNullOrEmpty(key)) return "";
            string value = null;
            try { value = ModHelper.GetLocalized(AppraisalEnhancerMod.ModId, key, args); } catch { }
            if (!string.IsNullOrEmpty(value) && value != key) return value;
            if (!Defaults.TryGetValue(key, out value)) return key;
            try { return args != null && args.Length != 0 ? string.Format(value, args) : value; }
            catch { return value; }
        }
    }
}
