// 원본: Korean Translation (korean_translation_rnin) by Gangmin(RNIN), Steam Workshop 3828896687, v1.0.10.
// 디컴파일해서 한국어 패치에 합침 (개인 사용). 네임스페이스/모드 ID/데이터 경로만 바꿈.
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine.Localization.Pseudo;
using UnityEngine.Localization.Tables;

namespace KoreanPatch.Translation;

// 게임 1.0.1.5 스캐너 5: 외부 타입에 [HarmonyPatch] 속성을 달면 거부됨 → Apply()에서 이름으로 직접 패치.
internal static class JosaPatch
{
	internal static void Apply()
	{
		var target = AccessTools.Method(typeof(StringTableEntry), "GetLocalizedString", new Type[]
		{
			typeof(IFormatProvider),
			typeof(IList<object>),
			typeof(PseudoLocale)
		});
		if (target == null) { UnityEngine.Debug.LogWarning("[한국어 패치] JosaPatch: 대상 메서드 없음"); return; }
		new Harmony("korean-patch.josa").Patch(target, postfix: new HarmonyMethod(typeof(JosaPatch), nameof(Postfix)));
	}

	private static void Postfix(ref string __result)
	{
		__result = Josa.Fix(__result);
	}
}
