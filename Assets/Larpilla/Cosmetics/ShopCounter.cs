using System.Collections.Generic;
using Larpilla.Audio;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Cosmetics
{
    /// <summary>The counter: dress at random, undress in one go, and dye your fur without walking to the computer.</summary>
    public sealed class ShopCounter : MonoBehaviour
    {
        static readonly (string name, int r, int g, int b)[] Dyes = { ("LAGOON", 38, 186, 186), ("ROYAL", 47, 134, 232), ("CHERRY", 232, 58, 47), ("MARIGOLD", 245, 178, 42), ("PLUM", 164, 88, 226), ("MOSS", 62, 190, 96), ("SNOW", 240, 240, 240), ("COAL", 40, 40, 44) };
        void Start()
        {
            UiKit.AddSlab(transform, new Vector3(0, 0, -0.02f), new Vector3(1.02f, 0.46f, 0.03f), Palette.Ink, 0.5f); LarpText.Create(transform, "THE PROP DEPT", new Vector3(0f, 0.185f, 0.002f), 0.045f, Palette.Hazard, Align.Centre, Face.Title);
            UiKit.AddButton(transform, "SURPRISE ME", new Vector3(-0.25f, 0.085f, 0f), new Vector2(0.46f, 0.085f), Palette.Teal, Surprise); UiKit.AddButton(transform, "TAKE IT ALL OFF", new Vector3(0.25f, 0.085f, 0f), new Vector2(0.46f, 0.085f), Palette.Steel, () => { Closet.TakeEverythingOff(); Sfx.Play("cloth", transform.position); });
            for (int i = 0; i < Dyes.Length; i++) { var d = Dyes[i]; var at = new Vector3(-0.3675f + i % 4 * 0.245f, -0.025f - i / 4 * 0.10f, 0f); UiKit.AddButton(transform, d.name, at, new Vector2(0.225f, 0.085f), PlayerProfile.FurFrom(d.r, d.g, d.b), () => Dye(d.r, d.g, d.b), 0.026f); }
        }
        void Dye(int r, int g, int b) { var p = PlayerProfile.Current; p.furR = r; p.furG = g; p.furB = b; PlayerProfile.Touch(); var me = Player.LocalPlayer.Instance; if (me != null) me.avatar.SetFur(p.Fur); Sfx.Play("splash", transform.position, 0.6f); }
        void Surprise()
        {
            var bySlot = new Dictionary<CosmeticSlot, List<ushort>>(); foreach (var c in CosmeticCatalog.All) if (c.Slot != CosmeticSlot.Legs && Closet.Has(c)) { if (!bySlot.TryGetValue(c.Slot, out var l)) bySlot[c.Slot] = l = new List<ushort>(); l.Add(c.Id); }
            Closet.TakeEverythingOff(); foreach (var l in bySlot.Values) if (Random.value < 0.45f) Closet.Toggle(l[Random.Range(0, l.Count)]); Sfx.Play("cloth", transform.position, 1f, 0.9f);
        }
    }
}
