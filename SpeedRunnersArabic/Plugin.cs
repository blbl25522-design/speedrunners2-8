using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace SpeedRunnersArabic
{
    // Arabic menus: the English string tables get Arabic values, TextMeshPro gets an Arabic fallback font,
    // and every text set on a TMP_Text is shaped (joined letters) and put in visual right-to-left order.
    [BepInPlugin(Guid, "SpeedRunnersArabic", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "sr8.arabic";
        public const string Version = "1.0.0";
        internal static ManualLogSource L;
        internal static ConfigEntry<bool> ForceArabic;
        internal static ConfigEntry<bool> FirstRunDone;
        internal static string Dir;

        void Awake()
        {
            L = Logger;
            Dir = Path.GetDirectoryName(typeof(Plugin).Assembly.Location);
            ForceArabic = Config.Bind("General", "SwitchToArabicOnStart", true, "Select English (which this mod replaces with Arabic) the first time the game starts with the mod.");
            FirstRunDone = Config.Bind("Internal", "FirstRunDone", false, "Set after the language was switched once.");
            Arabic.LoadTable();
            new Harmony(Guid).PatchAll(typeof(Patches));
            L.LogInfo("SpeedRunnersArabic " + Version + " loaded, " + Arabic.Table.Count + " strings");
        }
    }

    internal static class Arabic
    {
        internal const string ArabicLocale = "en";
        internal static Dictionary<string, string> Table = new Dictionary<string, string>();
        // hard-coded English UI strings (not in a string table) -> Arabic
        internal static Dictionary<string, string> Literal = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        static readonly HashSet<StringTable> patchedTables = new HashSet<StringTable>();
        static readonly HashSet<TMP_FontAsset> fontsWithFallback = new HashSet<TMP_FontAsset>();
        static TMP_FontAsset arFont;
        static bool fontFailed;
        internal static bool Busy;

        internal static void LoadTable()
        {
            var lines = new List<string>();
            var res = typeof(Arabic).Assembly.GetManifestResourceStream("ar.tsv");
            if (res != null) using (var r = new StreamReader(res, Encoding.UTF8)) lines.AddRange(r.ReadToEnd().Split('\n'));
            var user = Path.Combine(Plugin.Dir, "ar.tsv");
            if (File.Exists(user)) lines.AddRange(File.ReadAllLines(user, Encoding.UTF8)); // user edits override
            foreach (var raw in lines)
            {
                var line = raw.TrimEnd('\r').TrimStart('\uFEFF');
                if (line.Length == 0 || line[0] == '#') continue;
                int tab = line.IndexOf('\t');
                if (tab <= 0) continue;
                var k = line.Substring(0, tab);
                var v = line.Substring(tab + 1).Replace("\\n", "\n");
                if (v.Trim().Length == 0) continue;
                if (k.StartsWith("=")) Literal[k.Substring(1)] = v; else Table[k] = v;
            }
        }

        // ---------------- font ----------------
        internal static TMP_FontAsset ArFont
        {
            get
            {
                if (arFont != null || fontFailed) return arFont;
                var path = Path.Combine(Plugin.Dir, "NotoSansArabic-Bold.ttf");
                if (!File.Exists(path)) path = @"C:\Windows\Fonts\tahomabd.ttf";
                try { arFont = FromFile(path) ?? FromOs(); }
                catch (Exception e) { Plugin.L.LogWarning("Arabic font: " + e); }
                if (arFont == null) { fontFailed = true; Plugin.L.LogError("could not create the Arabic font"); return null; }
                arFont.name = "SpeedRunnersArabic SDF";
                UnityEngine.Object.DontDestroyOnLoad(arFont);
                try
                {
                    var g = TMP_Settings.fallbackFontAssets;
                    if (g != null && !g.Contains(arFont)) g.Add(arFont);
                }
                catch (Exception e) { Plugin.L.LogWarning("global fallback: " + e.Message); }
                Plugin.L.LogInfo("Arabic font ready");
                return arFont;
            }
        }

        // TMP_FontAsset.CreateFontAsset(string path, int face, int size, int padding, GlyphRenderMode, int w, int h, AtlasPopulationMode, bool multiAtlas)
        static TMP_FontAsset FromFile(string path)
        {
            foreach (var m in typeof(TMP_FontAsset).GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
            {
                if (m.Name != "CreateFontAsset") continue;
                var ps = m.GetParameters();
                if (ps.Length != 9 || ps[0].ParameterType != typeof(string)) continue;
                var args = new object[] { path, 0, 90, 9, Enum.Parse(ps[4].ParameterType, "SDFAA"), 1024, 1024, Enum.Parse(ps[7].ParameterType, "Dynamic"), true };
                var f = m.Invoke(null, args) as TMP_FontAsset;
                if (f != null) { Plugin.L.LogInfo("Arabic font from " + path); return f; }
            }
            return null;
        }

        static TMP_FontAsset FromOs()
        {
            var font = Font.CreateDynamicFontFromOSFont(new[] { "Tahoma", "Arial", "Segoe UI" }, 90);
            if (font == null) return null;
            Plugin.L.LogInfo("Arabic font from OS font " + font.name);
            return TMP_FontAsset.CreateFontAsset(font);
        }

        internal static void EnsureFallback(TMP_FontAsset f)
        {
            if (f == null || ArFont == null || f == arFont) return;
            if (!fontsWithFallback.Add(f)) return;
            var list = f.fallbackFontAssetTable;
            if (list == null) { list = new List<TMP_FontAsset>(); f.fallbackFontAssetTable = list; }
            if (!list.Contains(arFont)) list.Insert(0, arFont);
        }

        // ---------------- string tables ----------------
        internal static void PatchTables()
        {
            if (Plugin.ForceArabic.Value && !Plugin.FirstRunDone.Value)
            {
                try
                {
                    var sel = LocalizationSettings.SelectedLocale;
                    if (sel != null)
                    {
                        if (sel.Identifier.Code != ArabicLocale)
                            foreach (var loc in LocalizationSettings.AvailableLocales.Locales)
                                if (loc.Identifier.Code == ArabicLocale) { LocalizationSettings.SelectedLocale = loc; break; }
                        Plugin.FirstRunDone.Value = true;
                    }
                }
                catch { }
            }
            bool changed = false;
            foreach (var t in Resources.FindObjectsOfTypeAll<StringTable>())
            {
                if (t == null || t.LocaleIdentifier.Code != ArabicLocale || patchedTables.Contains(t)) continue;
                int n = 0;
                foreach (var e in t.SharedData.Entries)
                {
                    string v;
                    if (!Table.TryGetValue(t.TableCollectionName + "/" + e.Key, out v) && !Table.TryGetValue(e.Key, out v)) continue;
                    var te = t.GetEntry(e.Id);
                    if (te == null) continue;
                    te.Value = v;
                    n++;
                }
                patchedTables.Add(t);
                if (n == 0) continue;
                changed = true;
                Plugin.L.LogInfo("patched string table " + t.TableCollectionName + " (" + n + " entries)");
            }
            if (changed) RefreshTexts();
        }

        static void RefreshTexts()
        {
            foreach (var ev in Resources.FindObjectsOfTypeAll<LocalizeStringEvent>())
            {
                if (ev == null || !ev.gameObject.scene.IsValid()) continue;
                try { if (ev.isActiveAndEnabled) ev.RefreshString(); } catch { }
            }
        }

        // ---------------- text transform ----------------
        class State { public string Src; public string Out; public float Width; }
        static readonly Dictionary<TMP_Text, State> states = new Dictionary<TMP_Text, State>();
        static readonly Dictionary<string, string> outToSrc = new Dictionary<string, string>();
        static readonly Regex Tags = new Regex("<[^>]*>", RegexOptions.Compiled);

        static string Translit(string v)
        {
            if (string.IsNullOrEmpty(v)) return v;
            var s = v.Trim();
            if (s.Length == 0 || s.Length > 80) return v;
            string a;
            if (Literal.TryGetValue(s, out a)) return a;
            return v;
        }

        internal static string OnSet(TMP_Text t, string value)
        {
            if (value == null) return value;
            State st;
            states.TryGetValue(t, out st);
            if (st != null && value == st.Out) return value;
            string src;
            if (Shaper.HasVisual(value) && outToSrc.TryGetValue(value, out src)) value = src;
            value = Translit(value);
            if (!Shaper.HasArabicLetters(value))
            {
                if (st != null) states.Remove(t);
                return value;
            }
            EnsureFallback(t.font);
            if (st == null) { st = new State(); states[t] = st; }
            st.Src = value;
            st.Width = WrapWidth(t);
            st.Out = Layout(t, value, st.Width);
            if (outToSrc.Count > 5000) outToSrc.Clear();
            outToSrc[st.Out] = value;
            return st.Out;
        }

        static float WrapWidth(TMP_Text t)
        {
            if (!t.enableWordWrapping) return 0f;
            var w = t.rectTransform.rect.width;
            var m = t.margin;
            w -= m.x + m.z;
            return w > 4f ? w : 0f;
        }

        static float Measure(TMP_Text t, string s)
        {
            return t.GetPreferredValues(s, 99999f, 99999f).x;
        }

        // keep rich-text tags that only style the whole string (colour/size/font) and drop the rest
        internal static string Layout(TMP_Text t, string logical, float width)
        {
            string s = Tags.Replace(logical, "");
            s = Shaper.Shape(s);
            var paras = s.Split('\n');
            var lines = new List<string>();
            bool wrap = width > 1f;
            float limit = width * 0.94f;
            Busy = true;
            try
            {
                foreach (var p in paras)
                {
                    if (!wrap || p.IndexOf(' ') < 0 || Measure(t, p) <= limit) { lines.Add(p); continue; }
                    var words = p.Split(' ');
                    var cur = new StringBuilder();
                    foreach (var w in words)
                    {
                        string trial = cur.Length == 0 ? w : cur + " " + w;
                        if (cur.Length > 0 && Measure(t, trial) > limit)
                        {
                            lines.Add(cur.ToString());
                            cur.Length = 0;
                            cur.Append(w);
                        }
                        else { cur.Length = 0; cur.Append(trial); }
                    }
                    if (cur.Length > 0) lines.Add(cur.ToString());
                }
            }
            finally { Busy = false; }
            var sb = new StringBuilder();
            for (int i = 0; i < lines.Count; i++)
            {
                if (i > 0) sb.Append('\n');
                sb.Append(Shaper.Visual(lines[i]));
            }
            return sb.ToString();
        }

        static readonly List<TMP_Text> tmp = new List<TMP_Text>();

        // Re-layout texts whose width changed, and catch texts set before the hook could see them.
        internal static void Scan()
        {
            tmp.Clear();
            tmp.AddRange(Resources.FindObjectsOfTypeAll<TMP_Text>());
            foreach (var t in tmp)
            {
                if (t == null || !t.isActiveAndEnabled) continue;
                string cur = t.text;
                State st;
                states.TryGetValue(t, out st);
                if (st != null && cur == st.Out)
                {
                    float w = WrapWidth(t);
                    if (Mathf.Abs(w - st.Width) > 1f)
                    {
                        st.Width = w;
                        st.Out = Layout(t, st.Src, w);
                        outToSrc[st.Out] = st.Src;
                        Busy = true;
                        try { t.text = st.Out; } finally { Busy = false; }
                    }
                }
                else if (!string.IsNullOrEmpty(cur) && (Shaper.HasArabicLetters(cur) || Translit(cur) != cur))
                {
                    t.text = cur; // through the setter patch
                }
            }
            if (states.Count > 4000)
            {
                var dead = new List<TMP_Text>();
                foreach (var k in states.Keys) if (k == null) dead.Add(k);
                foreach (var k in dead) states.Remove(k);
            }
        }

        static float nextTables, nextScan;

        // driven from a frequently-updated game component (mod MonoBehaviours are not reliable in this build)
        internal static void Tick()
        {
            float now = Time.unscaledTime;
            try
            {
                if (now >= nextTables) { nextTables = now + 1f; PatchTables(); }
                if (now >= nextScan) { nextScan = now + 0.5f; Scan(); }
            }
            catch (Exception e) { Plugin.L.LogWarning("arabic tick: " + e.Message); }
        }
    }

    internal static class Patches
    {
        [HarmonyPatch(typeof(StellarInputSystem), "Update")]
        [HarmonyPostfix]
        static void Tick() { Arabic.Tick(); }

        [HarmonyPatch(typeof(TMP_Text), nameof(TMP_Text.text), MethodType.Setter)]
        [HarmonyPrefix]
        static void SetTextProp(TMP_Text __instance, ref string value)
        {
            if (Arabic.Busy) return;
            try { value = Arabic.OnSet(__instance, value); }
            catch (Exception e) { Plugin.L.LogWarning("arabic set_text: " + e.Message); }
        }

        [HarmonyPatch(typeof(TMP_Text), nameof(TMP_Text.SetText), new[] { typeof(string) })]
        [HarmonyPrefix]
        static void SetText1(TMP_Text __instance, ref string sourceText)
        {
            if (Arabic.Busy) return;
            try { sourceText = Arabic.OnSet(__instance, sourceText); }
            catch (Exception e) { Plugin.L.LogWarning("arabic SetText: " + e.Message); }
        }

        [HarmonyPatch(typeof(TMP_Text), nameof(TMP_Text.SetText), new[] { typeof(string), typeof(bool) })]
        [HarmonyPrefix]
        static void SetText2(TMP_Text __instance, ref string sourceText)
        {
            if (Arabic.Busy) return;
            try { sourceText = Arabic.OnSet(__instance, sourceText); }
            catch (Exception e) { Plugin.L.LogWarning("arabic SetText: " + e.Message); }
        }
    }
}
