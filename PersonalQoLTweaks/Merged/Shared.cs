using System.Collections;
using System.Reflection;
using HarmonyLib;

namespace PqtShared
{
    // 툴팁 빌더(RichTextBuilder)의 줄 조각 목록에 직접 접근한다. 조각 클래스(TextSlice)와 목록(slices)이 private 이라
    // 리플렉션이 필요한데, Traverse.Create 를 부를 때마다 새로 찾지 않도록 필드 정보를 한 번만 찾아 둔다.
    // 모드 검사기는 계산된 Type 으로 하는 리플렉션을 막으므로(reflection-external) 타입은 typeof 나 문자열 상수로만 넘긴다.
    // 필드를 못 찾으면(게임 업데이트 등) 예전처럼 Traverse 로 읽는다.
    internal static class Slices
    {
        private static readonly FieldInfo SlicesField = AccessTools.Field(typeof(RichTextBuilder), "slices");
        private static readonly FieldInfo TextField = AccessTools.Field("RichTextBuilder+TextSlice:text");
        private static readonly FieldInfo NewLineField = AccessTools.Field("RichTextBuilder+TextSlice:isNewLine");

        internal static IList Of(RichTextBuilder builder)
        {
            if (builder == null) return null;
            if (SlicesField != null) return SlicesField.GetValue(builder) as IList;
            return Traverse.Create(builder).Field("slices").GetValue() as IList;
        }

        // 지금까지 들어간 조각 수 (Prefix 에서 기록해 두고 Postfix 에서 그 뒤만 고칠 때). 못 읽으면 -1.
        internal static int Count(RichTextBuilder builder)
        {
            IList list = Of(builder);
            return list != null ? list.Count : -1;
        }

        internal static string GetText(object slice)
        {
            if (slice == null) return null;
            if (TextField != null) return TextField.GetValue(slice) as string;
            return Traverse.Create(slice).Field("text").GetValue() as string;
        }

        internal static void SetText(object slice, string text)
        {
            if (slice == null) return;
            if (TextField != null) TextField.SetValue(slice, text);
            else Traverse.Create(slice).Field("text").SetValue(text);
        }

        internal static bool IsNewLine(object slice)
        {
            if (slice == null) return false;
            object v = NewLineField != null ? NewLineField.GetValue(slice) : Traverse.Create(slice).Field("isNewLine").GetValue();
            return v is bool b && b;
        }
    }

    // 모드 번역 문자열 + 번역이 없을 때 쓸 영어 기본값.
    internal static class Loc
    {
        internal static string Or(string key, string en, params object[] args)
        {
            string s = PenLabelerAssist.Text.Get(key, args);
            if (!string.IsNullOrEmpty(s) && s != key && !s.Contains("{0}")) return s;
            try { return string.Format(string.IsNullOrEmpty(s) || s == key ? en : s, args); }
            catch { return en; }
        }
    }

    // 아이템에 붙이는 모드 표시 태그 (아이템 상태와 함께 세이브에 저장된다).
    // IsTag 는 modifiedState 를 보는데 EnableTag(skipValidate) 는 state 만 바꾸므로 state 를 직접 본다.
    internal static class ItemMark
    {
        internal static bool Has(GameItem item, string tag)
        {
            try { return item != null && item.state != null && item.state.IsTag(tag); }
            catch { return false; }
        }

        internal static void Set(GameItem item, string tag)
        {
            try { if (item != null && !Has(item, tag)) item.EnableTag(tag, true); }
            catch { }
        }
    }
}
