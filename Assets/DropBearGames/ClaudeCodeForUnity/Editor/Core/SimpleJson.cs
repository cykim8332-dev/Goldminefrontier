// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System.Collections.Generic;
using System.Text;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Minimal JSON helpers used by the MCP server. JsonUtility cannot serialize
    /// the Dictionary-keyed schemas we send to MCP clients (and cannot be called
    /// off the main thread); these helpers fill that gap.
    ///
    /// Extraction works by scanning the TOP-LEVEL members of the given JSON object
    /// only. A key inside a nested object or array is never matched, so a payload
    /// like {"arguments":{"name":"foo"},"name":"my_tool"} always resolves "name"
    /// to "my_tool" regardless of member order.
    /// </summary>
    internal static class SimpleJson
    {
        #region Public Methods

        /// <summary>JSON-serializes an InputSchema for MCP tools/list responses.</summary>
        public static string SerializeInputSchema(InputSchema schema)
        {
            var sb = new StringBuilder();
            AppendInputSchema(sb, schema);
            return sb.ToString();
        }

        /// <summary>
        /// Extracts the raw JSON value (string or primitive) for a top-level key.
        /// Returns e.g. <c>42</c> (no quotes) for a number or <c>"hello"</c> (with quotes) for a string.
        /// Used for JSON-RPC id extraction where the id may be a number or string.
        /// Object and array values return false.
        /// </summary>
        public static bool TryGetRawValue(string json, string key, out string rawValue)
        {
            rawValue = null;
            if (!TryFindTopLevelValue(json, key, out int start, out int end)) return false;
            char c = json[start];
            if (c == '{' || c == '[') return false;
            rawValue = json.Substring(start, end - start);
            return true;
        }

        /// <summary>
        /// Extracts the JSON object <c>{...}</c> that is the top-level value of <paramref name="key"/>.
        /// Returns the braced substring including nested objects/arrays.
        /// </summary>
        public static bool TryGetObjectJson(string json, string key, out string objectJson)
        {
            objectJson = null;
            if (!TryFindTopLevelValue(json, key, out int start, out int end)) return false;
            if (json[start] != '{') return false;
            objectJson = json.Substring(start, end - start);
            return true;
        }

        /// <summary>
        /// Extracts the JSON array <c>[...]</c> that is the top-level value of <paramref name="key"/>.
        /// Returns the bracketed substring including any nested objects/arrays.
        /// </summary>
        public static bool TryGetArrayJson(string json, string key, out string arrayJson)
        {
            arrayJson = null;
            if (!TryFindTopLevelValue(json, key, out int start, out int end)) return false;
            if (json[start] != '[') return false;
            arrayJson = json.Substring(start, end - start);
            return true;
        }

        /// <summary>
        /// Splits a JSON array string (as returned by <see cref="TryGetArrayJson"/>) into the raw
        /// substrings of its TOP-LEVEL elements. Each returned string is a complete, standalone JSON
        /// value — an object <c>{...}</c>, array, string, or primitive — so the top-level extraction
        /// helpers above work directly on any element that is itself an object. Nested commas and
        /// brackets inside an element are respected (they never split an element). Whitespace around
        /// each element is trimmed. Returns an empty list for null/empty input, a non-array root, or
        /// malformed content (best-effort: as many well-formed leading elements as could be read).
        /// </summary>
        public static List<string> SplitTopLevelArrayElements(string arrayJson)
        {
            var elements = new List<string>();
            if (string.IsNullOrEmpty(arrayJson)) return elements;

            int i = SkipWhitespace(arrayJson, 0);
            if (i >= arrayJson.Length || arrayJson[i] != '[') return elements;
            i = SkipWhitespace(arrayJson, i + 1);

            while (i < arrayJson.Length && arrayJson[i] != ']')
            {
                int vEnd = SkipValue(arrayJson, i);
                if (vEnd < 0) break; // unterminated element — stop with what we have

                elements.Add(arrayJson.Substring(i, vEnd - i).Trim());

                i = SkipWhitespace(arrayJson, vEnd);
                if (i < arrayJson.Length && arrayJson[i] == ',')
                    i = SkipWhitespace(arrayJson, i + 1);
                else
                    break; // ']' ends the array; anything else is malformed
            }
            return elements;
        }

        /// <summary>
        /// Parses a standalone JSON string token (e.g. an element returned by
        /// SplitTopLevelArrayElements) into its unescaped value.
        /// </summary>
        public static bool TryParseStringElement(string token, out string value)
        {
            value = null;
            if (string.IsNullOrEmpty(token)) return false;
            int i = SkipWhitespace(token, 0);
            if (i >= token.Length || token[i] != '"') return false;
            return TryReadStringToken(token, i, out _, out value);
        }

        public static bool TryGetString(string json, string key, out string value)
        {
            value = null;
            if (!TryFindTopLevelValue(json, key, out int start, out _)) return false;
            if (json[start] != '"') return false;
            return TryReadStringToken(json, start, out _, out value);
        }

        public static bool TryGetInt(string json, string key, out int value)
        {
            value = 0;
            if (!TryFindTopLevelValue(json, key, out int start, out int end)) return false;
            if (json[start] == '"' || json[start] == '{' || json[start] == '[') return false;
            return int.TryParse(json.Substring(start, end - start), out value);
        }

        public static bool TryGetBool(string json, string key, out bool value)
        {
            value = false;
            if (!TryFindTopLevelValue(json, key, out int start, out int end)) return false;
            string raw = json.Substring(start, end - start);
            if (raw == "true")  { value = true;  return true; }
            if (raw == "false") { value = false; return true; }
            return false;
        }

        public static string EscapeString(string s)
        {
            if (s == null) return "";
            var sb = new StringBuilder(s.Length + 4);
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"':  sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n");  break;
                    case '\r': sb.Append("\\r");  break;
                    case '\t': sb.Append("\\t");  break;
                    case '\b': sb.Append("\\b");  break;
                    case '\f': sb.Append("\\f");  break;
                    default:
                        if (c < 0x20) sb.Append($"\\u{(int)c:x4}");
                        else           sb.Append(c);
                        break;
                }
            }
            return sb.ToString();
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Walks the top-level members of the JSON object in <paramref name="json"/> looking for
        /// <paramref name="key"/>. On success the raw value occupies [valStart, valEnd).
        /// Returns false for malformed JSON, a non-object root, or a missing key.
        /// </summary>
        private static bool TryFindTopLevelValue(string json, string key, out int valStart, out int valEnd)
        {
            valStart = valEnd = -1;
            if (string.IsNullOrEmpty(json)) return false;

            int i = SkipWhitespace(json, 0);
            if (i >= json.Length || json[i] != '{') return false;
            i = SkipWhitespace(json, i + 1);

            while (i < json.Length && json[i] != '}')
            {
                if (json[i] != '"') return false; // malformed: member must start with a string key
                if (!TryReadStringToken(json, i, out int keyEnd, out string memberKey)) return false;

                i = SkipWhitespace(json, keyEnd);
                if (i >= json.Length || json[i] != ':') return false;
                i = SkipWhitespace(json, i + 1);

                int vEnd = SkipValue(json, i);
                if (vEnd < 0) return false;

                if (memberKey == key)
                {
                    valStart = i;
                    valEnd   = vEnd;
                    return true;
                }

                i = SkipWhitespace(json, vEnd);
                if (i < json.Length && json[i] == ',')
                    i = SkipWhitespace(json, i + 1);
                else
                    break; // '}' ends the object; anything else is malformed
            }
            return false;
        }

        private static int SkipWhitespace(string s, int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
            return i;
        }

        /// <summary>
        /// Returns the index just past the JSON value starting at <paramref name="start"/>
        /// (string, object, array, or primitive), or -1 if the value is unterminated.
        /// </summary>
        private static int SkipValue(string s, int start)
        {
            if (start >= s.Length) return -1;
            char c = s[start];

            if (c == '"')
                return TryReadStringToken(s, start, out int end, out _) ? end : -1;

            if (c == '{' || c == '[')
            {
                int depth = 0;
                bool inString = false;
                for (int i = start; i < s.Length; i++)
                {
                    char ch = s[i];
                    if (inString)
                    {
                        if (ch == '\\') { i++; continue; }
                        if (ch == '"')  inString = false;
                        continue;
                    }
                    if (ch == '"') { inString = true; continue; }
                    if (ch == '{' || ch == '[') depth++;
                    else if (ch == '}' || ch == ']')
                    {
                        depth--;
                        if (depth == 0) return i + 1;
                    }
                }
                return -1;
            }

            // Primitive: number, true, false, null — runs until a structural delimiter.
            int k = start;
            while (k < s.Length && s[k] != ',' && s[k] != '}' && s[k] != ']' && !char.IsWhiteSpace(s[k]))
                k++;
            return k > start ? k : -1;
        }

        /// <summary>
        /// Reads the JSON string token starting at <paramref name="start"/> (which must be '"').
        /// <paramref name="end"/> is the index just past the closing quote;
        /// <paramref name="value"/> is the unescaped contents.
        /// </summary>
        private static bool TryReadStringToken(string s, int start, out int end, out string value)
        {
            end = -1;
            value = null;
            if (start >= s.Length || s[start] != '"') return false;

            for (int i = start + 1; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\') { i++; continue; }
                if (c == '"')
                {
                    value = UnescapeString(s.Substring(start + 1, i - start - 1));
                    end   = i + 1;
                    return true;
                }
            }
            return false; // unterminated string
        }

        private static string Quote(string s) => $"\"{s}\"";

        private static void AppendString(StringBuilder sb, string key, string value)
        {
            sb.Append(Quote(key));
            sb.Append(":\"");
            sb.Append(EscapeString(value));
            sb.Append('"');
        }

        private static void AppendInputSchema(StringBuilder sb, InputSchema schema)
        {
            sb.Append('{');
            AppendString(sb, "type", schema.Type ?? "object");

            if (schema.Properties != null && schema.Properties.Count > 0)
            {
                sb.Append(',');
                sb.Append(Quote("properties")); sb.Append(":{");
                bool first = true;
                foreach (var kv in schema.Properties)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    sb.Append(Quote(kv.Key)); sb.Append(":{");
                    AppendString(sb, "type", kv.Value.Type);
                    if (!string.IsNullOrEmpty(kv.Value.Description))
                    {
                        sb.Append(',');
                        AppendString(sb, "description", kv.Value.Description);
                    }
                    if (kv.Value.Enum != null && kv.Value.Enum.Count > 0)
                    {
                        sb.Append(',');
                        sb.Append(Quote("enum")); sb.Append(":[");
                        for (int i = 0; i < kv.Value.Enum.Count; i++)
                        {
                            if (i > 0) sb.Append(',');
                            sb.Append('"'); sb.Append(EscapeString(kv.Value.Enum[i])); sb.Append('"');
                        }
                        sb.Append(']');
                    }
                    sb.Append('}');
                }
                sb.Append('}');
            }

            if (schema.Required != null && schema.Required.Count > 0)
            {
                sb.Append(',');
                sb.Append(Quote("required")); sb.Append(":[");
                for (int i = 0; i < schema.Required.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append('"'); sb.Append(EscapeString(schema.Required[i])); sb.Append('"');
                }
                sb.Append(']');
            }

            sb.Append('}');
        }

        private static string UnescapeString(string s)
        {
            if (s.IndexOf('\\') < 0) return s;
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '\\' && i + 1 < s.Length)
                {
                    i++;
                    switch (s[i])
                    {
                        case '"':  sb.Append('"');  break;
                        case '\\': sb.Append('\\'); break;
                        case 'n':  sb.Append('\n'); break;
                        case 'r':  sb.Append('\r'); break;
                        case 't':  sb.Append('\t'); break;
                        case 'b':  sb.Append('\b'); break;
                        case 'f':  sb.Append('\f'); break;
                        case 'u' when i + 4 < s.Length
                                      && int.TryParse(s.Substring(i + 1, 4),
                                          System.Globalization.NumberStyles.HexNumber, null, out int code):
                            sb.Append((char)code);
                            i += 4;
                            break;
                        // Malformed/short \u — emit literally so nothing is silently swallowed.
                        case 'u': sb.Append('\\').Append('u'); break;
                        default: sb.Append(s[i]); break;
                    }
                }
                else
                {
                    sb.Append(s[i]);
                }
            }
            return sb.ToString();
        }

        #endregion
    }
}
