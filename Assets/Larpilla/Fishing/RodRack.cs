using System.Collections.Generic;
using System.Linq;
using Larpilla.Audio;
using Larpilla.Economy;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Fishing
{
    /// <summary>Every rod there is, standing against the wall, with a plate on the counter in front of each.</summary>
    public sealed class RodRack : MonoBehaviour
    {
        public Vector2 size = new Vector2(3.3f, 2.4f); [Tooltip("How far the counter stands from the wall, and how high it is.")] public float counter = 1.02f, height = 0.58f, right = 0.55f;
        readonly List<(Gear g, UiKit.Button b, GearModel m)> all = new List<(Gear, UiKit.Button, GearModel)>(); float next; public IReadOnlyList<(Gear g, UiKit.Button b, GearModel m)> Rods => all;
        void Start()
        {
            var rods = Gear.All.Where(g => g.Kind == GearKind.Rod).ToArray(); float step = size.x / rods.Length; UiKit.AddSlab(transform, new Vector3(right - size.x * 0.5f, 1.16f, 0.03f), new Vector3(size.x, 0.05f, 0.05f), Palette.Card, 0.2f);
            for (int i = 0; i < rods.Length; i++)
            {
                var g = rods[i]; float x = right - size.x + step * (i + 0.5f); var m = GearModel.Make(g, transform); m.transform.localPosition = UiKit.At(new Vector3(x, 0.30f, 0.14f)); m.transform.localRotation = Quaternion.Euler(-86f, 0f, 0f); m.lit.still = true; if (m.length > 1.8f) m.transform.localScale = Vector3.one * (1.8f / m.length);
                var plate = new GameObject("Plate " + g.Name).transform; plate.SetParent(transform, false); plate.localPosition = UiKit.At(new Vector3(x, height, counter)); plate.localRotation = Quaternion.Euler(-52f, 0f, 0f); UiKit.AddSlab(plate, new Vector3(0f, 0f, -0.008f), new Vector3(step * 0.94f, 0.200f, 0.012f), Palette.Ink, 0.4f);
                LarpText.Create(plate, g.Name, new Vector3(0f, 0.076f, 0.001f), 0.0185f, Palette.Bone, Align.Centre, Face.Title, step * 0.88f); LarpText.Create(plate, "HOLDS " + (g.Power >= 1000f ? (g.Power / 1000f).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " T" : g.Power + " KG") + "  LUCK " + Mathf.RoundToInt(g.Luck * 100f), new Vector3(0f, 0.050f, 0.001f), 0.0125f, Palette.Teal, Align.Centre, Face.Body, step * 0.88f);
                var b = UiKit.AddButton(plate, "", new Vector3(0f, -0.030f, 0f), new Vector2(step * 0.86f, 0.095f), Palette.Teal, () => { Till.Press(g, plate.position); next = 0f; }, 0.026f); all.Add((g, b, m));
            }
        }
        void Update() { if (Time.time < next) return; next = Time.time + 0.3f; if (Camera.main == null || (Camera.main.transform.position - transform.position).sqrMagnitude > 100f) return; foreach (var (g, b, m) in all) b.Set(Till.Say(g), Till.Colour(g)); }
    }
}
