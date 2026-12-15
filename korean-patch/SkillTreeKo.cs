using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace KoreanPatch
{
    // 창작마당 "深空当铺：天赋树系统 / Talent Tree" (skilltree, 3851003953) 한국어 (0.5.0).
    // 그 모드는 화면 글자를 전부 SkillTree.Loc.K(key, args) 로 고른다 (ModHelper.GetLocalized → 없으면 내장 중국어).
    // 한국어면 data/mod-translations/skilltree-ko.tsv 에서 돌려준다. 그 모드 폴더는 건드리지 않는다.
    internal static class SkillTreeKo
    {
        private const string AsmName = "SkillTree";
        private const string DataFile = "data/mod-translations/skilltree-ko.tsv";

        private static bool patched;
        private static Dictionary<string, string> table;

        internal static void Init()
        {
            try
            {
                if (TryPatch()) return;
                AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;
            }
            catch (Exception ex) { Debug.LogWarning("[KoreanPatch] skilltree: " + ex.Message); }
        }

        private static void OnAssemblyLoad(object sender, AssemblyLoadEventArgs e)
        {
            try
            {
                if (patched || e.LoadedAssembly.GetName().Name != AsmName) return;
                if (TryPatch()) AppDomain.CurrentDomain.AssemblyLoad -= OnAssemblyLoad;
            }
            catch (Exception ex) { Debug.LogWarning("[KoreanPatch] skilltree: " + ex.Message); }
        }

        private static bool TryPatch()
        {
            if (patched) return true;
            Type loc = AccessTools.TypeByName("SkillTree.Loc");
            if (loc == null) return false;
            var k = AccessTools.Method(loc, "K");
            if (k == null) return false;
            new Harmony("korean-patch.skilltree").Patch(k, prefix: new HarmonyMethod(typeof(SkillTreeKo), nameof(KPrefix)));
            patched = true;
            Debug.Log("[KoreanPatch] skilltree Korean hooked");
            return true;
        }

        private static bool IsKorean()
        {
            try
            {
                var locale = LocalizationSettings.SelectedLocale;
                return locale != null && locale.Identifier.Code != null && locale.Identifier.Code.StartsWith("ko", StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        private static bool KPrefix(string key, object[] args, ref string __result)
        {
            try
            {
                if (string.IsNullOrEmpty(key) || !IsKorean()) return true;
                Load();
                if (!table.TryGetValue(key, out string ko)) return true;
                __result = args == null || args.Length == 0 ? ko : string.Format(ko, args);
                return false;
            }
            catch (Exception ex) { Debug.LogWarning("[KoreanPatch] skilltree " + key + ": " + ex.Message); return true; }
        }

        private static void Load()
        {
            if (table != null) return;
            table = new Dictionary<string, string>(StringComparer.Ordinal);
            try
            {
                string data = ModHelper.ReadModFileText(KoreanPatchMod.ModId, DataFile);
                foreach (string raw in (data ?? "").Split('\n'))
                {
                    string line = raw.TrimEnd('\r');
                    if (line.Length == 0 || line[0] == '#') continue;
                    int tab = line.IndexOf('\t');
                    if (tab <= 0) continue;
                    table[line.Substring(0, tab)] = line.Substring(tab + 1).Replace("\\n", "\n");
                }
            }
            catch (Exception ex) { Debug.LogWarning("[KoreanPatch] skilltree data: " + ex.Message); }
            Debug.Log("[KoreanPatch] skilltree: " + table.Count + " strings");
        }
    }
}
