using Larpilla.Audio;
using Larpilla.Economy;
using Larpilla.Physics;
using Larpilla.Player;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Fishing
{
    /// <summary>The scale at the fish market. Lay a fish on it, look at the needle, sell it. The board beside it empties your box.</summary>
    public sealed class FishMarket : MonoBehaviour
    {
        public Transform tray, needle; [Tooltip("Middle of the tray's top.")] public Vector3 top = new Vector3(0f, 0.79f, 0.02f); const float Radius = 0.46f;
        FishProp on; float sink, swing, speed, next, sure, busy; int at; LarpText onIt, worth, box, item, sum; UiKit.Button sell, one, all, take; Vector3 trayRest;
        public FishProp OnTray => on; public UiKit.Button SellButton => sell; public UiKit.Button AllButton => all; public UiKit.Button TakeButton => take;

        void Start()
        {
            trayRest = tray.localPosition; var b = new GameObject("Board").transform; b.SetParent(transform, false); b.localPosition = UiKit.At(new Vector3(-0.98f, 0.93f, 0.16f)); b.localRotation = Quaternion.Euler(-8f, -14f, 0f); float w = 0.86f, h = 0.84f;
            UiKit.AddSlab(b, new Vector3(0f, 0f, -0.018f), new Vector3(w, h, 0.028f), Palette.Ink, 0.45f); foreach (float x in new[] { -0.3f, 0.3f }) UiKit.AddSlab(b, new Vector3(x, -h * 0.5f - 0.24f, -0.03f), new Vector3(0.05f, 0.52f, 0.05f), Palette.Card, 0.25f);
            LarpText.Create(b, "ON THE SCALE", new Vector3(0f, 0.375f, 0.002f), 0.030f, Palette.Teal, Align.Centre, Face.Title); onIt = LarpText.Create(b, "", new Vector3(0f, 0.322f, 0.002f), 0.036f, Palette.Bone, Align.Centre, Face.Title, w * 0.94f); worth = LarpText.Create(b, "", new Vector3(0f, 0.274f, 0.002f), 0.026f, Palette.Hazard, Align.Centre, Face.Body, w * 0.94f);
            sell = UiKit.AddButton(b, "SELL", new Vector3(0f, 0.190f, 0f), new Vector2(0.50f, 0.100f), Palette.Teal, SellTray, 0.050f); UiKit.AddSlab(b, new Vector3(0f, 0.112f, 0f), new Vector3(w * 0.92f, 0.004f, 0.004f), Palette.Steel);
            box = LarpText.Create(b, "", new Vector3(0f, 0.078f, 0.002f), 0.030f, Palette.Teal, Align.Centre, Face.Title); item = LarpText.Create(b, "", new Vector3(0f, 0.016f, 0.002f), 0.028f, Palette.Bone, Align.Centre, Face.Title, 0.56f); sum = LarpText.Create(b, "", new Vector3(0f, -0.020f, 0.002f), 0.021f, Palette.Hazard, Align.Centre, Face.Body, 0.56f);
            UiKit.AddButton(b, "<", new Vector3(-0.355f, 0f, 0f), new Vector2(0.090f, 0.090f), Palette.Steel, () => { at--; next = 0f; }, 0.045f); UiKit.AddButton(b, ">", new Vector3(0.355f, 0f, 0f), new Vector2(0.090f, 0.090f), Palette.Steel, () => { at++; next = 0f; }, 0.045f);
            take = UiKit.AddButton(b, "TAKE OUT", new Vector3(-0.200f, -0.110f, 0f), new Vector2(0.370f, 0.080f), Palette.Steel, TakeOut, 0.028f); one = UiKit.AddButton(b, "SELL THIS", new Vector3(0.200f, -0.110f, 0f), new Vector2(0.370f, 0.080f), Palette.Teal, SellOne, 0.028f); all = UiKit.AddButton(b, "SELL ALL", new Vector3(0f, -0.225f, 0f), new Vector2(0.770f, 0.105f), Palette.Hazard, SellAll, 0.040f);
            LarpText.Create(b, "LARPBUX ARE EARNED BY PLAYING. THEY CANNOT BE BOUGHT", new Vector3(0f, -0.330f, 0.002f), 0.0155f, Palette.Bone, Align.Centre, Face.Body, w * 0.92f); LarpText.Create(b, "OR EXCHANGED FOR REAL MONEY.", new Vector3(0f, -0.355f, 0.002f), 0.0155f, Palette.Bone, Align.Centre, Face.Body, w * 0.92f);
        }

        static CoolFish[] Box => Savings.Career.Save.cooler; static Species Kind(in CoolFish f) => FishBook.Shipped.Find(f.id); static int Price(in CoolFish f) => Kind(f)?.Price(f.grams) ?? 1;
        Vector3 Coins => transform.TransformPoint(top + Vector3.up * 0.2f);

        void SellTray()
        {
            if (on == null || on.Leaving) return; int got = Savings.Career.Sell(on.Tag.Key, on.Price, on.Name); if (on.Thing.HeldHere) on.Thing.Drop(Vector3.zero, Vector3.zero); on.Vanish(); Paid(got); on = null; next = 0f;
        }
        void Paid(int got) { if (got <= 0) { Sfx.Play("no", transform.position, 0.6f); return; } Sfx.Play("register", transform.position, 0.8f, 1f, 14f); CoinBurst.Play(Coins, got); }
        void SellOne() { if (Box.Length == 0) return; var f = Box[at]; if (Savings.Career.TakeOut(f.key, out _)) Paid(Savings.Career.Sell(f.key, Price(f), Kind(f)?.name ?? "FISH")); next = 0f; }
        /// <summary>Everything except legends and better. Asks first.</summary>
        void SellAll()
        {
            if (Box.Length == 0) return; if (Time.time > sure) { sure = Time.time + 3.5f; next = 0f; return; } sure = 0f; int got = 0; foreach (var f in (CoolFish[])Box.Clone()) if ((Kind(f)?.rarity ?? 0) is < 4 or 7 && Savings.Career.TakeOut(f.key, out _)) got += Savings.Career.Sell(f.key, Price(f), Kind(f)?.name ?? "FISH"); Paid(got); next = 0f;
        }
        void TakeOut()
        {
            if (Box.Length == 0 || Table.Client == null || Time.time < busy) return; busy = Time.time + 0.8f; var f = Box[at]; if (!Savings.Career.TakeOut(f.key, out _)) return; taken = f.key; Table.Client.FishOut(new Room.FishTag { Species = f.id, Grams = f.grams, Key = f.key }, Coins + Vector3.up * 0.1f); Sfx.Play("box_out", transform.position, 0.7f); next = 0f; waiting = f; waitFor = Time.time + 2f;
        }
        string taken; CoolFish waiting; float waitFor;

        void Update()
        {
            // a fish we took out is ours again as soon as it lies there; if the room said nothing, it goes back into the box
            if (taken != null) { foreach (var f in FishProp.All) if (f.Tag.Key == taken) { f.Ours = true; taken = null; break; } if (taken != null && Time.time > waitFor) { Savings.Career.Keep(waiting, int.MaxValue); taken = null; next = 0f; } }
            Vector3 p = transform.TransformPoint(top); FishProp found = null; float least = Radius * Radius; foreach (var f in FishProp.All) { if (f.Leaving) continue; Vector3 d = f.transform.position - p; if (d.y < -0.12f || d.y > 0.45f) continue; d.y = 0f; if (d.sqrMagnitude < least) { least = d.sqrMagnitude; found = f; } }
            if (found != null) found.Calm(0.6f); if (found != on) { on = found; next = 0f; if (on != null) Sfx.Play("scale", p, 0.7f); } float kilos = on != null ? on.Tag.Grams * 0.001f * (on.Thing.HeldHere ? 0.5f : 1f) : 0f, want = kilos <= 0f ? 0f : Mathf.Clamp01(Mathf.Log10(1f + kilos * 4f) / 3.4f);
            float dt = Mathf.Min(Time.deltaTime, 0.05f); speed += ((want - swing) * 90f - speed * 5.5f) * dt; swing += speed * dt; needle.localRotation = Quaternion.Euler(0f, 0f, 150f - 300f * Mathf.Clamp(swing, -0.03f, 1.03f)); sink = Mathf.Lerp(sink, Mathf.Clamp01(swing) * 0.05f, 1f - Mathf.Exp(-dt * 10f)); tray.localPosition = trayRest + Vector3.down * sink;
            if (Time.time < next) return; next = Time.time + 0.25f; if (Camera.main != null && (Camera.main.transform.position - transform.position).sqrMagnitude > 144f) return;
            onIt.Text = on != null ? on.Name : "LAY A FISH ON IT"; worth.Text = on != null ? FishBook.Weight(on.Tag.Grams) + "   " + on.Price + " BUX" : ""; UiKit.Paint(sell.Face, on != null ? Palette.Teal : Palette.Steel); int n = Box.Length; at = n == 0 ? 0 : (at % n + n) % n; box.Text = "YOUR BOX  " + n + " / " + Savings.Room;
            item.Text = n > 0 ? Kind(Box[at])?.name ?? "?" : "EMPTY"; item.Color = n > 0 ? FishBook.RarityColours[Kind(Box[at])?.rarity ?? 0] : Palette.Bone; sum.Text = n > 0 ? FishBook.Weight(Box[at].grams) + "   " + Price(Box[at]) + " BUX" : "GO CATCH SOMETHING"; int total = 0, many = 0; foreach (var f in Box) if ((Kind(f)?.rarity ?? 0) is < 4 or 7) { total += Price(f); many++; }
            bool asking = Time.time < sure; all.Set(many == 0 ? "NOTHING TO SELL" : asking ? "SURE? " + many + " FISH" : "SELL " + many + " FISH   " + total + " BUX", many == 0 ? Palette.Steel : asking ? Palette.Alarm : Palette.Hazard); all.Label.Color = many == 0 || asking ? Palette.Bone : Palette.Ink; UiKit.Paint(one.Face, n > 0 ? Palette.Teal : Palette.Steel);
        }
    }
}
