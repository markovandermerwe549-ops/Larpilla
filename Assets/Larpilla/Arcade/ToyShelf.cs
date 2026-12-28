using Larpilla.Economy;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Arcade
{
    /// <summary>Your toys from the claw, one place for each kind. Everybody sees their own.</summary>
    public sealed class ToyShelf : MonoBehaviour
    {
        public Vector2 size = new Vector2(1.5f, 1.26f); readonly Transform[] toys = new Transform[ClawRules.Kinds]; readonly LarpText[] blank = new LarpText[ClawRules.Kinds]; float next; LarpText count; public int Shown { get; private set; }
        Vector3 Place(int i) => new Vector3(size.x * ((i % 4 + 0.5f) / 4f - 0.5f), size.y * (2 - i / 4) / 3f + 0.02f, 0f);
        void Start() { for (int i = 0; i < blank.Length; i++) blank[i] = LarpText.Create(transform, "?", Place(i) + new Vector3(0f, 0.17f, -0.09f), 0.16f, new Color(1f, 1f, 1f, 0.25f), Align.Centre, Face.Title); count = LarpText.Create(transform, "", new Vector3(0f, -0.10f, 0.156f), 0.075f, Palette.Bone, Align.Centre, Face.Title); }
        void Update()
        {
            if (Time.time < next) return; next = Time.time + 1f; var p = LocalPlayer.Instance; if (p == null || p.Body == null || (p.Body.HeadPosition - transform.position).sqrMagnitude > 100f) return; int n = 0; for (int i = 0; i < toys.Length; i++) { bool have = Savings.Career.HasToy(i); if (have) n++; if (have && toys[i] == null) toys[i] = ArcadeParts.Take("toy" + i, transform, Place(i), 2.1f); else if (!have && toys[i] != null) { Destroy(toys[i].gameObject); toys[i] = null; } if (blank[i].gameObject.activeSelf == have) blank[i].gameObject.SetActive(!have); } Shown = n; string s = n + " OF " + toys.Length; if (count.Text != s) count.Text = s;
        }
    }
}
