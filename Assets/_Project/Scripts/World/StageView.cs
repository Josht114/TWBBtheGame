using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Oil.World
{
    /// <summary>Builds a set and moves people about it. Knows nothing about the story.</summary>
    public class StageView : MonoBehaviour
    {
        private const float BodyRadius = 0.3f;

        // Things people walk over, under or through.
        private static readonly HashSet<string> Passable = new HashSet<string>
        {
            "rail", "grass", "oil_pool", "bowling_lane", "ladder", "flame", "grave", "chandelier", "mine_frame", "bedroll",
            "bush", "dynamite", "bowling_pin", "bucket", "school_shell", "staircase", "lamp", "pickaxe", "shovel", "stake",
            "timber", "canteen", "ore", "drill_pipe", "bundle", "book"
        };

        [SerializeField] private ArtLibrary art;
        [SerializeField] private TextAsset setFile;

        private readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
        private readonly Dictionary<string, Figure> cast = new Dictionary<string, Figure>();
        private readonly List<Bounds> solids = new List<Bounds>();
        private readonly List<GameObject> props = new List<GameObject>();
        private readonly List<Transform> markers = new List<Transform>();
        private readonly List<Light> flames = new List<Light>();
        private Dictionary<string, StageSet> sets;
        private Transform root;
        private Light sun;
        private Vector3 knock;

        public Transform Root => root;
        public StageHazards Hazards { get; private set; }

        private void Awake() => Hazards = gameObject.AddComponent<StageHazards>();

        public ArtLibrary Art => art;
        public StageSet Current { get; private set; }
        public string PlayerId { get; private set; }
        public Figure Player => PlayerId != null && cast.TryGetValue(PlayerId, out Figure figure) ? figure : null;
        public IReadOnlyDictionary<string, StageSet> Sets => sets ??= StageSet.ParseAll(setFile.text);

        public void Place(string setId)
        {
            if (!Sets.TryGetValue(setId, out StageSet set)) throw new ArgumentException($"No set '{setId}'.");
            Current = set;
            Clear();
            root = new GameObject("Set " + setId).transform;

            Camera.main.clearFlags = CameraClearFlags.SolidColor;
            Camera.main.backgroundColor = set.Sky;
            if (sun == null) sun = FindAnyObjectByType<Light>();
            sun.color = set.Sun;
            sun.intensity = set.Light;
            sun.transform.rotation = Quaternion.Euler(set.SunHeight, -35, 0);
            RenderSettings.reflectionIntensity = 0.15f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(set.Sky, Color.white, 0.45f) * set.Ambient;

            Box(new Vector3(0, -0.5f, 0), new Vector3(160, 1, 160), set.Ground, 0);
            foreach (BoxDef box in set.Boxes)
            {
                GameObject made = Box(box.position + Vector3.up * box.size.y / 2, box.size, box.color, box.turn);
                if (box.size.y > 0.5f && box.position.y < 1f) solids.Add(made.GetComponent<Renderer>().bounds);
            }
            foreach (PropDef prop in set.Props) AddProp(prop);
            foreach (LampDef lamp in set.Lamps) AddLight(lamp.position, lamp.range, lamp.power, new Color(1f, 0.78f, 0.5f));
        }

        /// <summary>Removes the set and everyone on it.</summary>
        public void Clear()
        {
            Hazards.Clear();
            props.Clear();
            markers.Clear();
            knock = Vector3.zero;
            if (root != null) Object.Destroy(root.gameObject);
            root = null;
            cast.Clear();
            solids.Clear();
            flames.Clear();
            PlayerId = null;
        }

        /// <summary>Plain daylight, for the land map.</summary>
        public void LightMap()
        {
            sun.color = Color.white;
            sun.intensity = 1.1f;
            RenderSettings.ambientLight = Color.white * 0.6f;
        }

        /// <summary>What the camera should look at: the player, leaning toward whoever is speaking.</summary>
        public Vector3 Focus(string speaker)
        {
            if (Player == null)
            {
                Vector3 sum = Vector3.zero;
                foreach (Figure figure in cast.Values) sum += figure.transform.position;
                return cast.Count > 0 ? sum / cast.Count : Vector3.zero;
            }
            Vector3 focus = Player.transform.position;
            if (speaker != null && cast.TryGetValue(speaker, out Figure other) && Vector3.Distance(other.transform.position, focus) < 9)
                focus = Vector3.Lerp(focus, other.transform.position, 0.45f);
            return focus;
        }

        public void AddProp(PropDef prop)
        {
            GameObject made = art.Spawn(prop.model, root);
            made.transform.SetPositionAndRotation(prop.position, Quaternion.Euler(0, prop.turn, 0));
            made.transform.localScale = Vector3.one * prop.scale;
            props.Add(made);
            if (Passable.Contains(prop.model) || prop.position.y > 1f) return;
            solids.Add(BoundsOf(made));
        }

        private static Bounds BoundsOf(GameObject made)
        {
            Renderer[] parts = made.GetComponentsInChildren<Renderer>();
            Bounds bounds = parts[0].bounds;
            foreach (Renderer part in parts) bounds.Encapsulate(part.bounds);
            return bounds;
        }

        public Vector3 Anchor(string id) => Current.Anchors.TryGetValue(id, out Vector3 position)
            ? position : throw new ArgumentException($"Set '{Current.Id}' has no place '{id}'.");

        public bool IsFree(Vector3 point)
        {
            foreach (Bounds solid in solids)
                if (point.x > solid.min.x && point.x < solid.max.x && point.z > solid.min.z && point.z < solid.max.z) return false;
            return true;
        }

        /// <summary>A point someone could walk to, or the nearest place to it inside the walls.</summary>
        public Vector3 Clamp(Vector3 point) => new Vector3(
            Mathf.Clamp(point.x, Current.Bounds.xMin, Current.Bounds.xMax), 0, Mathf.Clamp(point.z, Current.Bounds.yMin, Current.Bounds.yMax));

        // --- Things to pick up and use ---

        /// <summary>The model already standing by a place, or else a new one put there.</summary>
        public GameObject Thing(string model, string anchor)
        {
            Vector3 place = Anchor(anchor);
            GameObject best = null;
            foreach (GameObject prop in props)
                if (prop.name == model && Flat(prop.transform.position - place) < 2.2f
                    && (best == null || Flat(prop.transform.position - place) < Flat(best.transform.position - place))) best = prop;
            if (best != null) props.Remove(best);
            else
            {
                best = art.Spawn(model, root);
                best.transform.position = place;
            }
            return best;
        }

        /// <summary>Leaves something standing at a place.</summary>
        public void PutDown(GameObject thing, string anchor)
        {
            thing.transform.SetPositionAndRotation(Anchor(anchor) + new Vector3(0.35f, 0, 0.35f), Quaternion.Euler(0, 180, 0));
            props.Add(thing);
        }

        /// <summary>Takes away every prop of one kind, such as dynamite once it has gone off.</summary>
        public void RemoveProps(string model)
        {
            foreach (GameObject prop in props) if (prop.name == model) Object.Destroy(prop);
            props.RemoveAll(p => p.name == model);
        }

        public GameObject Copy(GameObject thing)
        {
            GameObject made = Object.Instantiate(thing, root);
            made.name = thing.name;
            return made;
        }

        /// <summary>A dark patch on the ground under something falling.</summary>
        public GameObject Shadow(Vector3 place)
        {
            GameObject shadow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(shadow.GetComponent<Collider>());
            shadow.transform.SetParent(root, false);
            shadow.transform.position = place + Vector3.up * 0.03f;
            shadow.GetComponent<Renderer>().sharedMaterial = Plain(new Color(0.42f, 0.06f, 0.03f));
            return shadow;
        }

        private static float Flat(Vector3 gap) => new Vector2(gap.x, gap.z).magnitude;

        // --- People ---

        public void Show(string who, string anchor, string model)
        {
            Hide(who);
            Figure figure = Figure.Spawn(art, model, root, Anchor(anchor));
            cast.Add(who, figure);
        }

        /// <summary>The model someone on stage is using, or null.</summary>
        public string ModelOf(string who) => cast.TryGetValue(who, out Figure figure) ? figure.name : null;

        public void Hide(string who)
        {
            if (!cast.TryGetValue(who, out Figure figure)) return;
            Object.Destroy(figure.gameObject);
            cast.Remove(who);
            if (PlayerId == who) PlayerId = null;
        }

        public void SetPlayer(string who, bool limping)
        {
            PlayerId = who;
            Find(who).Limping = limping;
        }

        public Figure Find(string who) => cast.TryGetValue(who, out Figure figure)
            ? figure : throw new ArgumentException($"'{who}' is not on stage.");

        /// <summary>The speaker turns to whoever they are most likely addressing.</summary>
        public void Speak(string who)
        {
            if (who == null || !cast.TryGetValue(who, out Figure speaker)) return;
            speaker.Talk();
            Figure listener = speaker == Player ? Nearest(speaker) : Player;
            if (listener == null || speaker.WalkTarget != null) return;
            speaker.Face(listener.transform.position);
            if (listener.WalkTarget == null) listener.Face(speaker.transform.position);
        }

        private Figure Nearest(Figure from)
        {
            Figure best = null;
            foreach (Figure other in cast.Values)
                if (other != from && (best == null || Distance(from, other) < Distance(from, best))) best = other;
            return best;
        }

        private static float Distance(Figure a, Figure b) => (a.transform.position - b.transform.position).sqrMagnitude;

        /// <summary>Moves the player, sliding along anything solid.</summary>
        /// <param name="speed">Metres a second.</param>
        public void MovePlayer(Vector2 input, float speed, float seconds)
        {
            Figure player = Player;
            if (player == null || input.sqrMagnitude < 0.02f) return;
            player.Stop();
            Vector3 step = Vector3.ClampMagnitude(new Vector3(input.x, 0, input.y), 1) * (speed * seconds);
            player.Face(player.transform.position + step * 100);
            Shift(step);
        }

        /// <summary>Being thrown back by something, and not in control.</summary>
        public bool Knocked => knock.sqrMagnitude > 0.5f;

        public void Knock(Vector3 from)
        {
            Vector3 away = Player.transform.position - from;
            away.y = 0;
            if (away.sqrMagnitude < 0.01f) away = Vector3.back;
            Player.Stop();
            knock = away.normalized * 7;
        }

        private void Shift(Vector3 step)
        {
            Figure player = Player;
            Vector3 position = player.transform.position;
            Vector3 alongX = position + new Vector3(step.x, 0, 0);
            if (CanStand(alongX, position)) position = alongX;
            Vector3 alongZ = position + new Vector3(0, 0, step.z);
            if (CanStand(alongZ, position)) position = alongZ;
            Rect bounds = Current.Bounds;
            position.x = Mathf.Clamp(position.x, bounds.xMin, bounds.xMax);
            position.z = Mathf.Clamp(position.z, bounds.yMin, bounds.yMax);
            player.transform.position = position;
        }

        private bool CanStand(Vector3 to, Vector3 from)
        {
            foreach (Bounds solid in solids)
            {
                Bounds grown = solid;
                grown.Expand(new Vector3(BodyRadius * 2, 100, BodyRadius * 2));
                // Someone who starts inside must be able to walk out.
                if (grown.Contains(to) && !grown.Contains(from)) return false;
            }
            return true;
        }

        public float PlayerDistance(string anchor) => Flat(Player.transform.position - Anchor(anchor));

        /// <summary>Marks places on the ground: bright for what the story needs, pale for things to look at.</summary>
        public void ShowMarkers(IEnumerable<(string anchor, bool needed)> places)
        {
            int used = 0;
            foreach ((string anchor, bool needed) in places)
            {
                if (used == markers.Count) markers.Add(Box(Vector3.zero, new Vector3(0.6f, 0.03f, 0.6f), Color.white, 45).transform);
                Transform marker = markers[used++];
                marker.gameObject.SetActive(true);
                marker.position = Anchor(anchor) + Vector3.up * 0.02f;
                float size = (needed ? 0.62f : 0.32f) + 0.05f * Mathf.Sin(Time.time * 4);
                marker.localScale = new Vector3(size, 0.03f, size);
                marker.GetComponent<Renderer>().sharedMaterial = Plain(needed ? new Color(1f, 0.82f, 0.3f) : new Color(0.85f, 0.83f, 0.76f));
            }
            for (int i = used; i < markers.Count; i++) markers[i].gameObject.SetActive(false);
        }

        // --- Effects ---

        public void Fire(string anchor)
        {
            for (int i = 0; i < 6; i++)
            {
                GameObject flame = art.Spawn("flame", root);
                float angle = i * 1.05f;
                flame.transform.position = Anchor(anchor) + (i == 0 ? Vector3.zero : new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * 0.8f);
                flame.transform.localScale = Vector3.one * (i == 0 ? 1.7f : 0.7f + 0.12f * i);
                flame.AddComponent<Flicker>().Phase = i * 7.3f;
            }
            flames.Add(AddLight(Anchor(anchor) + Vector3.up * 3, 30, 40, new Color(1f, 0.5f, 0.15f)));
        }

        public void PutOutFires()
        {
            foreach (Flicker flame in root.GetComponentsInChildren<Flicker>()) Object.Destroy(flame.gameObject);
            foreach (Light light in flames) light.enabled = false;
            flames.Clear();
        }

        private void Update()
        {
            if (Player != null && knock != Vector3.zero)
            {
                Shift(knock * Time.deltaTime);
                knock = Vector3.MoveTowards(knock, Vector3.zero, 18 * Time.deltaTime);
            }
            foreach (Light light in flames) light.intensity = 34 + Mathf.PerlinNoise(Time.time * 6, 0) * 14;
        }

        private Light AddLight(Vector3 position, float range, float power, Color color)
        {
            var light = new GameObject("Lamp").AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.position = position;
            light.type = LightType.Point;
            light.range = range;
            light.intensity = power;
            light.color = color;
            return light;
        }

        private GameObject Box(Vector3 centre, Vector3 size, Color color, float turn)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(box.GetComponent<BoxCollider>());
            box.transform.SetParent(root, false);
            box.transform.SetPositionAndRotation(centre, Quaternion.Euler(0, turn, 0));
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = Plain(color);
            return box;
        }

        private Material Plain(Color color)
        {
            if (materials.TryGetValue(color, out Material material)) return material;
            material = new Material(art.Plain) { color = color };
            materials.Add(color, material);
            return material;
        }

        private void OnDestroy()
        {
            foreach (Material material in materials.Values) Destroy(material);
        }
    }

    /// <summary>Makes a flame model waver.</summary>
    public class Flicker : MonoBehaviour
    {
        private Vector3 size;

        public float Phase { get; set; }

        private void Start() => size = transform.localScale;

        private void Update()
        {
            float a = Mathf.PerlinNoise(Time.time * 5, Phase), b = Mathf.PerlinNoise(Time.time * 7, Phase + 5);
            transform.localScale = new Vector3(size.x * (0.8f + a * 0.4f), size.y * (0.7f + b * 0.7f), size.z * (0.8f + a * 0.4f));
            transform.Rotate(0, 60 * Time.deltaTime, 0);
        }
    }
}
