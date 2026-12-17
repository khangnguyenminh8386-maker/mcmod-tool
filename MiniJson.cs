using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MCModTool
{
    /// <summary>
    /// JSON parser/serializer tối giản, chỉ dùng cho jar mod (không phụ thuộc thư viện ngoài).
    /// </summary>
    public static class MiniJson
    {
        public static object Parse(string json)
        {
            if (json == null) throw new ArgumentNullException("json");
            int i = 0;
            if (json.Length > 0 && json[0] == '\uFEFF') i = 1;
            object v = ParseValue(json, ref i);
            SkipWs(json, ref i);
            if (i < json.Length) throw new FormatException("JSON: có ký tự thừa ở vị trí " + i);
            return v;
        }

        private static void SkipWs(string s, ref int i)
        {
            while (i < s.Length && (s[i] == ' ' || s[i] == '\t' || s[i] == '\r' || s[i] == '\n')) i++;
        }

        private static object ParseValue(string s, ref int i)
        {
            SkipWs(s, ref i);
            if (i >= s.Length) throw new FormatException("JSON: hết dữ liệu");
            char c = s[i];
            if (c == '{') return ParseObject(s, ref i);
            if (c == '[') return ParseArray(s, ref i);
            if (c == '"') return ParseString(s, ref i);
            if (c == 't') { Expect(s, ref i, "true"); return true; }
            if (c == 'f') { Expect(s, ref i, "false"); return false; }
            if (c == 'n') { Expect(s, ref i, "null"); return null; }
            return ParseNumber(s, ref i);
        }

        private static void Expect(string s, ref int i, string word)
        {
            if (i + word.Length > s.Length || string.CompareOrdinal(s, i, word, 0, word.Length) != 0)
                throw new FormatException("JSON: không hợp lệ ở vị trí " + i);
            i += word.Length;
        }

        private static Dictionary<string, object> ParseObject(string s, ref int i)
        {
            Dictionary<string, object> d = new Dictionary<string, object>(StringComparer.Ordinal);
            i++; // {
            SkipWs(s, ref i);
            if (i < s.Length && s[i] == '}') { i++; return d; }
            while (true)
            {
                SkipWs(s, ref i);
                if (i >= s.Length || s[i] != '"') throw new FormatException("JSON: thiếu tên trường ở vị trí " + i);
                string key = ParseString(s, ref i);
                SkipWs(s, ref i);
                if (i >= s.Length || s[i] != ':') throw new FormatException("JSON: thiếu ':' ở vị trí " + i);
                i++;
                d[key] = ParseValue(s, ref i);
                SkipWs(s, ref i);
                if (i >= s.Length) throw new FormatException("JSON: hết dữ liệu trong object");
                if (s[i] == ',') { i++; continue; }
                if (s[i] == '}') { i++; return d; }
                throw new FormatException("JSON: thiếu ',' hoặc '}' ở vị trí " + i);
            }
        }

        private static List<object> ParseArray(string s, ref int i)
        {
            List<object> list = new List<object>();
            i++; // [
            SkipWs(s, ref i);
            if (i < s.Length && s[i] == ']') { i++; return list; }
            while (true)
            {
                list.Add(ParseValue(s, ref i));
                SkipWs(s, ref i);
                if (i >= s.Length) throw new FormatException("JSON: hết dữ liệu trong array");
                if (s[i] == ',') { i++; continue; }
                if (s[i] == ']') { i++; return list; }
                throw new FormatException("JSON: thiếu ',' hoặc ']' ở vị trí " + i);
            }
        }

        private static string ParseString(string s, ref int i)
        {
            if (i >= s.Length || s[i] != '"') throw new FormatException("JSON: mong đợi chuỗi ở vị trí " + i);
            i++;
            StringBuilder sb = new StringBuilder();
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }
                if (i >= s.Length) break;
                char e = s[i++];
                switch (e)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        if (i + 4 > s.Length) throw new FormatException("JSON: escape \\u không hợp lệ");
                        string hex = s.Substring(i, 4);
                        int code;
                        if (!int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code))
                            throw new FormatException("JSON: escape \\u không hợp lệ");
                        sb.Append((char)code);
                        i += 4;
                        break;
                    default:
                        throw new FormatException("JSON: escape không hợp lệ \\" + e);
                }
            }
            throw new FormatException("JSON: chuỗi chưa đóng");
        }

        private static object ParseNumber(string s, ref int i)
        {
            int start = i;
            while (i < s.Length && ("+-0123456789.eE".IndexOf(s[i]) >= 0)) i++;
            if (i == start) throw new FormatException("JSON: không hợp lệ ở vị trí " + i);
            string token = s.Substring(start, i - start);
            double d;
            if (!double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out d))
                throw new FormatException("JSON: số không hợp lệ: " + token);
            return d;
        }

        // ---------- Serialize ----------

        public static string Serialize(object value, bool pretty)
        {
            StringBuilder sb = new StringBuilder();
            WriteValue(sb, value, pretty, 0);
            return sb.ToString();
        }

        private static void AppendIndent(StringBuilder sb, int level)
        {
            for (int i = 0; i < level; i++) sb.Append("  ");
        }

        private static void WriteValue(StringBuilder sb, object value, bool pretty, int indent)
        {
            if (value == null) { sb.Append("null"); return; }
            string str = value as string;
            if (str != null) { WriteString(sb, str); return; }
            if (value is bool) { sb.Append(((bool)value) ? "true" : "false"); return; }
            if (value is double) { sb.Append(((double)value).ToString("R", CultureInfo.InvariantCulture)); return; }
            if (value is float) { sb.Append(((float)value).ToString("R", CultureInfo.InvariantCulture)); return; }
            if (value is long || value is int || value is short || value is byte || value is decimal)
            {
                sb.Append(Convert.ToString(value, CultureInfo.InvariantCulture));
                return;
            }
            IDictionary dict = value as IDictionary;
            if (dict != null)
            {
                sb.Append('{');
                bool first = true;
                foreach (DictionaryEntry entry in dict)
                {
                    if (!first) sb.Append(',');
                    if (pretty) { sb.Append('\n'); AppendIndent(sb, indent + 1); }
                    WriteString(sb, Convert.ToString(entry.Key, CultureInfo.InvariantCulture));
                    sb.Append(pretty ? ": " : ":");
                    WriteValue(sb, entry.Value, pretty, indent + 1);
                    first = false;
                }
                if (pretty && dict.Count > 0) { sb.Append('\n'); AppendIndent(sb, indent); }
                sb.Append('}');
                return;
            }
            IEnumerable list = value as IEnumerable;
            if (list != null)
            {
                sb.Append('[');
                bool first = true;
                foreach (object item in list)
                {
                    if (!first) sb.Append(',');
                    if (pretty) { sb.Append('\n'); AppendIndent(sb, indent + 1); }
                    WriteValue(sb, item, pretty, indent + 1);
                    first = false;
                }
                if (pretty && !first) { sb.Append('\n'); AppendIndent(sb, indent); }
                sb.Append(']');
                return;
            }
            WriteString(sb, Convert.ToString(value, CultureInfo.InvariantCulture));
        }

        public static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20)
                            sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else
                            sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        public static string Quote(string s)
        {
            StringBuilder sb = new StringBuilder();
            WriteString(sb, s);
            return sb.ToString();
        }

        // ---------- Sửa 1 trường chuỗi ở tầng ngoài cùng (giữ nguyên phần còn lại) ----------

        public static string ReplaceTopLevelString(string json, string key, string newValue)
        {
            if (json == null) throw new ArgumentNullException("json");
            int i = (json.Length > 0 && json[0] == '\uFEFF') ? 1 : 0;
            int depth = 0;
            while (i < json.Length)
            {
                char c = json[i];
                if (c == '"')
                {
                    int end = FindStringEnd(json, i);
                    if (depth == 1)
                    {
                        int tmp = i;
                        string k = ParseString(json, ref tmp);
                        int j = end + 1;
                        while (j < json.Length && char.IsWhiteSpace(json[j])) j++;
                        if (j < json.Length && json[j] == ':' && k == key)
                        {
                            j++;
                            while (j < json.Length && char.IsWhiteSpace(json[j])) j++;
                            if (j >= json.Length || json[j] != '"')
                                throw new FormatException("Giá trị của \"" + key + "\" không phải chuỗi.");
                            int vEnd = FindStringEnd(json, j);
                            return json.Substring(0, j) + Quote(newValue) + json.Substring(vEnd + 1);
                        }
                    }
                    i = end + 1;
                    continue;
                }
                if (c == '{' || c == '[') depth++;
                else if (c == '}' || c == ']') depth--;
                i++;
            }
            throw new FormatException("Không tìm thấy trường \"" + key + "\" trong fabric.mod.json.");
        }

        /// <summary>
        /// Đặt một trường chuỗi ở tầng ngoài cùng: nếu đã có thì thay giá trị, nếu chưa có thì thêm mới.
        /// Giữ nguyên toàn bộ nội dung/định dạng còn lại của file.
        /// </summary>
        public static string SetTopLevelString(string json, string key, string newValue)
        {
            try
            {
                return ReplaceTopLevelString(json, key, newValue);
            }
            catch (FormatException)
            {
                // Trường chưa tồn tại -> chèn vào cuối object gốc.
            }

            int start = (json.Length > 0 && json[0] == '\uFEFF') ? 1 : 0;
            while (start < json.Length && char.IsWhiteSpace(json[start])) start++;
            if (start >= json.Length || json[start] != '{')
                throw new FormatException("fabric.mod.json không phải object JSON.");

            int end = FindMatchingBrace(json, start);
            int last = end - 1;
            while (last > start && char.IsWhiteSpace(json[last])) last--;
            bool hasMembers = last > start;

            string insert = (hasMembers ? "," : "") + "\n  " + Quote(key) + ": " + Quote(newValue);
            string result = json.Substring(0, last + 1) + insert + json.Substring(last + 1);
            return result;
        }

        private static int FindMatchingBrace(string s, int openIndex)
        {
            int depth = 0;
            for (int i = openIndex; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '"') { i = FindStringEnd(s, i); continue; }
                if (c == '{' || c == '[') depth++;
                else if (c == '}' || c == ']')
                {
                    depth--;
                    if (depth == 0) return i;
                }
            }
            throw new FormatException("JSON: object chưa đóng");
        }

        private static int FindStringEnd(string s, int start)
        {
            int i = start + 1;
            while (i < s.Length)
            {
                char c = s[i];
                if (c == '\\') { i += 2; continue; }
                if (c == '"') return i;
                i++;
            }
            throw new FormatException("JSON: chuỗi chưa đóng");
        }
    }
}
