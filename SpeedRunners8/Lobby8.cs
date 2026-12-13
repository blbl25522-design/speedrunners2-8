using System;
using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SpeedRunners8
{
    // Local Versus character select: clone the 4th slot (panel, name bar, bullets, name, 3D lane, spot, highlight)
    // up to 8 slots and lay them out as 8 narrower columns.
    public static class Lobby8
    {
        // canvas-space (3840 wide) layout of the 8 columns
        const float Span = 3460f, Gap = 20f, VanillaPanelW = 668f;
        public static float ColW => (Span - Gap * 7) / 8f;           // 415
        public static float Pitch => ColW + Gap;                        // 435
        public static float PanelScale => ColW / VanillaPanelW;         // ~0.62
        public static float ColCenter(int j) => -Span / 2f + ColW / 2f + j * Pitch;

        // 5..8 extend the game's orange / blue / pink / yellow
        public static readonly Color[] ExtraColors =
        {
            new Color(0.35f, 0.80f, 0.36f), // green
            new Color(0.60f, 0.40f, 0.95f), // purple
            new Color(0.92f, 0.22f, 0.24f), // red
            new Color(0.15f, 0.80f, 0.78f), // teal
        };

        // panel-bottom highlight refs (ready state) -> the slot's name bar, which no longer sits under the shrunk panel
        public static readonly Dictionary<RectTransform, RectTransform> RefToBar = new Dictionary<RectTransform, RectTransform>();
        static readonly Dictionary<Transform, float> origY = new Dictionary<Transform, float>();

        public static readonly HashSet<CharacterSelectCharacterSpawner> SmallSpawners = new HashSet<CharacterSelectCharacterSpawner>();
        public const float RunnerScale = 0.72f;

        static T Remap<T>(T c, Transform oRoot, Transform cRoot) where T : Component
        {
            if (c == null) return null;
            var t = RemapT(c.transform, oRoot, cRoot);
            return t ? t.GetComponent<T>() : null;
        }

        static GameObject RemapGo(GameObject g, Transform oRoot, Transform cRoot)
        {
            if (g == null) return null;
            var t = RemapT(g.transform, oRoot, cRoot);
            return t ? t.gameObject : null;
        }

        static Transform RemapT(Transform t, Transform oRoot, Transform cRoot)
        {
            if (t == oRoot) return cRoot;
            var path = new List<string>();
            for (var x = t; x != null && x != oRoot; x = x.parent) path.Insert(0, x.name);
            if (t.root == oRoot.root && IsUnder(t, oRoot)) return cRoot.Find(string.Join("/", path.ToArray()));
            return null;
        }

        static bool IsUnder(Transform t, Transform root)
        {
            for (var x = t; x != null; x = x.parent) if (x == root) return true;
            return false;
        }

        static GameObject Clone(GameObject g, string name)
        {
            var c = Object.Instantiate(g, g.transform.parent);
            c.name = name;
            c.transform.SetSiblingIndex(g.transform.GetSiblingIndex() + 1);
            return c;
        }

        public static void Expand(CharactersSelectorsManager mgr, CharacterSelectBase cs)
        {
            if (mgr.Selectors.Count >= Plugin.MaxPlayers || mgr.Selectors.Count < 4) return;
            var src = mgr.Selectors[3];
            var panelRoot = mgr.transform.parent;
            var highlights = cs.PlayerHighlights;
            var srcHi = highlights.Highlights[highlights.Highlights.Count - 1];
            var nameBarSrc = src.PlayerNameText.transform.parent;           // PlayerName4
            var srcDel = mgr.DeletePlayerSelectors[mgr.DeletePlayerSelectors.Count - 1];
            var srcDelRef = srcDel.PanelHighlightRef;

            GameObject lastPanel = src.Panel.gameObject, lastBar = nameBarSrc.gameObject, lastBul = src.Indicators.gameObject,
                lastName = src.SelectedCharacterName.gameObject, lastLane = src.WorldBackground.gameObject, lastSpot = src.CharacterSpawner.gameObject,
                lastSel = src.gameObject, lastHi = srcHi.gameObject, lastDelRef = srcDelRef.gameObject;

            for (int k = mgr.Selectors.Count; k < Plugin.MaxPlayers; k++)
            {
                int n = k + 1;
                var panel = Clone(lastPanel, "CharacterPanel" + n); lastPanel = panel;
                var bar = Clone(lastBar, "PlayerName" + n); lastBar = bar;
                var bul = Clone(lastBul, "CostumeBullets (" + k + ")"); lastBul = bul;
                var cname = Clone(lastName, "SelectedCharacterName (" + k + ")"); lastName = cname;
                var lane = Clone(lastLane, "CharacterWorldBackground" + n); lastLane = lane;
                var spot = Clone(lastSpot, "CharacterSelectSpot" + n); lastSpot = spot;
                var selGo = Clone(lastSel, "CharacterSelector" + n); lastSel = selGo;
                var sel = selGo.GetComponent<CharacterSelector>();

                sel.SelectorNumber = k;
                sel.Panel = panel.GetComponent<CharacterSelectPanel>();
                sel.PlayerNameText = Remap(src.PlayerNameText, nameBarSrc, bar.transform);
                sel.PlayerMarker = Remap(src.PlayerMarker, nameBarSrc, bar.transform);
                sel.CPUMarker = Remap(src.CPUMarker, nameBarSrc, bar.transform);
                sel.PlayerNameBackground = RemapGo(src.PlayerNameBackground, nameBarSrc, bar.transform);
                sel.PlayerNameBackgroundDisabled = RemapGo(src.PlayerNameBackgroundDisabled, nameBarSrc, bar.transform);
                sel.CharacterSpawner = spot.GetComponent<CharacterSelectCharacterSpawner>();
                sel.WorldBackground = lane.GetComponent<CharacterSelectWorldBackground>();
                sel.CostumeSelector = lane.GetComponent<CharacterSelectCostumeSelector>();
                if (sel.CostumeSelector != null && src.CostumeSelector != null)
                    sel.CostumeSelector.CostumeChangeVFX = RemapGo(src.CostumeSelector.CostumeChangeVFX, src.CharacterSpawner.transform, spot.transform);
                sel.Indicators = bul.transform;
                sel.SkinIndicators = new List<GameObject>();
                foreach (var g in src.SkinIndicators) sel.SkinIndicators.Add(RemapGo(g, src.Indicators, bul.transform));
                sel.SelectedCharacterName = cname.GetComponent<TMP_Text>();
                mgr.Selectors.Add(sel);

                // player colour highlight
                var hiGo = Clone(lastHi, "PlayerSelectorHighlight" + n); lastHi = hiGo;
                var hi = hiGo.GetComponent<MenuPlayerHighlight>();
                hi.Color = ExtraColors[(k - 4) % ExtraColors.Length];
                if (hi.ColoredHighlightElements != null)
                    foreach (var img in hi.ColoredHighlightElements) if (img) img.color = hi.Color;
                highlights.Highlights.Add(hi);
                if (sel.PlayerMarker) { sel.PlayerMarker.sprite = WhiteSprite.Get(sel.PlayerMarker.sprite); sel.PlayerMarker.color = hi.Color; }

                // delete selector for this new slot (slot index k -> delete number Count+k-1)
                var dref = Clone(lastDelRef, "DeleteHighlightRef" + k); lastDelRef = dref;
                var delGo = Clone(srcDel.gameObject, "CharacterSelector" + n + " (1)");
                var del = delGo.GetComponent<CharacterSelector>();
                CopyDisplayRefs(sel, del);
                del.PanelHighlightRef = dref.GetComponent<RectTransform>();
                mgr.DeletePlayerSelectors.Add(del);
            }

            // delete selectors are numbered Selectors.Count + i and point at slot i+1
            for (int i = 0; i < mgr.DeletePlayerSelectors.Count; i++)
                mgr.DeletePlayerSelectors[i].SelectorNumber = mgr.Selectors.Count + i;

            Layout(mgr, cs);
            Plugin.Log.LogInfo("Lobby8: " + mgr.Selectors.Count + " slots, " + mgr.DeletePlayerSelectors.Count + " delete slots, " + highlights.Highlights.Count + " highlights");
        }

        // an element that sat over the panel keeps its place relative to the panel after the panel row is scaled from its top
        static void ShrinkTowardTop(Transform t, float topW, float sc)
        {
            float y0;
            if (!origY.TryGetValue(t, out y0)) { y0 = t.position.y; origY[t] = y0; }
            var p = t.position;
            t.position = new Vector3(p.x, topW - (topW - y0) * sc, p.z);
        }

        static void CopyDisplayRefs(CharacterSelector from, CharacterSelector to)
        {
            to.Panel = from.Panel;
            to.PlayerNameText = from.PlayerNameText;
            to.PlayerMarker = from.PlayerMarker;
            to.CPUMarker = from.CPUMarker;
            to.PlayerNameBackground = from.PlayerNameBackground;
            to.PlayerNameBackgroundDisabled = from.PlayerNameBackgroundDisabled;
            to.SkinIndicators = from.SkinIndicators;
            to.Indicators = from.Indicators;
            to.SelectedCharacterName = from.SelectedCharacterName;
        }

        public static void Layout(CharactersSelectorsManager mgr, CharacterSelectBase cs)
        {
            var sels = mgr.Selectors;
            float sc = PanelScale;

            // panels: the screen animator drives each panel's own scale, so scale the row container instead
            var panelsRt = (RectTransform)sels[0].Panel.transform.parent;
            var hl = panelsRt.GetComponent<HorizontalLayoutGroup>();
            if (!Mathf.Approximately(panelsRt.localScale.x, sc))
            {
                float h = panelsRt.rect.height;
                panelsRt.localScale = new Vector3(sc, sc, 1f);
                panelsRt.sizeDelta = new Vector2(Span / sc, panelsRt.sizeDelta.y);
                panelsRt.anchoredPosition += new Vector2(0f, (1f - sc) * h * (1f - panelsRt.pivot.y));
            }
            if (hl)
            {
                hl.spacing = Gap / sc;
                hl.childAlignment = TextAnchor.UpperCenter;
            }

            // bottom name bars
            var barsRt = (RectTransform)sels[0].PlayerNameText.transform.parent.parent;
            var bhl = barsRt.GetComponent<HorizontalLayoutGroup>();
            float barW = ColW - 8f;
            if (bhl) { bhl.spacing = Pitch - barW; bhl.childAlignment = TextAnchor.MiddleCenter; }
            foreach (var s in sels)
            {
                var b = (RectTransform)s.PlayerNameText.transform.parent;
                b.sizeDelta = new Vector2(barW, b.sizeDelta.y);
            }

            var corners = new Vector3[4];
            panelsRt.GetWorldCorners(corners);
            float topW = corners[1].y;
            for (int j = 0; j < sels.Count; j++)
            {
                var s = sels[j];
                float cx = ColCenter(j);
                var nm = (RectTransform)s.SelectedCharacterName.transform;
                nm.anchoredPosition = new Vector2(cx, nm.anchoredPosition.y);
                nm.localScale = new Vector3(sc, sc, 1f);
                ShrinkTowardTop(nm, topW, sc);
                var bu = (RectTransform)s.Indicators;
                bu.anchoredPosition = new Vector2(cx + 10f, bu.anchoredPosition.y);
                bu.localScale = new Vector3(sc, sc, 1f);
                ShrinkTowardTop(bu, topW, sc);
                var pref = s.Panel.transform.Find("ReadyMenu/PanelHighlightRef") as RectTransform;
                if (pref) RefToBar[pref] = (RectTransform)s.PlayerNameText.transform.parent;

                // 3D lane (world canvas, local x) and runner spot (world x), fitted from the vanilla 4 columns
                // the world animator drives each lane's scale, so the lane goes into a scaled wrapper
                var lane = s.WorldBackground.transform;
                var wrap = lane.parent;
                if (!wrap.name.StartsWith("SR8Lane"))
                {
                    var w = new GameObject("SR8Lane" + (j + 1), typeof(RectTransform));
                    w.transform.SetParent(lane.parent, false);
                    w.transform.SetSiblingIndex(lane.GetSiblingIndex());
                    var lp0 = lane.localPosition;
                    w.transform.localPosition = new Vector3(0f, lp0.y, lp0.z);
                    lane.SetParent(w.transform, true);
                    wrap = w.transform;
                }
                float ls = Pitch / 708f;
                wrap.localScale = new Vector3(ls, ls, 1f);
                wrap.localPosition = new Vector3(-25.78f + (cx + 1062f) * 0.021375f, wrap.localPosition.y, wrap.localPosition.z);
                lane.localPosition = new Vector3(0f, 0f, 0f);
                var spot = s.CharacterSpawner.transform;
                var sp = spot.position;
                spot.position = new Vector3(-0.72f + (cx + 1062f) * 0.000626f, sp.y, sp.z);
                SmallSpawners.Add(s.CharacterSpawner);
            }

            // delete highlight refs sit on the name bar of the slot they delete
            foreach (var d in mgr.DeletePlayerSelectors)
            {
                var bar = (RectTransform)d.PlayerNameText.transform.parent;
                var r = d.PanelHighlightRef;
                if (!r || !bar) continue;
                r.position = bar.position;
                r.sizeDelta = new Vector2(barW + 53f, r.sizeDelta.y);
            }
        }
    }

    [HarmonyPatch(typeof(CharactersSelectorsManager), nameof(CharactersSelectorsManager.Init))]
    static class Patch_SelectorsInit
    {
        static void Prefix(CharactersSelectorsManager __instance, CharacterSelectBase characterSelect)
        {
            try
            {
                if (characterSelect != null && characterSelect.GetType() == typeof(CharacterSelect))
                    Lobby8.Expand(__instance, characterSelect);
            }
            catch (Exception e) { Plugin.Log.LogError("Lobby8.Expand: " + e); }
        }
    }

    // highlight frames copy the target's unscaled sizeDelta; follow the target's scale too
    [HarmonyPatch(typeof(MenuPlayerHighlight), "Update")]
    static class Patch_HighlightScale
    {
        static void Postfix(MenuPlayerHighlight __instance)
        {
            var t = __instance.currentTarget;
            var rt = __instance.RectTransform;
            if (t == null || rt == null || rt.parent == null) return;
            RectTransform bar;
            if (Lobby8.RefToBar.TryGetValue(t, out bar) && bar)
            {
                if (rt.localScale.x != 1f) rt.localScale = Vector3.one;
                rt.position = bar.position;
                rt.sizeDelta = new Vector2(bar.rect.width + 53f, 118f);
                return;
            }
            float ps = rt.parent.lossyScale.x;
            if (ps <= 0f) return;
            float s = t.lossyScale.x / ps;
            if (Mathf.Abs(rt.localScale.x - s) > 0.001f) rt.localScale = new Vector3(s, s, 1f);
        }
    }

    [HarmonyPatch(typeof(CharacterSelectCharacterSpawner), "Update")]
    static class Patch_SpawnerScale
    {
        static void Postfix(CharacterSelectCharacterSpawner __instance)
        {
            var g = __instance.spawnedCharacter;
            if (g == null) return;
            float s = Lobby8.SmallSpawners.Contains(__instance) ? Lobby8.RunnerScale : 1f;
            var t = g.transform;
            if (Mathf.Abs(t.localScale.x - s) > 0.001f) t.localScale = new Vector3(s, s, s);
        }
    }
}
