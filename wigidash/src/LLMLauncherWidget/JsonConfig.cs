using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace LLMLauncherWidget
{
    // Minimal recursive-descent JSON parser + string escaper. No external
    // dependencies; written for C# 5 / .NET Framework 4.7.2 (no dynamic).
    // Parse() returns Dictionary<string, object> for objects, List<object>
    // for arrays, string, double, bool, or null for the corresponding
    // JSON value types. Malformed input throws FormatException.
    public static class JsonConfig
    {
        public static object Parse(string json)
        {
            if (json == null)
                throw new FormatException("Input is null");

            int pos = 0;
            object result = ParseValue(json, ref pos);
            SkipWhitespace(json, ref pos);
            if (pos != json.Length)
                throw new FormatException("Unexpected trailing content at position " + pos);
            return result;
        }

        private static object ParseValue(string s, ref int pos)
        {
            SkipWhitespace(s, ref pos);
            if (pos >= s.Length)
                throw new FormatException("Unexpected end of input");

            char c = s[pos];
            switch (c)
            {
                case '{': return ParseObject(s, ref pos);
                case '[': return ParseArray(s, ref pos);
                case '"': return ParseString(s, ref pos);
                case 't':
                case 'f': return ParseBool(s, ref pos);
                case 'n': return ParseNull(s, ref pos);
                default:
                    if (c == '-' || (c >= '0' && c <= '9'))
                        return ParseNumber(s, ref pos);
                    throw new FormatException("Unexpected character '" + c + "' at position " + pos);
            }
        }

        private static Dictionary<string, object> ParseObject(string s, ref int pos)
        {
            Dictionary<string, object> obj = new Dictionary<string, object>();
            Expect(s, ref pos, '{');
            SkipWhitespace(s, ref pos);
            if (Peek(s, pos) == '}')
            {
                pos++;
                return obj;
            }

            while (true)
            {
                SkipWhitespace(s, ref pos);
                if (Peek(s, pos) != '"')
                    throw new FormatException("Expected string key at position " + pos);
                string key = ParseString(s, ref pos);
                SkipWhitespace(s, ref pos);
                Expect(s, ref pos, ':');
                object value = ParseValue(s, ref pos);
                obj[key] = value;
                SkipWhitespace(s, ref pos);
                char next = Peek(s, pos);
                if (next == ',')
                {
                    pos++;
                    continue;
                }
                if (next == '}')
                {
                    pos++;
                    break;
                }
                throw new FormatException("Expected ',' or '}' at position " + pos);
            }
            return obj;
        }

        private static List<object> ParseArray(string s, ref int pos)
        {
            List<object> arr = new List<object>();
            Expect(s, ref pos, '[');
            SkipWhitespace(s, ref pos);
            if (Peek(s, pos) == ']')
            {
                pos++;
                return arr;
            }

            while (true)
            {
                object value = ParseValue(s, ref pos);
                arr.Add(value);
                SkipWhitespace(s, ref pos);
                char next = Peek(s, pos);
                if (next == ',')
                {
                    pos++;
                    continue;
                }
                if (next == ']')
                {
                    pos++;
                    break;
                }
                throw new FormatException("Expected ',' or ']' at position " + pos);
            }
            return arr;
        }

        private static string ParseString(string s, ref int pos)
        {
            Expect(s, ref pos, '"');
            StringBuilder sb = new StringBuilder();
            while (true)
            {
                if (pos >= s.Length)
                    throw new FormatException("Unterminated string");
                char c = s[pos++];
                if (c == '"')
                    break;
                if (c == '\\')
                {
                    if (pos >= s.Length)
                        throw new FormatException("Unterminated escape sequence");
                    char esc = s[pos++];
                    switch (esc)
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
                            if (pos + 4 > s.Length)
                                throw new FormatException("Invalid \\u escape");
                            string hex = s.Substring(pos, 4);
                            int code;
                            if (!int.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out code))
                                throw new FormatException("Invalid \\u escape: " + hex);
                            sb.Append((char)code);
                            pos += 4;
                            break;
                        default:
                            throw new FormatException("Invalid escape character '\\" + esc + "'");
                    }
                }
                else if (c < 0x20)
                {
                    throw new FormatException("Invalid control character in string");
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        private static double ParseNumber(string s, ref int pos)
        {
            int start = pos;
            if (Peek(s, pos) == '-') pos++;
            if (pos >= s.Length || s[pos] < '0' || s[pos] > '9')
                throw new FormatException("Invalid number at position " + start);
            while (pos < s.Length && s[pos] >= '0' && s[pos] <= '9') pos++;
            if (Peek(s, pos) == '.')
            {
                pos++;
                if (pos >= s.Length || s[pos] < '0' || s[pos] > '9')
                    throw new FormatException("Invalid number at position " + start);
                while (pos < s.Length && s[pos] >= '0' && s[pos] <= '9') pos++;
            }
            char e = Peek(s, pos);
            if (e == 'e' || e == 'E')
            {
                pos++;
                char sign = Peek(s, pos);
                if (sign == '+' || sign == '-') pos++;
                if (pos >= s.Length || s[pos] < '0' || s[pos] > '9')
                    throw new FormatException("Invalid number at position " + start);
                while (pos < s.Length && s[pos] >= '0' && s[pos] <= '9') pos++;
            }

            string numStr = s.Substring(start, pos - start);
            double result;
            if (!double.TryParse(numStr, NumberStyles.Float, CultureInfo.InvariantCulture, out result))
                throw new FormatException("Invalid number: " + numStr);
            return result;
        }

        private static bool ParseBool(string s, ref int pos)
        {
            if (MatchLiteral(s, pos, "true")) { pos += 4; return true; }
            if (MatchLiteral(s, pos, "false")) { pos += 5; return false; }
            throw new FormatException("Invalid literal at position " + pos);
        }

        private static object ParseNull(string s, ref int pos)
        {
            if (MatchLiteral(s, pos, "null")) { pos += 4; return null; }
            throw new FormatException("Invalid literal at position " + pos);
        }

        private static bool MatchLiteral(string s, int pos, string literal)
        {
            if (pos + literal.Length > s.Length)
                return false;
            return string.CompareOrdinal(s, pos, literal, 0, literal.Length) == 0;
        }

        private static char Peek(string s, int pos)
        {
            return pos < s.Length ? s[pos] : '\0';
        }

        private static void Expect(string s, ref int pos, char expected)
        {
            SkipWhitespace(s, ref pos);
            if (pos >= s.Length || s[pos] != expected)
                throw new FormatException("Expected '" + expected + "' at position " + pos);
            pos++;
        }

        private static void SkipWhitespace(string s, ref int pos)
        {
            while (pos < s.Length)
            {
                char c = s[pos];
                if (c == ' ' || c == '\t' || c == '\r' || c == '\n')
                    pos++;
                else
                    break;
            }
        }

        // Escapes a string for embedding as a JSON string literal (caller supplies the
        // surrounding quotes).
        public static string EscapeString(string s)
        {
            if (string.IsNullOrEmpty(s))
                return "";

            StringBuilder sb = new StringBuilder(s.Length);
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
            return sb.ToString();
        }
    }
}
