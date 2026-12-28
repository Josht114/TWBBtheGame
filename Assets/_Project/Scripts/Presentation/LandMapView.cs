using System.Collections.Generic;
using Oil.Simulation;
using UnityEngine;

namespace Oil.Presentation
{
    /// <summary>Grey-box map: one block per cell and a post per well. Shows state, never owns it.</summary>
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
        private readonly Dictionary<WellState, Transform> posts = new Dictionary<WellState, Transform>();
        private Renderer[] cells;
        private Transform marker;
        private LandGame game;

        public bool Underground { get; set; }

        public void Build(LandGame landGame)
        {
            game = landGame;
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
            marker = Block("Selection", new Vector3(0.35f, 0.35f, 0.35f));
            marker.GetComponent<Renderer>().sharedMaterial = Tinted(new Color(1f, 0.82f, 0.15f));
            Refresh();
        }

        public void Refresh()
        {
            for (int y = 0; y < LandMap.Height; y++)
                for (int x = 0; x < LandMap.Width; x++)
                    cells[y * LandMap.Width + x].sharedMaterial = Tinted(CellColor(x, y));

            foreach (WellState well in game.State.wells)
            {
                if (!posts.TryGetValue(well, out Transform post))
                {
                    post = Block("Well", Vector3.one);
                    posts.Add(well, post);
                }
                float height = well.capped ? 0.4f : 1.8f;
                post.localScale = new Vector3(0.28f, height, 0.28f);
                post.position = CellCentre(well.x, well.y) + Vector3.up * (BlockHeight + height / 2);
                post.GetComponent<Renderer>().sharedMaterial =
                    Tinted(well.capped ? new Color(0.5f, 0.5f, 0.5f) : new Color(0.30f, 0.16f, 0.09f));
            }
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

        private Color CellColor(int x, int y)
        {
            TractDef tract = game.Map.At(x, y);
            TractState state = game.TractState(tract);
            if (Underground)
            {
                // The holdout can never be surveyed, so nothing here shows it draining.
                if (!state.surveyed) return Unknown;
                int shade = Mathf.Min(OilShades, game.State.field.BarrelsAt(x, y) * OilShades / RichBarrels);
                return Color.Lerp(PoorOil, RichOil, shade / (float)OilShades);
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
