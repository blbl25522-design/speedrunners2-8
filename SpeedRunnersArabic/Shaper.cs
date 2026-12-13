using System;
using System.Collections.Generic;
using System.Text;

namespace SpeedRunnersArabic
{
    /// <summary>Joins Arabic letters into their contextual presentation forms and turns logical text into visual order.</summary>
    internal static class Shaper
    {
        // isolated, final, initial, medial (0 = form does not exist)
        private static readonly Dictionary<char, ushort[]> forms = new Dictionary<char, ushort[]>();

        static Shaper()
        {
            Add('ء', 0xFE80, 0, 0, 0);
            Add('آ', 0xFE81, 0xFE82, 0, 0);
            Add('أ', 0xFE83, 0xFE84, 0, 0);
            Add('ؤ', 0xFE85, 0xFE86, 0, 0);
            Add('إ', 0xFE87, 0xFE88, 0, 0);
            Add('ئ', 0xFE89, 0xFE8A, 0xFE8B, 0xFE8C);
            Add('ا', 0xFE8D, 0xFE8E, 0, 0);
            Add('ب', 0xFE8F, 0xFE90, 0xFE91, 0xFE92);
            Add('ة', 0xFE93, 0xFE94, 0, 0);
            Add('ت', 0xFE95, 0xFE96, 0xFE97, 0xFE98);
            Add('ث', 0xFE99, 0xFE9A, 0xFE9B, 0xFE9C);
            Add('ج', 0xFE9D, 0xFE9E, 0xFE9F, 0xFEA0);
            Add('ح', 0xFEA1, 0xFEA2, 0xFEA3, 0xFEA4);
            Add('خ', 0xFEA5, 0xFEA6, 0xFEA7, 0xFEA8);
            Add('د', 0xFEA9, 0xFEAA, 0, 0);
            Add('ذ', 0xFEAB, 0xFEAC, 0, 0);
            Add('ر', 0xFEAD, 0xFEAE, 0, 0);
            Add('ز', 0xFEAF, 0xFEB0, 0, 0);
            Add('س', 0xFEB1, 0xFEB2, 0xFEB3, 0xFEB4);
            Add('ش', 0xFEB5, 0xFEB6, 0xFEB7, 0xFEB8);
            Add('ص', 0xFEB9, 0xFEBA, 0xFEBB, 0xFEBC);
            Add('ض', 0xFEBD, 0xFEBE, 0xFEBF, 0xFEC0);
            Add('ط', 0xFEC1, 0xFEC2, 0xFEC3, 0xFEC4);
            Add('ظ', 0xFEC5, 0xFEC6, 0xFEC7, 0xFEC8);
            Add('ع', 0xFEC9, 0xFECA, 0xFECB, 0xFECC);
            Add('غ', 0xFECD, 0xFECE, 0xFECF, 0xFED0);
            Add('ف', 0xFED1, 0xFED2, 0xFED3, 0xFED4);
            Add('ق', 0xFED5, 0xFED6, 0xFED7, 0xFED8);
            Add('ك', 0xFED9, 0xFEDA, 0xFEDB, 0xFEDC);
            Add('ل', 0xFEDD, 0xFEDE, 0xFEDF, 0xFEE0);
            Add('م', 0xFEE1, 0xFEE2, 0xFEE3, 0xFEE4);
            Add('ن', 0xFEE5, 0xFEE6, 0xFEE7, 0xFEE8);
            Add('ه', 0xFEE9, 0xFEEA, 0xFEEB, 0xFEEC);
            Add('و', 0xFEED, 0xFEEE, 0, 0);
            Add('ى', 0xFEEF, 0xFEF0, 0, 0);
            Add('ي', 0xFEF1, 0xFEF2, 0xFEF3, 0xFEF4);
        }

        private static void Add(char c, int a, int b, int d, int e)
        {
            forms[c] = new ushort[] { (ushort)a, (ushort)b, (ushort)d, (ushort)e };
        }

        private static bool IsMark(char c) { return (c >= 'ً' && c <= 'ٟ') || c == 'ٰ'; }
        private static bool IsLetter(char c) { return forms.ContainsKey(c) || c == 'ـ'; }

        private static bool JoinsNext(char c)
        {
            return c == 'ـ' || (forms.TryGetValue(c, out var f) && f[2] != 0);
        }

