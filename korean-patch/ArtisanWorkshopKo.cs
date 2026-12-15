using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace KoreanPatch
{
    // 창작마당 "匠作工坊 / Artisan Workshop" (artisan_workshop, 3844812991) 한국어 (0.4.0, 0.5.0).
    // 0.5.0: 그 모드 0.2.11 은 화면 글자 대부분을 키(Loc.Get, Localization/en.csv)로 찾는다.
    //  - 키 번역: data/mod-translations/artisan-workshop-ko-keys.tsv 를 Loc.TryResolve 앞에서 돌려준다 (안내서 guide.* 키 포함).
    //  - 묶음 이름의 {item:<id>} 는 게임 아이템 표의 한국어 이름으로 바꾼다.
    //  - 예전 안내서 통째 교체(ko-kr json)는 뺐다: 영어판 안내서를 guide.* 키로 번역한다.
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
        private const string KeysFile = "data/mod-translations/artisan-workshop-ko-keys.tsv";

        private static bool patched;
        private static Dictionary<string, string> exact;
        private static List<KeyValuePair<string, string>> pieces;
        private static Dictionary<string, string> packIds;
        private static Dictionary<string, string> keyed;     // 키 → 한국어 ({item:id} 그대로)
        private static Dictionary<string, string> resolved;  // 키 → {item:id} 를 바꾼 최종 한국어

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
            Type loc = AccessTools.TypeByName("ArtisanWorkshop.Loc");
            var resolve = loc != null ? AccessTools.Method(loc, "TryResolve") : null;
            if (resolve != null) harmony.Patch(resolve, prefix: new HarmonyMethod(typeof(ArtisanWorkshopKo), nameof(ResolvePrefix)));
            patched = true;
            Debug.Log("[KoreanPatch] artisan workshop Korean hooked (text " + (text != null) + ", keys " + (resolve != null) + ")");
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

        // 키 번역: 한국어면 우리 표에서 찾아 돌려주고 원래 함수를 건너뛴다. 없거나 아이템 이름을 아직 못 찾으면 원래대로.
        private static bool ResolvePrefix(string key, ref string text, ref bool __result)
        {
            try
            {
                if (string.IsNullOrEmpty(key) || !IsKorean()) return true;
                LoadKeys();
                if (resolved.TryGetValue(key, out string done)) { text = done; __result = true; return false; }
                if (!keyed.TryGetValue(key, out string raw)) return true;
                string ko = FillItems(raw);
                if (ko == null) return true;
                resolved[key] = ko;
                text = ko; __result = true;
                return false;
            }
            catch (Exception ex) { Debug.LogWarning("[KoreanPatch] artisan workshop key: " + ex.Message); return true; }
        }

        private static readonly Regex ItemRef = new Regex(@"\{item:([a-z0-9_]+)\}", RegexOptions.Compiled);

        // {item:id} → 게임 한국어 아이템 이름. 하나라도 못 찾으면 null (표가 아직 안 올라왔을 수 있어 저장하지 않는다)
        private static string FillItems(string raw)
        {
            if (raw.IndexOf("{item:", StringComparison.Ordinal) < 0) return raw;
            bool ok = true;
            string r = ItemRef.Replace(raw, m =>
            {
                string v = null;
                v = GameItemName(m.Groups[1].Value);
                if (string.IsNullOrEmpty(v)) { ok = false; return m.Value; }
                return v;
            });
            return ok ? r : null;
        }

        // 게임 아이템 이름 (0.5.2): 표 항목을 직접 읽으면 번역 전 글자라, 게임처럼 GetLocalizedString 으로 받는다 (한국어 번역이 여기서 붙는다)
        private static string GameItemName(string id)
        {
            try
            {
                string key = "item_" + id + "_name";
                string v = LocalizationSettings.StringDatabase.GetLocalizedString("Item", key);
                if (string.IsNullOrEmpty(v) || v == key || v.IndexOf("No translation", StringComparison.OrdinalIgnoreCase) >= 0) return null;
                return v;
            }
            catch { return null; }
        }

        private static void LoadKeys()
        {
            if (keyed != null) return;
            keyed = new Dictionary<string, string>(StringComparer.Ordinal);
            resolved = new Dictionary<string, string>(StringComparer.Ordinal);
            try
            {
                string data = ModHelper.ReadModFileText(KoreanPatchMod.ModId, KeysFile);
                foreach (string raw in (data ?? "").Split('\n'))
                {
                    string line = raw.TrimEnd('\r');
                    if (line.Length == 0 || line[0] == '#') continue;
                    int tab = line.IndexOf('\t');
                    if (tab <= 0) continue;
                    keyed[line.Substring(0, tab)] = line.Substring(tab + 1).Replace("\\n", "\n");
                }
            }
            catch (Exception ex) { Debug.LogWarning("[KoreanPatch] artisan workshop keys: " + ex.Message); }
            Debug.Log("[KoreanPatch] artisan workshop: " + keyed.Count + " keyed strings");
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
                string v = GameItemName(id);
                if (!string.IsNullOrEmpty(v)) return v;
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
