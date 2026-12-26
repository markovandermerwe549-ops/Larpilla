using System;
using System.Collections.Generic;
using UnityEngine;

namespace Larpilla.UI
{
    public enum Face : byte { Mono, Body, Title }

    /// <summary>Glyph metrics for the shared distance-field atlas. Loaded once from Resources.</summary>
    public sealed class LarpFont
    {
        [Serializable] class File_ { public Face_[] faces; }
        [Serializable] class Face_ { public string name; public float space, line, ascent; public Glyph[] glyphs; }
        [Serializable] public struct Glyph { public int c; public float u0, v0, u1, v1, x, y, w, h, a; }

        public float Space, Line, Ascent;
        readonly Dictionary<char, Glyph> glyphs = new Dictionary<char, Glyph>();
        static LarpFont[] faces;

        public static LarpFont Get(Face f)
        {
            if (faces == null)
            {
                var text = Resources.Load<TextAsset>("LarpFont");
                var file = text != null ? JsonUtility.FromJson<File_>(text.text) : null;
                faces = new LarpFont[3];
                for (int i = 0; i < 3; i++)
                {
                    faces[i] = new LarpFont { Space = 0.3f, Line = 1.2f, Ascent = 0.9f };
                    if (file == null || i >= file.faces.Length) continue;
                    var src = file.faces[i];
                    faces[i].Space = src.space; faces[i].Line = src.line; faces[i].Ascent = src.ascent;
                    foreach (var g in src.glyphs) faces[i].glyphs[(char)g.c] = g;
                }
            }
            return faces[(int)f];
        }

        public bool TryGet(char c, out Glyph g) => glyphs.TryGetValue(c, out g) || glyphs.TryGetValue(char.ToUpperInvariant(c), out g);
        public float Advance(char c) => c == ' ' ? Space : TryGet(c, out var g) ? g.a : Space;
    }
}