        private static bool JoinsPrev(char c)
        {
            return c == 'ـ' || (forms.TryGetValue(c, out var f) && f[1] != 0);
        }

        internal static bool HasArabicLetters(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s) if (c >= 'ء' && c <= 'ي') return true;
            return false;
        }

        internal static bool HasVisual(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s) if (c >= 'ﭐ' && c <= 'ﻼ') return true;
            return false;
        }

        /// <summary>Logical Arabic -> contextual forms, still in logical order.</summary>
        internal static string Shape(string s)
        {
            var src = new StringBuilder(s.Length);
            foreach (var c in s)
            {
                if (IsMark(c) || c == '‏' || c == '‎') continue;
                src.Append(c);
            }
            s = src.ToString();
            var sb = new StringBuilder(s.Length);
            int i = 0;
            while (i < s.Length)
            {
                char c = s[i];
                if (!IsLetter(c)) { sb.Append(c); i++; continue; }
                char prev = i > 0 && IsLetter(s[i - 1]) ? s[i - 1] : '\0';
                char next = i + 1 < s.Length && IsLetter(s[i + 1]) ? s[i + 1] : '\0';
                bool joinPrev = prev != '\0' && JoinsNext(prev);
                if (c == 'ل' && next != '\0' && "آأإا".IndexOf(next) >= 0)
                {
                    int lig = next == 'آ' ? 0xFEF5 : next == 'أ' ? 0xFEF7 : next == 'إ' ? 0xFEF9 : 0xFEFB;
                    sb.Append((char)(lig + (joinPrev ? 1 : 0)));
                    i += 2;
                    continue;
                }
                if (c == 'ـ') { sb.Append(c); i++; continue; }
                var f = forms[c];
                bool joinNext = next != '\0' && JoinsPrev(next) && f[2] != 0;
                ushort g = joinPrev && joinNext ? f[3] : joinPrev ? f[1] : joinNext ? f[2] : f[0];
                if (joinPrev && !joinNext && f[1] == 0) g = f[0];
                sb.Append((char)(g != 0 ? g : f[0]));
                i++;
            }
            return sb.ToString();
        }

        private static bool Strong(char c) { return c < 0x0600 && char.IsLetterOrDigit(c); }
        private static bool Weak(char c) { return "+-%.,:/#×x'_".IndexOf(c) >= 0; }

        /// <summary>One shaped line (logical order) -> visual order: reverse, keeping Latin/digit runs readable and mirroring brackets.</summary>
        internal static string Visual(string line)
        {
            var chars = line.ToCharArray();
            // pre-reverse LTR runs so they read correctly after the whole line is reversed
            int i = 0;
            while (i < chars.Length)
            {
                if (!(Strong(chars[i]) || (Weak(chars[i]) && i + 1 < chars.Length && Strong(chars[i + 1])))) { i++; continue; }
                int start = i, end = i, j = i;
                while (j < chars.Length)
                {
                    char c = chars[j];
                    if (Strong(c)) { end = j; j++; continue; }
                    if (Weak(c) || c == ' ' || c == '(' || c == ')')
                    {
                        int k = j;
                        while (k < chars.Length && (Weak(chars[k]) || chars[k] == ' ' || chars[k] == '(' || chars[k] == ')')) k++;
                        if (k < chars.Length && Strong(chars[k])) { j = k; continue; }
                        int t = j;
                        while (t < chars.Length && (chars[t] == '%' || chars[t] == ')')) t++;
                        end = t - 1;
                        break;
                    }
                    break;
                }
                Array.Reverse(chars, start, end - start + 1);
                // brackets inside an LTR run are not mirrored: swap them now so the global mirror below cancels out
                for (int k = start; k <= end; k++)
                {
                    if (chars[k] == '(') chars[k] = ')'; else if (chars[k] == ')') chars[k] = '(';
                }
                i = end + 1;
            }
            for (int k = 0; k < chars.Length; k++)
            {
                char c = chars[k];
                if (c == '(') chars[k] = ')'; else if (c == ')') chars[k] = '(';
                else if (c == '[') chars[k] = ']'; else if (c == ']') chars[k] = '[';
            }
            Array.Reverse(chars);
            return new string(chars);
        }
    }
}
