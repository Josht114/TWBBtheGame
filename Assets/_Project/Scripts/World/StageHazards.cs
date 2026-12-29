using System;
using System.Collections.Generic;
using UnityEngine;

namespace Oil.World
{
    /// <summary>
    /// Things that knock the player over: debris that falls where they are standing, after a warning
    /// on the ground, and fires that flare up and die down. They only act while the player can move.
    /// </summary>
    public class StageHazards : MonoBehaviour
    {
        private const float Warning = 1.1f;
        private const float DebrisReach = 0.85f;
        private const float FireReach = 1f;
        private const float SafeSeconds = 1.5f;
        private const float FirePeriod = 4.2f;

        private class Debris { public GameObject thing, shadow; public Vector3 place; public float age; public bool landed; }
        private class Patch { public GameObject flame; public Vector3 place; public float phase; }

        private readonly List<Debris> debris = new List<Debris>();
        private readonly List<Patch> patches = new List<Patch>();
        private StageView stage;
        private string model;
        private float every, next, safe, clock;

        public bool Active { get; set; }
        /// <summary>Everything is still seen, but nothing knocks the player over.</summary>
        public bool Gentle { get; set; }
        public event Action<Vector3> Hit;
        public event Action Landed;

        private void Awake() => stage = GetComponent<StageView>();

        public void Falling(string what, float seconds)
        {
            model = what;
            every = seconds;
            next = seconds * 0.6f;
        }

        public void Flare(string anchor)
        {
            GameObject flame = stage.Art.Spawn("flame", stage.Root);
            flame.transform.position = stage.Anchor(anchor);
            flame.transform.localScale = Vector3.one * 0.3f;
            patches.Add(new Patch { flame = flame, place = stage.Anchor(anchor), phase = patches.Count * 1.7f });
        }

        public void Clear()
        {
            foreach (Debris piece in debris) { Destroy(piece.thing); Destroy(piece.shadow); }
            foreach (Patch patch in patches) Destroy(patch.flame);
            debris.Clear();
            patches.Clear();
            model = null;
            clock = 0;
        }

        /// <summary>Puts out a fire that water has been thrown on.</summary>
        public void Douse(Vector3 near)
        {
            foreach (Patch patch in patches) if ((patch.place - near).magnitude < 1.5f) Destroy(patch.flame);
            patches.RemoveAll(p => (p.place - near).magnitude < 1.5f);
        }

        private void Update()
        {
            if (!Active || stage.Player == null) return;
            float passed = Time.deltaTime;
            safe -= passed;
            clock += passed;
            Vector3 player = stage.Player.transform.position;
            player.y = 0;
            if (model != null && (next -= passed) <= 0)
            {
                next = every * UnityEngine.Random.Range(0.8f, 1.2f);
                Drop(stage.Clamp(player + new Vector3(UnityEngine.Random.Range(-0.6f, 0.6f), 0, UnityEngine.Random.Range(-0.6f, 0.6f))));
            }
            for (int i = debris.Count - 1; i >= 0; i--) if (!Fall(debris[i], passed, player)) debris.RemoveAt(i);
            foreach (Patch patch in patches)
            {
                float t = Mathf.Repeat(clock + patch.phase, FirePeriod);
                // Low for two seconds, then it gathers, stands up, and drops again.
                float size = t < 2f ? 0.3f : t < 2.7f ? Mathf.Lerp(0.3f, 0.7f, (t - 2f) / 0.7f) : t < 3.8f ? 1.5f : 0.6f;
                patch.flame.transform.localScale = Vector3.Lerp(patch.flame.transform.localScale,
                    Vector3.one * size * (0.9f + 0.2f * Mathf.PerlinNoise(clock * 6, patch.phase)), 1 - Mathf.Exp(-9 * passed));
                patch.flame.transform.Rotate(0, 80 * passed, 0);
                if (t > 2.8f && t < 3.7f) Strike(patch.place, player, FireReach);
            }
        }

        private void Drop(Vector3 place)
        {
            GameObject thing = stage.Art.Spawn(model, stage.Root);
            thing.transform.position = place + Vector3.up * 40;
            thing.transform.rotation = Quaternion.Euler(0, UnityEngine.Random.Range(0, 360), 0);
            debris.Add(new Debris { thing = thing, shadow = stage.Shadow(place), place = place });
        }

        private bool Fall(Debris piece, float passed, Vector3 player)
        {
            piece.age += passed;
            float grown = Mathf.Clamp01(piece.age / Warning);
            if (piece.shadow != null) piece.shadow.transform.localScale = new Vector3(0.3f + 1.4f * grown, 0.01f, 0.3f + 1.4f * grown);
            // It is only in sight for the last part of the drop.
            float height = Mathf.Max(0, (Warning - piece.age) * 16f);
            piece.thing.transform.position = piece.place + Vector3.up * height;
            if (piece.age >= Warning && !piece.landed)
            {
                piece.landed = true;
                Destroy(piece.shadow);
                Landed?.Invoke();
                Strike(piece.place, player, DebrisReach);
            }
            if (piece.age < Warning + 2.5f) return true;
            Destroy(piece.thing);
            return false;
        }

        private void Strike(Vector3 place, Vector3 player, float reach)
        {
            if (Gentle || safe > 0 || (place - player).magnitude > reach) return;
            safe = SafeSeconds;
            Hit?.Invoke(place);
        }
    }
}
