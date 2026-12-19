using System;
using HarmonyLib;
using UnityEngine;

namespace OverflowToTrash
{
    // 2.49.2: 게임이 아이템을 가게에 내놓을 때(GraphUtils.EmporiumTryAdd: 밤사이 기계 산출물, 배달 등) 뒤 테이블 → 메인 인벤 →
    // 진열장 → 앞 카운터가 다 차면 아이템을 지워 버린다. 그 순서(GetStoreSpillChain) 끝에 쓰레기통 안 칸을 붙여서 지우기 전에 쓰레기통에 넣는다.
    // 주의: 청소 서비스를 쓰면 밤(EndNight → HandleJanitorial → ClearTrash)에 쓰레기통 안 물건이 지워진다.
    [HarmonyPatch(typeof(GraphUtils), nameof(GraphUtils.GetStoreSpillChain))]
    internal static class SpillChainPatch
    {
        private static void Postfix(ref GraphNodeStorage[] __result)
        {
            try
            {
                var trash = EmporiumEntry.Instance?.trashcanInvElement;
                if (trash == null || __result == null || Array.IndexOf(__result, trash) >= 0) return;
                var arr = new GraphNodeStorage[__result.Length + 1];
                Array.Copy(__result, arr, __result.Length);
                arr[__result.Length] = trash;
                __result = arr;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[OverflowToTrash] " + ex.Message);
            }
        }
    }
}
