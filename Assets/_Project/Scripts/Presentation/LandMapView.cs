using System.Collections.Generic;
using Oil.Simulation;
using Oil.World;
using UnityEngine;

namespace Oil.Presentation
{
    /// <summary>The land map: one block per cell and a derrick per well. Shows state, never owns it.</summary>
    public class LandMapView : MonoBehaviour
    {
        private const float BlockHeight = 0.3f;

        private static readonly Color Unowned = new Color(0.66f, 0.55f, 0.38f);
        private static readonly Color UnownedAlternate = new Color(0.58f, 0.48f, 0.33f);
        private static readonly Color Owned = new Color(0.36f, 0.52f, 0.62f);
        private static readonly Color Holdout = new Color(0.45f, 0.53f, 0.33f);
        private static readonly Color Unknown = new Color(0.40f, 0.42f, 0.46f);
        private static readonly Color PoorOil = new Color(0.86f, 0.80f, 0.68f);
        private static readonly Color RichOil = new Color(0.07f, 0.05f, 0.04f);
        private const int OilShades = 8;
        private const int RichBarrels = 8000;

        [SerializeField] private Material baseMaterial;

        private readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
        private readonly Dictionary<(int x, int y), GameObject> derricks = new Dictionary<(int x, int y), GameObject>();
        private ArtLibrary art;
        private FieldReplay replay;
        private Transform pipeline;
        private Renderer[] cells;
        private Transform marker;
        private LandGame game;

        public bool Underground { get; set; }

        /// <param name="past">If given, shows the field's history under everyone's land instead of the present.</param>
        public void Build(LandGame landGame, ArtLibrary models, FieldReplay past = null)
        {
            game = landGame;
            art = models;
            replay = past;
            Underground = past != null;
            cells = new Renderer[LandMap.Width * LandMap.Height];
            for (int y = 0; y < LandMap.Height; y++)
            {
                for (int x = 0; x < LandMap.Width; x++)
                {
                    TractDef tract = game.Map.At(x, y);
                    // Wider gaps between cells of different tracts read as property lines.
                    float left = Gap(tract, x - 1, y), right = Gap(tract, x + 1, y);
                    float near = Gap(tract, x, y - 1), far = Gap(tract, x, y + 1);
                    Transform block = Block("Cell " + x + "," + y, new Vector3(1 - left - right, BlockHeight, 1 - near - far));
                    block.position = CellCentre(x, y) + new Vector3((left - right) / 2, BlockHeight / 2, (near - far) / 2);
                    cells[y * LandMap.Width + x] = block.GetComponent<Renderer>();
                }
            }
            foreach (TractDef tract in game.Map.Tracts)
            {
                if (tract.sale == SaleKind.ListedPrice) continue;
                PlaceModel("house", tract.x + tract.width - 1, tract.y + tract.height - 1, 0.11f);
            }
            marker = Block("Selection", new Vector3(0.35f, 0.35f, 0.35f));
            marker.GetComponent<Renderer>().sharedMaterial = Tinted(new Color(1f, 0.82f, 0.15f));
            marker.gameObject.SetActive(replay == null);
            Refresh();
        }

        public void Refresh()
        {
            for (int y = 0; y < LandMap.Height; y++)
            {
                for (int x = 0; x < LandMap.Width; x++)
                {
                    Transform block = cells[y * LandMap.Width + x].transform;
                    float height = BlockHeight * CellHeight(x, y);
                    block.localScale = new Vector3(block.localScale.x, height, block.localScale.z);
                    block.position = new Vector3(block.position.x, height / 2, block.position.z);
                    cells[y * LandMap.Width + x].sharedMaterial = Tinted(CellColor(x, y));
                }
            }

            if (replay != null)
            {
                foreach ((int x, int y) in replay.ActiveWells()) ShowWell(x, y, false);
                return;
            }
            foreach (WellState well in game.State.wells) ShowWell(well.x, well.y, well.capped);
            if (game.State.pipelineBuilt && pipeline == null)
            {
                pipeline = Block("Pipeline", new Vector3(0.16f, 0.16f, LandMap.Height / 2f + 3));
                pipeline.position = new Vector3(0, BlockHeight + 0.1f, -(LandMap.Height / 2f + 3) / 2);
                pipeline.GetComponent<Renderer>().sharedMaterial = Tinted(new Color(0.25f, 0.25f, 0.27f));
            }
        }

