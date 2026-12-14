using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AppraisalEnhancer
{
    // 감정 계산기: 감정 창 바로 밑에 같은 폭/배경으로 붙는 상자. 체크박스는 [카테고리] 별 가로 나열.
    // 플레이어가 직접 보고 판단한 상태를 체크하면 게임의 GetCorrectValue 와 같은 식으로 값을 계산해서
    // 입력 칸에 바로 넣는다 (숨겨진 정답을 읽지 않음).
    //   의수:  AppHandHelper.GetCorrectValue   (기본 100, 최저 50, 세트 보너스 포함)
    //   립위치: RibwichHelper.GetCorrectValue   (기본 150, 최저 40, 개봉/가짜면 40)
    //   플라즈마: PlasmaHelper.GetCorrectValue   (기본 300, 최저 90, 씰 보너스 포함)
    // 블록은 appraisalPanel 안에 있어서 감정 창이 닫히면 같이 사라진다.
    internal static class AppraisalCalculator
    {
        private const string PanelName = "PSMP_AppraisalCalc";
        private static bool _cbLogged;
        private const float BoxScale = 1.15f;   // 체크박스 크기 = 글자 크기 x 이만큼 (1.1.0: 0.9 → 1.15)
        private const float DeltaGap = 24f;
        private const float UncheckedAlpha = 0.7f; // 체크 안 된 항목 투명도 (체크된 것은 1)     // 항목 이름과 오른쪽 숫자 사이 최소 간격
        private const float MinAvail = 282f;    // 줄 최소 폭 (= 감정 상자 최소 폭 330 - 좌우 여백 24x2) → 숫자가 상자 오른쪽 끝에 붙게

        private sealed class Opt
        {
            public string Id, Group, Label;
            public int Delta;
            public Toggle Toggle;
        }

        private sealed class Section
        {
            public string TypeId;
            public GameObject Root;
            public readonly List<Opt> Opts = new List<Opt>();
            public Func<HashSet<string>, int> Compute;
        }

        private static GameObject _panel;
        private static TextMeshProUGUI _result;
        private static readonly Dictionary<string, Section> Sections = new Dictionary<string, Section>();
        private static Section _active;
        private static InspectionUIManager _ui;
        private static bool _failed, _syncing;

        // ── 계산식 (게임 코드와 같은 순서/조건) ──
        private static int Hand(HashSet<string> s)
        {
            int v = 100;
            if (s.Contains("gold")) v += 200; else if (s.Contains("carbon")) v += 50;
            if (s.Contains("neural")) v += 120; else if (s.Contains("emg")) v += 45; else if (s.Contains("unspec")) v -= 60;
            if (s.Contains("wear")) v -= 35; else if (s.Contains("damage")) v -= 85;
            if (s.Contains("armored")) v += 50;
            if (s.Contains("bladed")) v += 80;
            bool pristine = !s.Contains("wear") && !s.Contains("damage");
            if (s.Contains("carbon") && (s.Contains("emg") || s.Contains("neural")) && pristine && s.Contains("armored") && s.Contains("bladed")) v += 100;
            if (s.Contains("gold") && s.Contains("neural") && pristine) v += 200;
            return Math.Max(v, 50);
        }

        private static int Ribwich(HashSet<string> s)
        {
            if (s.Contains("opened") || s.Contains("fake")) return 40;
            int v = 150;
            if (s.Contains("meat")) v += 800;
            if (s.Contains("deluxe")) v += 300;
            if (s.Contains("edge_month")) v += 50;
            if (s.Contains("first_year")) v += 80;
            if (s.Contains("fac_high")) v += 50; else if (s.Contains("fac_low")) v -= 50;
            return Math.Max(v, 40);
        }

        private static int Plasma(HashSet<string> s)
        {
            int v = 300;
            bool wear = s.Contains("wear"), heavy = s.Contains("wear_heavy"), crack = s.Contains("crack"),
                 screw = s.Contains("screw"), reinforced = s.Contains("reinforced"),
                 poor = s.Contains("color_poor"), high = s.Contains("color_high"), std = !poor && !high;
            if (wear) v -= 45; else if (heavy) v -= 90;
            if (crack) v -= 150;
            if (screw) v -= 30;
            if (reinforced) v += 60;
            if (poor) v -= 150; else if (high) v += 150;
            bool noWear = !wear && !heavy;
            if (s.Contains("seal_ll") && (std || poor)) v += 60;
            else if (s.Contains("seal_zhonghua") && noWear && !crack && !screw && std) v += 120;
            else if (s.Contains("seal_republic") && !crack && std) v += 120;
            else if (s.Contains("seal_ignition") && !reinforced && noWear && !crack && !screw && high) v += 750;
            return Math.Max(v, 90);
        }

        private static void Define()
        {
            Add("hand", Hand,
                H("calc_h_material", "Material"),
                O("gold", "material", "calc_gold", "Gold plated", 200),
                O("carbon", "material", "calc_carbon", "Carbon composite", 50),
                H("calc_h_interface", "Interface"),
                O("neural", "iface", "calc_neural", "Neural", 120),
                O("emg", "iface", "calc_emg", "EMG+", 45),
                O("unspec", "iface", "calc_unspec", "Unspecified", -60),
                H("calc_h_condition", "Condition"),
                O("wear", "cond", "calc_wear", "Wear", -35),
                O("damage", "cond", "calc_damage", "Damage", -85),
                H("calc_h_addons", "Add-ons"),
                O("armored", null, "calc_armored", "Armored", 50),
                O("bladed", null, "calc_bladed", "Bladed", 80));
            Add("ribwich", Ribwich,
                H("calc_h_state", "State"),
                O("opened", null, "calc_opened", "Opened (= 40)", 0),
                O("fake", null, "calc_fake", "Counterfeit (= 40)", 0),
                H("calc_h_contents", "Contents"),
                O("meat", null, "calc_meat", "Double meat", 800),
                O("deluxe", null, "calc_deluxe", "Deluxe (bun + pickles)", 300),
                H("calc_h_production", "Production"),
                O("edge_month", null, "calc_edge_month", "First / last production month", 50),
                O("first_year", null, "calc_first_year", "First production year (425-429)", 80),
                H("calc_h_facility", "Facility"),
                O("fac_high", "fac", "calc_fac_high", "High-quality facility", 50, FacilityList(RibwichHelper.HIGH_QUALITY_FACILITY_NUMBERS)),
                O("fac_low", "fac", "calc_fac_low", "Low-quality facility", -50, FacilityList(RibwichHelper.LOW_QUALITY_FACILITY_NUMBERS)));
            Add("plasma_fuel", Plasma,
                H("calc_h_casing", "Casing"),
                O("wear", "wear", "calc_wear", "Wear", -45),
                O("wear_heavy", "wear", "calc_wear_heavy", "Heavy wear", -90),
                O("crack", null, "calc_crack", "Crack", -150),
                O("screw", null, "calc_screw", "Uncovered screw", -30),
                O("reinforced", null, "calc_reinforced", "Reinforced", 60),
                H("calc_h_color", "Color"),
                O("color_poor", "color", "calc_color_poor", "Poor color", -150),
                O("color_high", "color", "calc_color_high", "High-quality color", 150),
                H("calc_h_seal", "Seal (bonus if conditions met)"),
                O("seal_ll", "seal", "calc_seal_ll", "LL", 60),
                O("seal_zhonghua", "seal", "calc_seal_zhonghua", "Zhonghua", 120),
                O("seal_republic", "seal", "calc_seal_republic", "Republic", 120),
                O("seal_ignition", "seal", "calc_seal_ignition", "Ignition Lab", 750));
        }

        // 정의용 작은 헬퍼: Group == "#" 이면 소제목 줄
        private static Opt H(string key, string en) => new Opt { Group = "#", Label = L(key, en) };
        private static Opt O(string id, string group, string key, string en, int delta, string suffix = null) =>
            new Opt { Id = id, Group = group, Label = L(key, en) + (suffix ?? ""), Delta = delta };

        // 립위치 포장 시설 번호 목록 " (#1, 2, 5, 8, 21, 34)". 게임 상수를 그대로 읽어서 업데이트로 바뀌어도 맞게.
        private static string FacilityList(int[] numbers)
        {
            if (numbers == null || numbers.Length == 0) return "";
            var sorted = (int[])numbers.Clone();
            Array.Sort(sorted);
            return " (#" + string.Join(", ", sorted) + ")";
        }

        private static string L(string key, string en)
        {
            string s = Txt.Get(key);
            return string.IsNullOrEmpty(s) || s == key ? en : s;
        }

        private static List<(string type, Func<HashSet<string>, int> fn, Opt[] opts)> _defs;

        private static void Add(string type, Func<HashSet<string>, int> fn, params Opt[] opts)
        {
            SortByDelta(opts);
            _defs.Add((type, fn, opts));
        }

        // [카테고리] 안의 보기를 가격 영향 오름차순으로 (같으면 원래 순서 유지). 소제목 줄은 제자리.
        private static void SortByDelta(Opt[] opts)
        {
            int i = 0;
            while (i < opts.Length)
            {
                if (opts[i].Group == "#") { i++; continue; }
                int start = i;
                while (i < opts.Length && opts[i].Group != "#") i++;
                var run = new List<(Opt o, int idx)>();
                for (int k = start; k < i; k++) run.Add((opts[k], k));
                run.Sort((a, b) => a.o.Delta != b.o.Delta ? a.o.Delta.CompareTo(b.o.Delta) : a.idx.CompareTo(b.idx));
                for (int k = 0; k < run.Count; k++) opts[start + k] = run[k].o;
            }
        }

        // ── 매 프레임 (UpdateAppraisalPanel postfix) ──
        internal static void Tick(InspectionUIManager ui, string typeId, bool itemChanged, GameObject anchorRow, float refFont)
        {
            if (_failed) return;
            try
            {
                _ui = ui;
                if (_panel == null && !Build(ui, anchorRow, refFont)) return;
                Section sec = typeId != null && Sections.TryGetValue(typeId, out Section found) ? found : null;
                if (sec == null)
                {
                    _panel.SetActive(false);
                    _active = null;
                    return;
                }
                if (!_panel.activeSelf) _panel.SetActive(true);
                // 자리는 AppraisalLayout 이 감정 상자 안에 잡는다 (1.1.0)
                if (sec != _active || itemChanged)
                {
                    foreach (Section other in Sections.Values) other.Root.SetActive(other == sec);
                    _active = sec;
                    _syncing = true;
                    foreach (Opt o in sec.Opts) if (o.Toggle != null) o.Toggle.SetIsOnWithoutNotify(false);
                    _syncing = false;
                    ShowResult(sec, apply: false);
                }
                // 체크 안 된 항목은 흐리게, 체크된 것만 진하게 (1.1.0)
                foreach (Opt o in sec.Opts)
                {
                    if (o.Toggle == null) continue;
                    var cg = o.Toggle.GetComponent<CanvasGroup>();
                    if (cg == null) cg = o.Toggle.gameObject.AddComponent<CanvasGroup>();
                    float a = o.Toggle.isOn ? 1f : UncheckedAlpha;
                    if (!Mathf.Approximately(cg.alpha, a)) cg.alpha = a;
                }
            }
            catch (Exception ex)
            {
                _failed = true;
                Debug.LogWarning("[AppraisalCalculator] disabled: " + ex.Message);
                if (_panel != null) _panel.SetActive(false);
            }
        }

        // ── 위치: 감정(돋보기) 창 왼쪽 바깥에 바짝, 세로 가운데 ──
        // 감정 서비스 상자는 감정 창 아래쪽에 겹쳐 붙어 있으므로, 그 조상 중 "창" 크기인 것을 찾아 옆에 붙인다.
        // 왼쪽이 화면 밖으로 넘치면 오른쪽에 붙인다. 창을 못 찾으면 감정 서비스 상자 옆에 붙인다.
        private static readonly Vector3[] Corners = new Vector3[4];
        private static RectTransform _window;
        // 음수 = 창 쪽으로 겹쳐 붙임 (창 테두리 바깥 여백만큼 안으로)
        private const float SideGap = -130f;

        private static void Reposition(InspectionUIManager ui)
        {
            var rt = (RectTransform)_panel.transform;
            var service = (RectTransform)ui.appraisalPanel.transform;
            if (_window == null) _window = FindWindow(service);
            RectTransform target = _window != null ? _window : service;

            target.GetWorldCorners(Corners);
            float left = Corners[0].x, right = Corners[2].x;
            float bottom = Corners[0].y, top = Corners[1].y;
            float scale = rt.lossyScale.x > 0f ? rt.lossyScale.x : 1f;
            float gap = SideGap * scale;
            float boxW = rt.rect.width * scale;
            float boxH = rt.rect.height * scale;

            // 화면(루트 캔버스) 범위
            float screenLeft = float.MinValue, screenBottom = float.MinValue, screenTop = float.MaxValue;
            Canvas c = service.GetComponentInParent<Canvas>();
            if (c != null)
            {
                ((RectTransform)c.rootCanvas.transform).GetWorldCorners(Corners);
                screenLeft = Corners[0].x;
                screenBottom = Corners[0].y;
                screenTop = Corners[1].y;
            }

            // 세로: 창 가운데. 상자가 화면 위/아래로 넘치지 않게.
            float y = (top + bottom) * 0.5f + boxH * 0.5f;
            if (y > screenTop) y = screenTop;
            if (y - boxH < screenBottom) y = screenBottom + boxH;

            rt.pivot = new Vector2(0f, 1f);
            float x = left - gap - boxW >= screenLeft ? left - gap - boxW : right + gap;
            rt.position = new Vector3(x, y, rt.position.z);
        }

        // 감정 서비스 상자보다 확실히 넓고 화면 전체보다는 작은 첫 조상 = 감정 창
        private static RectTransform FindWindow(RectTransform service)
        {
            float serviceW = WorldWidth(service);
            float screenW = float.MaxValue;
            Canvas c = service.GetComponentInParent<Canvas>();
            if (c != null) screenW = WorldWidth((RectTransform)c.rootCanvas.transform);
            for (Transform t = service.parent; t != null; t = t.parent)
            {
                if (!(t is RectTransform r)) continue;
                if (r.GetComponent<Canvas>() != null && r.GetComponent<Canvas>().isRootCanvas) break;
                float w = WorldWidth(r);
                if (w > serviceW * 1.15f && w < screenW * 0.85f)
                {
                    Debug.Log("[AppraisalCalculator] attaching beside window '" + r.name + "'");
                    return r;
                }
            }
            Debug.Log("[AppraisalCalculator] window not found; attaching beside the appraisal box");
            return null;
        }

        // 지금 보이는 계산기 상자 (없으면 null) → AppraisalLayout 이 감정 상자 안에 놓는다
        internal static RectTransform ActiveRect => _panel != null && _panel.activeSelf ? (RectTransform)_panel.transform : null;

        internal static RectTransform FindWindowOf(RectTransform service) => FindWindow(service);

        // 마우스가 감정 상자(계산기 포함) 위에 있는지 (상자 뒤 아이템 툴팁 막기용)
        internal static bool IsMouseOverPanel()
        {
            if (_ui == null || _ui.appraisalPanel == null || !_ui.appraisalPanel.activeInHierarchy) return false;
            var rt = (RectTransform)_ui.appraisalPanel.transform;
            Canvas c = _ui.appraisalPanel.GetComponentInParent<Canvas>();
            Camera cam = c == null || c.renderMode == RenderMode.ScreenSpaceOverlay ? null : (c.worldCamera ?? c.rootCanvas.worldCamera);
            return RectTransformUtility.RectangleContainsScreenPoint(rt, Input.mousePosition, cam);
        }

        private static float WorldWidth(RectTransform r)
        {
            r.GetWorldCorners(Corners);
            return Corners[2].x - Corners[1].x;
        }

        private static void OnToggle(Section sec, Opt opt, bool on)
        {
            if (_syncing) return;
            if (on && opt.Group != null)
            {
                _syncing = true;
                foreach (Opt o in sec.Opts)
                    if (o != opt && o.Group == opt.Group && o.Toggle != null) o.Toggle.SetIsOnWithoutNotify(false);
                _syncing = false;
            }
            ShowResult(sec, apply: true);
        }

        private static void ShowResult(Section sec, bool apply)
        {
            var set = new HashSet<string>();
            foreach (Opt o in sec.Opts) if (o.Toggle != null && o.Toggle.isOn) set.Add(o.Id);
            int value = sec.Compute(set);
            if (_result != null) _result.text = string.Format(L("calc_result", "Estimate: {0}"), value);
            if (!apply || _ui == null || _ui.apprisalServiceInputField == null || _ui.currentInspectingItem == null) return;
            _ui.apprisalServiceInputField.text = value.ToString();
            _ui.currentInspectingItem.ModifyTag("APPRAISAL_DEFAULT_VALUE", delegate (TagState state)
            {
                state.Enable().SetInt(value);
            });
        }

        // ── UI 만들기 ──
        // 감정 창 왼쪽에 붙는 세로형 상자:
        //   계산값: N
        //   [카테고리]
        //   ㅁ내용
        //   ㅁ내용
        // 체크박스는 게임의 추궁 체크박스(toggle1)를 복제하고, 글자 크기는 게임 +/- 버튼 글자에 맞춘다.
        private static bool Build(InspectionUIManager ui, GameObject anchorRow, float refFont)
        {
            if (ui.toggle1 == null || anchorRow == null)
            {
                _failed = true;
                Debug.LogWarning("[AppraisalCalculator] template toggle / anchor row not found; feature off");
                return false;
            }
            _defs = new List<(string, Func<HashSet<string>, int>, Opt[])>();
            Define();

            var panelRt = (RectTransform)ui.appraisalPanel.transform;
            TMP_Text templateLabel = ui.toggle1.GetComponentInChildren<TMP_Text>(true);
            float font = refFont > 0f ? refFont : (templateLabel != null ? templateLabel.fontSize * 1.4f : 18f);
            const int Pad = 14;
            // 세로형: 폭은 가장 긴 항목에 맞춘다 (아래에서 계산). 임시값.
            float width = 200f;
            float avail = width - Pad * 2;
            var texts = new List<TextMeshProUGUI>();
            var rows = new List<RectTransform>(); // 체크박스 줄: 폭을 상자 폭에 맞춰야 숫자가 오른쪽 끝에 붙는다
            float maxW = 0f;

            // 감정 창은 손대지 않고, 같은 폭/배경의 상자를 만든다. 위치는 Reposition 이 매 프레임 감정 창 오른쪽에 맞춘다.
            _panel = new GameObject(PanelName, typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter), typeof(LayoutElement));
            var rt = (RectTransform)_panel.transform;
            rt.SetParent(panelRt, false);
            _panel.GetComponent<LayoutElement>().ignoreLayout = true;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(0f, -4f);
            rt.sizeDelta = new Vector2(width, 0f);

            Image bg = _panel.GetComponent<Image>();
            Image panelImg = ui.appraisalPanel.GetComponent<Image>();
            if (panelImg != null && panelImg.sprite != null)
            {
                bg.sprite = panelImg.sprite;
                bg.type = panelImg.type;
                bg.color = panelImg.color;
            }
            else
            {
                bg.color = new Color(0.78f, 0.77f, 0.68f, 1f);
            }
            bg.color = new Color(0f, 0f, 0f, 0f); // 1.1.0: 감정 상자 안에 들어가므로 배경 없음
            bg.raycastTarget = true; // 상자 뒤 게임 화면이 클릭되지 않게

            var vlg = _panel.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(Pad, Pad, 10, 12);
            vlg.spacing = 2f;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;
            var fitter = _panel.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained; // 폭은 아래에서 직접 지정
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            float lineH = font * 1.35f;
            _result = MakeText(rt, templateLabel, "", avail, lineH, font, bold: true);
            texts.Add(_result);
            _result.gameObject.SetActive(false); // 1.1.0: 값은 아래 큰 숫자로 보이므로 "계산값" 줄은 숨김
            maxW = Mathf.Max(maxW, _result.GetPreferredValues(string.Format(L("calc_result", "Estimate: {0}"), 99999)).x);

            foreach (var def in _defs)
            {
                var sec = new Section { TypeId = def.type, Compute = def.fn };
                GameObject holder = MakeStack(rt, "Sec_" + def.type, vertical: true, spacing: 1f);
                sec.Root = holder;
                var hrt = (RectTransform)holder.transform;

                foreach (Opt o in def.opts)
                {
                    if (o.Group == "#")
                    {
                        TextMeshProUGUI h = MakeText(hrt, templateLabel, "[" + o.Label + "]", avail, lineH, font * 0.9f, bold: false);
                        h.alpha = 0.75f;
                        texts.Add(h);
                        maxW = Mathf.Max(maxW, h.GetPreferredValues(h.text).x);
                        continue;
                    }
                    // 세로형: 항목 하나당 한 줄
                    Toggle t = MakeToggle(ui, o, font, out float w);
                    t.transform.SetParent(hrt, false);
                    rows.Add((RectTransform)t.transform);
                    o.Toggle = t;
                    maxW = Mathf.Max(maxW, w);
                    Section s = sec;
                    Opt opt = o;
                    t.onValueChanged.AddListener(on => OnToggle(s, opt, on));
                    sec.Opts.Add(o);
                }
                holder.SetActive(false);
                Sections[def.type] = sec;
            }

            // 실제 폭 = 가장 긴 줄 + 좌우 여백
            avail = Mathf.Max(MinAvail, Mathf.Ceil(maxW) + 2f);
            width = avail + Pad * 2;
            rt.sizeDelta = new Vector2(width, 0f);
            foreach (TextMeshProUGUI t in texts)
                t.rectTransform.sizeDelta = new Vector2(avail, t.rectTransform.sizeDelta.y);
            foreach (RectTransform r in rows)
                r.sizeDelta = new Vector2(avail, r.sizeDelta.y);

            // 감정 창 형제 요소가 클릭을 가로채지 않게 자체 Canvas 로 맨 위에서 클릭을 받는다 (2.9.1 수정 유지).
            Canvas parentCanvas = ui.appraisalPanel.GetComponentInParent<Canvas>();
            Canvas own = _panel.AddComponent<Canvas>();
            own.overrideSorting = true;
            if (parentCanvas != null)
            {
                Canvas root = parentCanvas.rootCanvas;
                own.sortingLayerID = root.sortingLayerID;
                own.sortingOrder = Mathf.Max(parentCanvas.sortingOrder, root.sortingOrder) + 50;
            }
            else
            {
                own.sortingOrder = 500;
            }
            _panel.AddComponent<GraphicRaycaster>();

            _panel.SetActive(false);
            return true;
        }

        private static Toggle MakeToggle(InspectionUIManager ui, Opt o, float font, out float width)
        {
            GameObject go = UnityEngine.Object.Instantiate(ui.toggle1.gameObject);
            go.name = "Opt_" + o.Id;
            go.SetActive(true);
            Toggle t = go.GetComponent<Toggle>();
            t.group = null;
            t.interactable = true;
            t.onValueChanged = new Toggle.ToggleEvent(); // 프리팹의 추궁 이슈 리스너 제거
            t.SetIsOnWithoutNotify(false);
            foreach (Graphic g in go.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = true;

            float box = Mathf.Round(font * BoxScale);
            float gap = Mathf.Round(font * 0.3f);
            if (go.transform.childCount > 0)
            {
                // child(0) = 체크박스 (InspectionUIManager 도 GetChild(1) 을 라벨로 씀)
                var cb = (RectTransform)go.transform.GetChild(0);
                cb.anchorMin = new Vector2(0f, 0.5f);
                cb.anchorMax = new Vector2(0f, 0.5f);
                cb.pivot = new Vector2(0f, 0.5f);
                cb.anchoredPosition = Vector2.zero;
                cb.sizeDelta = new Vector2(box, box);
                // 1.1.10: 체크 표시(자식)가 원래 크기·위치에 남아 상자와 어긋나고, 픽셀 그림이 1.15배로 번져 보였다
                // → 체크 표시를 상자에 꽉 맞추고, 그림 필터를 Point 로 (도트 그대로)
                for (int i = 0; i < cb.childCount; i++)
                {
                    if (!(cb.GetChild(i) is RectTransform ch)) continue;
                    ch.anchorMin = Vector2.zero;
                    ch.anchorMax = Vector2.one;
                    ch.pivot = new Vector2(0.5f, 0.5f);
                    ch.anchoredPosition = Vector2.zero;
                    ch.offsetMin = Vector2.zero;
                    ch.offsetMax = Vector2.zero;
                    ch.localScale = Vector3.one;
                }
                foreach (Image img in cb.GetComponentsInChildren<Image>(true))
                {
                    img.preserveAspect = true;
                    if (img.sprite != null && img.sprite.texture != null) img.sprite.texture.filterMode = FilterMode.Point;
                    if (!_cbLogged)
                        Debug.Log("[AppraisalCalculator] checkbox img '" + img.name + "' sprite=" + (img.sprite != null ? img.sprite.name + " " + img.sprite.rect : "null") + " type=" + img.type);
                }
                _cbLogged = true;
            }
            string sign = o.Delta > 0 ? "+" + o.Delta : o.Delta < 0 ? o.Delta.ToString() : "";
            string text = o.Label;
            float labelW = 0f;
            TMP_Text label = go.transform.childCount > 1 ? go.transform.GetChild(1).GetComponent<TMP_Text>() : go.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.enableAutoSizing = false;
                label.fontSize = font;
                label.enableWordWrapping = false;
                label.overflowMode = TextOverflowModes.Overflow;
                label.alignment = TextAlignmentOptions.MidlineLeft;
                label.text = text;
                RectTransform lrt = label.rectTransform;
                lrt.anchorMin = new Vector2(0f, 0f);
                lrt.anchorMax = new Vector2(1f, 1f);
                lrt.pivot = new Vector2(0f, 0.5f);
                lrt.offsetMin = new Vector2(box + gap, 0f);
                lrt.offsetMax = Vector2.zero;
                labelW = label.GetPreferredValues(text).x;
                // 가격 영향 숫자: 같은 글자 복제, 줄 오른쪽 끝 정렬 (1.1.0)
                if (sign.Length > 0)
                {
                    GameObject dgo = UnityEngine.Object.Instantiate(label.gameObject, go.transform);
                    dgo.name = "Delta";
                    var d = dgo.GetComponent<TMP_Text>();
                    d.text = sign;
                    d.alignment = TextAlignmentOptions.MidlineRight;
                    d.raycastTarget = false;
                    var drt = d.rectTransform;
                    drt.anchorMin = new Vector2(0f, 0f);
                    drt.anchorMax = new Vector2(1f, 1f);
                    drt.pivot = new Vector2(1f, 0.5f);
                    drt.offsetMin = new Vector2(box + gap, 0f);
                    drt.offsetMax = Vector2.zero;
                    labelW += DeltaGap + d.GetPreferredValues(sign).x;
                }
            }
            width = box + gap + labelW + 2f;
            float height = Mathf.Max(box, font * 1.3f);
            ((RectTransform)go.transform).sizeDelta = new Vector2(width, height);
            return t;
        }

        private static GameObject MakeStack(RectTransform parent, string name, bool vertical, float spacing)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(ContentSizeFitter));
            HorizontalOrVerticalLayoutGroup g;
            if (vertical) g = go.AddComponent<VerticalLayoutGroup>();
            else g = go.AddComponent<HorizontalLayoutGroup>();
            ((RectTransform)go.transform).SetParent(parent, false);
            g.spacing = spacing;
            g.childAlignment = vertical ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft;
            g.childControlWidth = false;
            g.childControlHeight = false;
            g.childForceExpandWidth = false;
            g.childForceExpandHeight = false;
            var f = go.GetComponent<ContentSizeFitter>();
            f.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return go;
        }

        private static TextMeshProUGUI MakeText(RectTransform parent, TMP_Text template, string text, float width, float height, float size, bool bold)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.sizeDelta = new Vector2(width, height);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (template != null)
            {
                tmp.font = template.font;
                tmp.color = template.color;
            }
            tmp.fontSize = size;
            tmp.raycastTarget = false;
            tmp.enableWordWrapping = false;
            tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.text = text;
            return tmp;
        }
    }
}
