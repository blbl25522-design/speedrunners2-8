using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SpeedRunners8
{
    // Local Versus stage select: clone the 4th player slot (selector, name bar, ready badge, layout label,
    // world card, highlight) up to 8 and squeeze the rows into 8 columns.
    public static class Level8
    {
        static float vanillaMid;

        static GameObject Clone(GameObject g, string name)
        {
            var c = Object.Instantiate(g, g.transform.parent);
            c.name = name;
            c.transform.SetSiblingIndex(g.transform.GetSiblingIndex() + 1);
            return c;
        }

        static T Child<T>(GameObject root, Component like, Transform likeRoot) where T : Component
        {
            if (like == null) return null;
            var path = new List<string>();
            for (var x = like.transform; x != null && x != likeRoot; x = x.parent) path.Insert(0, x.name);
            var t = path.Count == 0 ? root.transform : root.transform.Find(string.Join("/", path.ToArray()));
            return t ? t.GetComponent<T>() : null;
        }

        static GameObject ChildGo(GameObject root, GameObject like, Transform likeRoot)
        {
            var t = Child<Transform>(root, like ? like.transform : null, likeRoot);
            return t ? t.gameObject : null;
        }

        static void Tint(Transform card, Color c)
        {
            var mask = card.Find("EnabledObjects/EnabledFloorMask");
            if (mask) { var im = mask.GetComponent<Image>(); if (im) im.color = c; }
            var mark = card.Find("EnabledObjects/LevelImageMask/SelectedMark");
            if (mark) { var im = mark.GetComponent<Image>(); if (im) im.color = c; }
        }

        public static void Expand(LevelSelectBase ls)
        {
            var sels = ls.Selectors;
            if (sels.Count >= Plugin.MaxPlayers || sels.Count < 4) return;
            var src = sels[3];
            var nameSrc = src.PlayerNameText.transform.parent.gameObject;         // PlayerName4
            var readySrc = src.ReadyStatus.gameObject;                              // PlayerReady4
            var labelSrc = src.ChangeLayoutLabel;                                   // ChangeLayoutLabel4
            var cardSrc = src.LayoutSelector.gameObject;                            // world Selector4
            var hls = ls.PlayerHighlights;
            var hiSrc = hls.Highlights[0];
            foreach (var h in hls.Highlights) if (h.name.EndsWith("4")) hiSrc = h;

            // where the vanilla 4 cards are centred, in the row parent's space
            // (vanilla row is left-aligned in a wider container: centre = left edge + half the 4-card span)
            var row0 = (RectTransform)cardSrc.transform.parent;
            var hl0 = row0.GetComponent<HorizontalLayoutGroup>();
            float cw = ((RectTransform)cardSrc.transform).rect.width, cg = hl0 ? hl0.spacing : 0f;
            float pad = hl0 ? hl0.padding.left : 0;
            vanillaMid = row0.anchoredPosition.x - row0.rect.width * row0.pivot.x + pad + (4f * cw + 3f * cg) * 0.5f;

            GameObject lastSel = src.gameObject, lastName = nameSrc, lastReady = readySrc, lastLabel = labelSrc, lastCard = cardSrc, lastHi = hiSrc.gameObject;
            for (int k = sels.Count; k < Plugin.MaxPlayers; k++)
            {
                int n = k + 1;
                var col = Lobby8.ExtraColors[(k - 4) % Lobby8.ExtraColors.Length];
                var selGo = Clone(lastSel, "LevelSelector" + n); lastSel = selGo;
                var name = Clone(lastName, "PlayerName" + n); lastName = name;
                var ready = Clone(lastReady, "PlayerReady" + n); lastReady = ready;
                var label = Clone(lastLabel, "ChangeLayoutLabel" + n); lastLabel = label;
                var card = Clone(lastCard, "Selector" + n); lastCard = card;
                var sel = selGo.GetComponent<LevelSelector>();
                sel.SelectorNumber = k;
                sel.PlayerNameText = Child<TMPro.TMP_Text>(name, src.PlayerNameText, nameSrc.transform);
                sel.PlayerNameBackgroundEnabled = ChildGo(name, src.PlayerNameBackgroundEnabled, nameSrc.transform);
                sel.PlayerNameBackgroundDisabled = ChildGo(name, src.PlayerNameBackgroundDisabled, nameSrc.transform);
                sel.CPUNameBackgroundEnabled = ChildGo(name, src.CPUNameBackgroundEnabled, nameSrc.transform);
                sel.ReadyStatus = ready.GetComponent<Animator>();
                sel.ChangeLayoutLabel = label;
                sel.NextLayoutButtonAnimator = Child<Animator>(label, src.NextLayoutButtonAnimator, labelSrc.transform);
                sel.PreviousLayoutButtonAnimator = Child<Animator>(label, src.PreviousLayoutButtonAnimator, labelSrc.transform);
                sel.LayoutSelector = card.GetComponent<LevelLayoutSelector>();
                sels.Add(sel);
                Tint(card.transform, col);
                var pc = name.transform.Find("PlayerNameBackground/PlayerColor");
                if (pc) { var im = pc.GetComponent<Image>(); if (im) { im.sprite = WhiteSprite.Get(im.sprite); im.color = col; } }

                var hiGo = Clone(lastHi, "PlayerHighlight" + n); lastHi = hiGo;
                hiGo.transform.SetAsFirstSibling();
                var hi = hiGo.GetComponent<MenuPlayerHighlight>();
                hi.Color = col;
                if (hi.ColoredHighlightElements != null)
                    foreach (var img in hi.ColoredHighlightElements) if (img) img.color = col;
                hls.Highlights.Add(hi);
            }

            // up to 8 players can stand on the same stage: 8 marker places per highlight
            foreach (var h in hls.Highlights)
            {
                var mp = h.MarkerPlaces;
                if (mp == null || mp.Count < 2) continue;
                Vector3 step = mp[mp.Count - 1].localPosition - mp[mp.Count - 2].localPosition;
                while (mp.Count < Plugin.MaxPlayers)
                {
                    var last = mp[mp.Count - 1];
                    var t = Object.Instantiate(last.gameObject, last.parent).transform;
                    t.name = "MarkerPlace" + (mp.Count + 1);
                    t.localPosition = last.localPosition + step;
                    mp.Add(t);
                }
            }
            Layout(ls);
        }

        static void FitRow(RectTransform row, float childW, float spacing)
        {
            var hl = row.GetComponent<HorizontalLayoutGroup>();
            for (int i = 0; i < row.childCount; i++)
            {
                var c = row.GetChild(i) as RectTransform;
                if (c) c.sizeDelta = new Vector2(childW, c.sizeDelta.y);
            }
            if (hl) { hl.spacing = spacing; hl.childAlignment = TextAnchor.MiddleCenter; }
            LayoutRebuilder.ForceRebuildLayoutImmediate(row);
        }

        public static void Layout(LevelSelectBase ls)
        {
            var sels = ls.Selectors;
            int n = sels.Count;
            // name bars, as in character select
            var names = (RectTransform)sels[0].PlayerNameText.transform.parent.parent;
            float nGap = 20f, nW = (names.rect.width - nGap * (n - 1)) / n;
            FitRow(names, nW, nGap);
            foreach (var s in sels)
            {
                var t = s.PlayerNameText.transform as RectTransform;
                if (t) t.sizeDelta = new Vector2(nW - 40f, t.sizeDelta.y);
            }

            // ready badges over the cards: keep their vanilla size, scale the whole row down to fit 8
            var ready = (RectTransform)sels[0].ReadyStatus.transform.parent;
            var rhl = ready.GetComponent<HorizontalLayoutGroup>();
            float rW0 = ((RectTransform)sels[0].ReadyStatus.transform).rect.width, rG0 = rhl ? rhl.spacing : 0f;
            float rs = ready.rect.width / (n * rW0 + (n - 1) * rG0);
            if (rs < 1f && !Mathf.Approximately(ready.localScale.x, rs))
            {
                ready.sizeDelta = new Vector2(ready.sizeDelta.x + ready.rect.width * (1f / rs - 1f), ready.sizeDelta.y);
                ready.localScale = new Vector3(rs, rs, 1f);
                if (rhl) rhl.childAlignment = TextAnchor.MiddleCenter;
                LayoutRebuilder.ForceRebuildLayoutImmediate(ready);
            }

            // world cards: shrink the row uniformly around its bottom edge, then widen it so 8 fit
            var cards = (RectTransform)sels[0].LayoutSelector.transform.parent;
            var hl = cards.GetComponent<HorizontalLayoutGroup>();
            float w0 = ((RectTransform)sels[0].LayoutSelector.transform).rect.width;
            float g0 = hl ? hl.spacing : 0.9f;
            float total = 4f * w0 + 3f * g0 + 4f;
            float g = 0.45f;
            float sc = (total - g * (n - 1)) / n / w0;
            if (sc < 1f && !Mathf.Approximately(cards.localScale.x, sc))
            {
                cards.localScale = new Vector3(sc, sc, 1f);
                cards.sizeDelta = new Vector2(cards.sizeDelta.x / sc, cards.sizeDelta.y);
                if (hl) { hl.spacing = g / sc; hl.childAlignment = TextAnchor.LowerCenter; }
                LayoutRebuilder.ForceRebuildLayoutImmediate(cards);
                // centre the row on the screen's middle (the floor behind it)
                // centred children now sit around the pivot
                cards.anchoredPosition = new Vector2(vanillaMid + cards.rect.width * (cards.pivot.x - 0.5f) * sc, cards.anchoredPosition.y);
            }

        }
    }

    [HarmonyPatch(typeof(LevelSelectBase), nameof(LevelSelectBase.Initialize))]
    static class Patch_LevelSelectInit
    {
        static void Prefix(LevelSelectBase __instance)
        {
            if (__instance.GetType() != typeof(LevelSelect)) return;
            try { Level8.Expand(__instance); }
            catch (System.Exception e) { Plugin.Log.LogError("Level8.Expand: " + e); }
        }
    }
}
