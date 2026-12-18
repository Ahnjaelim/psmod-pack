using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace KoreanPatch
{
    // 창작마당 "电话界面优化 Phone Layout" (phonelayout, 3830672174) 한국어 (0.5.7).
    // 그 모드는 단축 다이얼 이름 뒤에 붙는 메모를 코드 안 정적 사전(Notes)에 중국어로 박아 두고,
    // 혁명군 상인 이름도 중국어로 덮어쓴다(NameOverrides). 사전 값을 한국어로 바꾸고 이름 덮어쓰기는 없앤다
    // (게임의 한국어 이름이 그대로 나온다). 그 모드 파일은 건드리지 않는다.
    internal static class PhoneLayoutKo
    {
        private const string AsmName = "PhoneLayout";
        private static bool done;

        private static readonly Dictionary<long, string> Ko = new Dictionary<long, string>
        {
            { 56371L, "광석" },       // 买矿 (광산 업자)
            { 4615L, "마취제" },      // 买麻醉
            { 3319L, "드림 더스트" }, // 买梦尘
            { 51189L, "혁명군" },     // 革命军
        };

        internal static void Init()
        {
            try
            {
                if (TryApply()) return;
                AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;
            }
            catch (Exception ex) { Debug.LogWarning("[KoreanPatch] phonelayout: " + ex.Message); }
        }

        private static void OnAssemblyLoad(object sender, AssemblyLoadEventArgs e)
        {
            try
            {
                if (done || e.LoadedAssembly.GetName().Name != AsmName) return;
                if (TryApply()) AppDomain.CurrentDomain.AssemblyLoad -= OnAssemblyLoad;
            }
            catch (Exception ex) { Debug.LogWarning("[KoreanPatch] phonelayout: " + ex.Message); }
        }

        private static bool TryApply()
        {
            if (done) return true;
            Type t = AccessTools.TypeByName("PhoneLayout.PhoneLayoutController");
            if (t == null) return false;
            var notes = AccessTools.Field(t, "Notes")?.GetValue(null) as Dictionary<long, string>;
            var names = AccessTools.Field(t, "NameOverrides")?.GetValue(null) as Dictionary<long, string>;
            if (notes != null)
                foreach (var kv in Ko) notes[kv.Key] = kv.Value;
            names?.Clear();
            done = true;
            Debug.Log("[KoreanPatch] phonelayout Korean notes applied");
            return true;
        }
    }
}
