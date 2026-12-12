using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace KoreanPatch
{
    // 창작마당 "匠作工坊 / Artisan Workshop" (artisan_workshop, 3844812991) 한국어 (0.4.0).
    // 그 모드는 화면 글자를 전부 ModEntry.Text(중국어, 영어) 로 고르고(중국어가 아니면 영어), 안내서는 lang/<언어>/workshop_guide.json 을 읽는다.
    //  - Text 결과(영어)를 한국어로: data/mod-translations/artisan-workshop-ko.tsv (= 통째 / ~ 조각) + 숫자·이름이 들어간 문장은 아래 패턴.
    //  - "Pack of X" 묶음 이름: 게임 아이템 표의 한국어 이름(item_<id>_name, id 는 그 모드의 packaging.tsv) + " 묶음".
    //  - 안내서: 한국어면 ko-kr 판을 고르게 하고(BundledLocale), 그 파일 읽기를 우리 파일로 바꾼다(ModHelper.ReadModFileText).
    // 그 모드가 없으면 아무것도 안 한다. 그 모드가 나중에 로드되면 어셈블리 로드 때 붙인다.
    internal static class ArtisanWorkshopKo
    {
        private const string OtherModId = "artisan_workshop";
        private const string AsmName = "ArtisanWorkshop";
        private const string DataFile = "data/mod-translations/artisan-workshop-ko.tsv";
        private const string GuideFile = "data/mod-translations/artisan-workshop-guide-ko.json";
        private const string GuideLocale = "ko-kr";

        private static bool patched;
        private static Dictionary<string, string> exact;
        private static List<KeyValuePair<string, string>> pieces;
        private static Dictionary<string, string> packIds;

        internal static void Init()
        {
            try
            {
                if (TryPatch()) return;
                AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;
            }
            catch (Exception ex) { Debug.LogWarning("[KoreanPatch] artisan workshop: " + ex.Message); }
        }

        private static void OnAssemblyLoad(object sender, AssemblyLoadEventArgs e)
        {
            try
            {
                if (patched || e.LoadedAssembly.GetName().Name != AsmName) return;
                if (TryPatch()) AppDomain.CurrentDomain.AssemblyLoad -= OnAssemblyLoad;
            }
            catch (Exception ex) { Debug.LogWarning("[KoreanPatch] artisan workshop: " + ex.Message); }
        }

        private static bool TryPatch()
        {
            if (patched) return true;
            Type entry = AccessTools.TypeByName("ArtisanWorkshop.ModEntry");
            if (entry == null) return false;
            var harmony = new Harmony("korean-patch.artisan-workshop");
            var text = AccessTools.Method(entry, "Text");
            if (text != null) harmony.Patch(text, postfix: new HarmonyMethod(typeof(ArtisanWorkshopKo), nameof(TextPostfix)));
            Type guide = AccessTools.TypeByName("ArtisanWorkshop.WorkshopGuide");
            var bundled = guide != null ? AccessTools.Method(guide, "BundledLocale") : null;
            if (bundled != null) harmony.Patch(bundled, postfix: new HarmonyMethod(typeof(ArtisanWorkshopKo), nameof(LocalePostfix)));
            var read = AccessTools.Method(typeof(ModHelper), nameof(ModHelper.ReadModFileText));
            if (read != null) harmony.Patch(read, prefix: new HarmonyMethod(typeof(ArtisanWorkshopKo), nameof(ReadPrefix)));
            patched = true;
            Debug.Log("[KoreanPatch] artisan workshop Korean hooked (text " + (text != null) + ", guide " + (bundled != null) + ")");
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

        private static void TextPostfix(ref string __result)
        {
            if (string.IsNullOrEmpty(__result) || !IsKorean()) return;
            try { __result = Translate(__result); }
            catch (Exception ex) { Debug.LogWarning("[KoreanPatch] artisan workshop text: " + ex.Message); }
        }

        private static void LocalePostfix(string code, ref string __result)
        {
            if (code != null && code.StartsWith("ko", StringComparison.OrdinalIgnoreCase) && Has(GuideFile)) __result = GuideLocale;
        }

        private static bool ReadPrefix(string modId, string relativePath, ref string __result)
        {
            if (modId != OtherModId || relativePath == null) return true;
            if (relativePath.Replace('\\', '/') != "lang/" + GuideLocale + "/workshop_guide.json") return true;
            string ours = ModHelper.ReadModFileText(KoreanPatchMod.ModId, GuideFile);
            if (string.IsNullOrEmpty(ours)) return true;
            __result = ours;
            return false;
        }

        private static bool Has(string file)
        {
            try { return ModHelper.ModFileExists(KoreanPatchMod.ModId, file); } catch { return false; }
        }

        // ---- 번역 ----
        private static readonly Regex PackOf = new Regex(@"^Pack of (.+)$", RegexOptions.Singleline);
        private static readonly Regex PackCount = new Regex(@"^(.*) \(Pack of (\d+)\)$", RegexOptions.Singleline);
        private static readonly Regex Heat = new Regex(@"^Contains stolen goods\. Highest heat (\d+)%$");
        private static readonly Regex Paused = new Regex(@"^Sale paused: (.*)$", RegexOptions.Singleline);
        private static readonly Regex Inside = new Regex(@"^(.*) inside: (.*)$", RegexOptions.Singleline);
        private static readonly Regex Formula = new Regex(@"^(.*) Formula$", RegexOptions.Singleline);

        internal static string Translate(string s)
        {
            Load();
            if (exact.TryGetValue(s, out string ko)) return ko;
            Match m;
            if ((m = PackCount.Match(s)).Success) return m.Groups[1].Value + " (묶음 ×" + m.Groups[2].Value + ")";
            if ((m = PackOf.Match(s)).Success) return ItemName(m.Groups[1].Value) + " 묶음";
            if ((m = Heat.Match(s)).Success) return "장물 포함. 최고 수배도 " + m.Groups[1].Value + "%";
            if ((m = Paused.Match(s)).Success) return "판매 중지: " + Translate(m.Groups[1].Value);
            if ((m = Inside.Match(s)).Success) return "상자 안 " + m.Groups[1].Value + ": " + Translate(m.Groups[2].Value);
            if ((m = Formula.Match(s)).Success) return m.Groups[1].Value + " 제조법";
            // 옵션 설명: 영어 조각을 한국어 조각으로 (긴 것부터, 색 태그는 그대로)
            string r = s;
            foreach (var kv in pieces)
                if (r.IndexOf(kv.Key, StringComparison.Ordinal) >= 0) r = r.Replace(kv.Key, kv.Value);
            return r;
        }

        // 묶음 안 물건 이름: 사전 → 게임 아이템 표의 한국어 이름 → 영어 그대로
        private static string ItemName(string english)
        {
            if (exact.TryGetValue(english, out string ko)) return ko;
            if (packIds.TryGetValue(english, out string id))
            {
                try
                {
                    var table = LocalizationSettings.StringDatabase.GetTable("Item");
                    string v = table?.GetEntry("item_" + id + "_name")?.Value;
                    if (!string.IsNullOrEmpty(v)) return v;
                }
                catch { }
            }
            return english;
        }

        private static void Load()
        {
            if (exact != null) return;
            exact = new Dictionary<string, string>(StringComparer.Ordinal);
            pieces = new List<KeyValuePair<string, string>>();
            packIds = new Dictionary<string, string>(StringComparer.Ordinal);
            try
            {
                string data = ModHelper.ReadModFileText(KoreanPatchMod.ModId, DataFile);
                foreach (string raw in (data ?? "").Split('\n'))
                {
                    string line = raw.TrimEnd('\r');
                    if (line.Length == 0 || line[0] == '#') continue;
                    string[] f = line.Split('\t');
                    if (f.Length < 3) continue;
                    string en = f[1].Replace("\\n", "\n"), ko = f[2].Replace("\\n", "\n");
                    if (f[0] == "=") exact[en] = ko;
                    else if (f[0] == "~") pieces.Add(new KeyValuePair<string, string>(en, ko));
                }
                pieces.Sort((a, b) => b.Key.Length.CompareTo(a.Key.Length));
            }
            catch (Exception ex) { Debug.LogWarning("[KoreanPatch] artisan workshop data: " + ex.Message); }
            try
            {
                // 그 모드의 packaging.tsv: group, input(아이템 id), chinese, english, ...
                string pk = ModHelper.ReadModFileText(OtherModId, "packaging.tsv");
                foreach (string raw in (pk ?? "").Split('\n'))
                {
                    string line = raw.TrimEnd('\r');
                    if (line.Length == 0 || line[0] == '#') continue;
                    string[] f = line.Split('\t');
                    if (f.Length > 3 && f[3].Length > 0 && !packIds.ContainsKey(f[3])) packIds[f[3]] = f[1];
                }
            }
            catch (Exception ex) { Debug.LogWarning("[KoreanPatch] artisan workshop packaging: " + ex.Message); }
            Debug.Log("[KoreanPatch] artisan workshop: " + exact.Count + " strings, " + pieces.Count + " pieces, " + packIds.Count + " pack names");
        }
    }
}
