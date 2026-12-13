using System.Collections.Generic;
using UnityEngine;

namespace SpeedRunners8
{
    // The game's player stripes are pre-coloured sprites (Player1..4); tinting them gives muddy colours.
    // Build a white copy (luminance kept as shading) that tints cleanly to the extra player colours.
    public static class WhiteSprite
    {
        static readonly Dictionary<Sprite, Sprite> cache = new Dictionary<Sprite, Sprite>();

        public static Sprite Get(Sprite s)
        {
            if (s == null) return null;
            Sprite w;
            if (cache.TryGetValue(s, out w)) return w;
            w = s;
            try
            {
                var r = s.textureRect;
                int x = (int)r.x, y = (int)r.y, wd = (int)r.width, ht = (int)r.height;
                var src = s.texture;
                var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(src, rt);
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(wd, ht, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(x, y, wd, ht), 0, 0);
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                var px = tex.GetPixels32();
                float max = 1f / 255f;
                foreach (var p in px) if (p.a > 8) max = Mathf.Max(max, (p.r * 0.3f + p.g * 0.59f + p.b * 0.11f) / 255f);
                for (int i = 0; i < px.Length; i++)
                {
                    var p = px[i];
                    float l = (p.r * 0.3f + p.g * 0.59f + p.b * 0.11f) / 255f / max;
                    byte v = (byte)Mathf.Clamp(Mathf.RoundToInt(255f * Mathf.Lerp(0.55f, 1f, l)), 0, 255);
                    px[i] = new Color32(v, v, v, p.a);
                }
                tex.SetPixels32(px);
                tex.Apply();
                w = Sprite.Create(tex, new Rect(0, 0, wd, ht), new Vector2(s.pivot.x / wd, s.pivot.y / ht), s.pixelsPerUnit, 0, SpriteMeshType.FullRect, s.border);
                w.name = s.name + "_SR8White";
            }
            catch (System.Exception e) { Plugin.Log.LogWarning("WhiteSprite: " + e.Message); w = s; }
            cache[s] = w;
            return w;
        }
    }
}
