using System.Collections.Generic;
using Larpilla.UI;
using UnityEngine;

namespace Larpilla.Pets
{
    /// <summary>Little hearts that rise from a pet that is happy, and the letter Z from one that sleeps.</summary>
    public sealed class PetJoyBurst : MonoBehaviour
    {
        struct Bit { public Transform T; public Vector3 From, Way; public float At, Last, Size, Turn; } static PetJoyBurst one; GameObject heart; readonly List<Bit> flying = new List<Bit>(); readonly Stack<Transform> hearts = new Stack<Transform>(), letters = new Stack<Transform>();
        static PetJoyBurst One { get { if (one == null) { var g = new GameObject("Pet Joy"); DontDestroyOnLoad(g); one = g.AddComponent<PetJoyBurst>(); one.heart = Resources.Load<GameObject>("Pets/bit_heart"); } return one; } }
        public static int Flying => one != null ? one.flying.Count : 0;
        public static void Hearts(Vector3 from, int many)
        {
            var o = One; if (o.heart == null || o.flying.Count > 40) return; for (int i = 0; i < many; i++) { var t = o.hearts.Count > 0 ? o.hearts.Pop() : Instantiate(o.heart, o.transform).transform; t.gameObject.SetActive(true); t.localScale = Vector3.zero; o.flying.Add(new Bit { T = t, From = from + Random.insideUnitSphere * 0.05f, Way = new Vector3(Random.Range(-0.12f, 0.12f), Random.Range(0.26f, 0.42f), Random.Range(-0.12f, 0.12f)), At = Time.time + i * 0.09f, Last = Random.Range(0.9f, 1.3f), Size = Random.Range(0.75f, 1.15f), Turn = Random.Range(-60f, 60f) }); }
        }
        public static void Zed(Vector3 from) { var o = One; if (o.flying.Count > 40) return; var t = o.letters.Count > 0 ? o.letters.Pop() : LarpText.Create(o.transform, "Z", Vector3.zero, 0.07f, Palette.Bone, Align.Centre, Face.Title).transform; t.gameObject.SetActive(true); t.localScale = Vector3.zero; o.flying.Add(new Bit { T = t, From = from, Way = new Vector3(0.10f, 0.30f, 0f), At = Time.time, Last = 1.8f, Size = 1f, Turn = 0f }); }
        void Update()
        {
            var cam = Camera.main; for (int i = flying.Count - 1; i >= 0; i--)
            {
                var b = flying[i]; float k = (Time.time - b.At) / b.Last; if (k < 0f) continue; if (k >= 1f) { b.T.gameObject.SetActive(false); (b.T.GetComponent<LarpText>() != null ? letters : hearts).Push(b.T); flying.RemoveAt(i); continue; } b.T.position = b.From + b.Way * (1f - (1f - k) * (1f - k)) + Vector3.right * (Mathf.Sin(k * 9f + b.Turn) * 0.015f); b.T.localScale = Vector3.one * (b.Size * Mathf.Min(1f, k * 7f) * Mathf.Min(1f, (1f - k) * 3f)); if (cam != null) { Vector3 to = cam.transform.position - b.T.position; if (to.sqrMagnitude > 1e-4f) b.T.rotation = Quaternion.LookRotation(to) * Quaternion.Euler(0f, 0f, Mathf.Sin(k * 6f + b.Turn) * 14f); }
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() => one = null;
    }
}