        private void ShowWell(int x, int y, bool capped)
        {
            string model = capped ? "barrel" : "derrick";
            if (derricks.TryGetValue((x, y), out GameObject shown))
            {
                if (shown.name == model) return;
                Destroy(shown);
            }
            derricks[(x, y)] = PlaceModel(model, x, y, capped ? 0.5f : 0.15f);
        }

        private GameObject PlaceModel(string model, int x, int y, float scale)
        {
            GameObject made = art.Spawn(model, transform);
            made.transform.position = CellCentre(x, y) + Vector3.up * BlockHeight;
            made.transform.rotation = Quaternion.Euler(0, 180, 0);
            made.transform.localScale = Vector3.one * scale;
            return made;
        }

        public void ShowSelection(int x, int y)
        {
            float height = game.WellAt(x, y) != null ? 2.5f : 0.7f;
            marker.position = CellCentre(x, y) + Vector3.up * height;
        }

        public static bool TryGetCell(Ray ray, out int x, out int y)
        {
            x = y = 0;
            var top = new Plane(Vector3.up, Vector3.up * BlockHeight);
            if (!top.Raycast(ray, out float distance)) return false;
            Vector3 point = ray.GetPoint(distance);
            x = Mathf.FloorToInt(point.x + LandMap.Width / 2f);
            y = Mathf.FloorToInt(point.z + LandMap.Height / 2f);
            return x >= 0 && y >= 0 && x < LandMap.Width && y < LandMap.Height;
        }

        public static Vector3 CellCentre(int x, int y) =>
            new Vector3(x + 0.5f - LandMap.Width / 2f, 0f, y + 0.5f - LandMap.Height / 2f);

        private float Gap(TractDef tract, int x, int y) => game.Map.At(x, y) == tract ? 0.02f : 0.09f;

        /// <summary>How rich a cell is, or -1 if the player does not know. The holdout can never be
        /// surveyed, so nothing during play shows it draining.</summary>
        private int OilShade(int x, int y)
        {
            if (replay == null && !game.TractState(game.Map.At(x, y)).surveyed) return -1;
            OilField field = replay != null ? replay.Field : game.State.field;
            return Mathf.Min(OilShades, field.BarrelsAt(x, y) * OilShades / RichBarrels);
        }

        // Height repeats what the colour says, for anyone who can't tell the shades apart.
        private float CellHeight(int x, int y)
        {
            int shade = Underground ? OilShade(x, y) : -1;
            return shade < 0 ? 1f : Mathf.Lerp(0.15f, 1f, shade / (float)OilShades);
        }

        private Color CellColor(int x, int y)
        {
            TractDef tract = game.Map.At(x, y);
            TractState state = game.TractState(tract);
            if (Underground)
            {
                int shade = OilShade(x, y);
                return shade < 0 ? Unknown : Color.Lerp(PoorOil, RichOil, shade / (float)OilShades);
            }
            if (state.owned) return Owned;
            if (tract.sale == SaleKind.Holdout) return Holdout;
            return (tract.x / 5 + tract.y / 4) % 2 == 0 ? Unowned : UnownedAlternate;
        }

        private Transform Block(string blockName, Vector3 size)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(block.GetComponent<BoxCollider>());
            block.name = blockName;
            block.transform.SetParent(transform, false);
            block.transform.localScale = size;
            return block.transform;
        }

        private Material Tinted(Color color)
        {
            if (!materials.TryGetValue(color, out Material material))
            {
                material = new Material(baseMaterial) { color = color };
                materials.Add(color, material);
            }
            return material;
        }

        private void OnDestroy()
        {
            foreach (Material material in materials.Values) Destroy(material);
        }
    }
}
