using System.Collections.Generic;
using UnityEngine;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// The compact mirrors the player tapes to other people's desks, as actual objects in the
    /// hall rather than an entry on a list.
    ///
    /// Seeing a little brass disc glinting on Maya's desk is the whole point of the cheat: it is
    /// evidence sitting in plain sight, the invigilator walks past it, and when you finally angle
    /// it right it comes off the desk with its one answer.
    /// </summary>
    public static class ExamDeskMirrors
    {
        private const string RootName = "PlacedDeskMirrors";

        private static readonly Dictionary<string, GameObject> Props = new Dictionary<string, GameObject>();

        private static Transform Root()
        {
            GameObject go = GameObject.Find(RootName);
            if (go == null) go = new GameObject(RootName);
            return go.transform;
        }

        /// <summary>Puts a mirror on that desk, or does nothing if one is already there.</summary>
        public static void Place(string seatCode)
        {
            if (string.IsNullOrEmpty(seatCode)) return;
            if (Props.TryGetValue(seatCode, out GameObject existing) && existing != null) return;

            Vector3 desk = StudentRegistry.GetDeskWorldPos(seatCode);

            GameObject mirror = new GameObject($"DeskMirror_{seatCode}");
            mirror.transform.SetParent(Root(), false);
            // Sat on the desktop, tipped back so it catches the room rather than the ceiling.
            mirror.transform.position = new Vector3(desk.x + 0.17f, 0.775f, desk.z + 0.10f);
            mirror.transform.rotation = Quaternion.Euler(58f, 180f, 0f);

            GameObject frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
            frame.name = "Frame";
            frame.transform.SetParent(mirror.transform, false);
            frame.transform.localScale = new Vector3(0.085f, 0.085f, 0.012f);
            Object.Destroy(frame.GetComponent<Collider>());
            Paint(frame, new Color(0.76f, 0.60f, 0.23f), 0.85f, 0.35f);

            GameObject glass = GameObject.CreatePrimitive(PrimitiveType.Quad);
            glass.name = "Glass";
            glass.transform.SetParent(mirror.transform, false);
            glass.transform.localPosition = new Vector3(0f, 0f, -0.0075f);
            glass.transform.localScale = new Vector3(0.068f, 0.068f, 1f);
            Object.Destroy(glass.GetComponent<Collider>());
            Paint(glass, new Color(0.88f, 0.95f, 1f), 0.10f, 0.95f, new Color(0.35f, 0.48f, 0.60f));

            Props[seatCode] = mirror;
        }

        /// <summary>Takes it off the desk — read, confiscated, or un-placed back at the laptop.</summary>
        public static void Remove(string seatCode)
        {
            if (string.IsNullOrEmpty(seatCode)) return;
            if (Props.TryGetValue(seatCode, out GameObject go))
            {
                if (go != null) Object.Destroy(go);
                Props.Remove(seatCode);
            }
        }

        /// <summary>Clears every placed mirror, for a new run.</summary>
        public static void ClearAll()
        {
            foreach (var kv in Props)
                if (kv.Value != null) Object.Destroy(kv.Value);
            Props.Clear();
        }

        /// <summary>Rebuilds the props to match the inventory, after a reload or a retry.</summary>
        public static void SyncToInventory()
        {
            CheatInventory inv = CheatInventory.Instance;
            if (inv == null) { ClearAll(); return; }

            List<string> stale = new List<string>();
            foreach (var kv in Props)
                if (!inv.PlacedMirrorSeats.Contains(kv.Key) || inv.MirrorSeatSpent(kv.Key) ||
                    inv.ConfiscatedMirrorSeats.Contains(kv.Key))
                    stale.Add(kv.Key);
            foreach (string s in stale) Remove(s);

            foreach (string seat in inv.PlacedMirrorSeats)
                if (!inv.MirrorSeatSpent(seat) && !inv.ConfiscatedMirrorSeats.Contains(seat))
                    Place(seat);
        }

        private static void Paint(GameObject go, Color col, float smoothness, float metallic, Color? emission = null)
        {
            Renderer r = go.GetComponent<Renderer>();
            if (r == null) return;

            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (sh == null) return;

            Material m = new Material(sh);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);

            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emission.Value);
            }
            r.sharedMaterial = m;
        }
    }
}
