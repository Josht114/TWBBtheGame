using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Oil.World
{
    public struct PropDef { public string model; public Vector3 position; public float turn; public float scale; }
    public struct BoxDef { public Vector3 position; public Vector3 size; public Color color; public float turn; }
    public struct LampDef { public Vector3 position; public float range; public float power; }

    /// <summary>One location: what stands where, how it is lit, and named places to stand.</summary>
    public class StageSet
    {
        public string Id;
        public Color Sky = Color.black;
        public Color Ground = Color.gray;
        public Color Sun = Color.white;
        public float Light = 1f;
        public float Ambient = 0.5f;
        public float SunHeight = 50f;
        public string Sound = "";
        public Rect Bounds = new Rect(-10, -5, 20, 12);
        public readonly List<PropDef> Props = new List<PropDef>();
        public readonly List<BoxDef> Boxes = new List<BoxDef>();
        public readonly List<LampDef> Lamps = new List<LampDef>();
        public readonly Dictionary<string, Vector3> Anchors = new Dictionary<string, Vector3>();

        /// <summary>Reads every set from Data/Sets.txt. The format is explained at the top of that file.</summary>
        public static Dictionary<string, StageSet> ParseAll(string text)
        {
            var sets = new Dictionary<string, StageSet>();
            StageSet set = null;
            int number = 0;
            foreach (string raw in text.Split('\n'))
            {
                number++;
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '/') continue;
                string[] w = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                try
                {
                    float N(int i, float fallback = float.NaN) => i < w.Length ? float.Parse(w[i], CultureInfo.InvariantCulture)
                        : !float.IsNaN(fallback) ? fallback : throw new FormatException("too few values");
                    switch (w[0])
                    {
                        case "set": set = new StageSet { Id = w[1] }; sets.Add(w[1], set); break;
                        case "sky": set.Sky = Hex(w[1]); break;
                        case "ground": set.Ground = Hex(w[1]); break;
                        case "sun": set.Sun = Hex(w[1]); set.Light = N(2); set.SunHeight = N(3); set.Ambient = N(4); break;
                        case "sound": set.Sound = w[1]; break;
                        case "bounds": set.Bounds = Rect.MinMaxRect(N(1), N(3), N(2), N(4)); break;
                        case "prop": set.Props.Add(new PropDef { model = w[1], position = new Vector3(N(2), N(6, 0), N(3)), turn = N(4, 180), scale = N(5, 1) }); break;
                        case "box": set.Boxes.Add(new BoxDef { position = new Vector3(N(1), N(2), N(3)), size = new Vector3(N(4), N(5), N(6)), color = Hex(w[7]), turn = N(8, 0) }); break;
                        case "lamp": set.Lamps.Add(new LampDef { position = new Vector3(N(1), N(2), N(3)), range = N(4), power = N(5) }); break;
                        case "at":
                            set.Anchors.Add(w[1], new Vector3(N(2), 0, N(3)));
                            // Anywhere the story can send someone must be somewhere they can walk.
                            set.Bounds = Rect.MinMaxRect(Mathf.Min(set.Bounds.xMin, N(2)), Mathf.Min(set.Bounds.yMin, N(3)),
                                Mathf.Max(set.Bounds.xMax, N(2)), Mathf.Max(set.Bounds.yMax, N(3)));
                            break;
                        default: throw new FormatException($"unknown word '{w[0]}'");
                    }
                }
                catch (Exception e) when (!(e is FormatException f && f.Message.StartsWith("Sets.txt")))
                {
                    throw new FormatException($"Sets.txt line {number}: {e.Message}");
                }
            }
            return sets;
        }

        private static Color Hex(string value) => ColorUtility.TryParseHtmlString("#" + value, out Color color)
            ? color : throw new FormatException($"bad colour '{value}'");
    }
}
