using System;
using System.Collections.Generic;

namespace Oil.Simulation
{
    public enum SaleKind
    {
        /// <summary>Sells at the asking price.</summary>
        ListedPrice,
        /// <summary>Has to be persuaded.</summary>
        Pitch,
        /// <summary>Will not sell.</summary>
        Holdout
    }

    [Serializable]
    public class TractDef
    {
        public string id;
        /// <summary>Name-table id of the owner. Never a display name.</summary>
        public string ownerId;
        public int x;
        public int y;
        public int width;
        public int height;
        public int askingDollars;
        public SaleKind sale;

        public bool Contains(int cellX, int cellY) =>
            cellX >= x && cellY >= y && cellX < x + width && cellY < y + height;
    }

    /// <summary>The fixed layout of properties.</summary>
    public class LandMap
    {
        public const int Width = 24;
        public const int Height = 16;

        public IReadOnlyList<TractDef> Tracts { get; }
        public TractDef Holdout { get; }

        public LandMap(IReadOnlyList<TractDef> tracts)
        {
            Tracts = tracts;
            foreach (TractDef tract in tracts)
                if (tract.sale == SaleKind.Holdout) Holdout = tract;
            if (Holdout == null) throw new ArgumentException("The map needs a holdout tract.");
        }

        public TractDef At(int x, int y)
        {
            foreach (TractDef tract in Tracts)
                if (tract.Contains(x, y)) return tract;
            return null;
        }

        public TractDef Get(string id)
        {
            foreach (TractDef tract in Tracts)
                if (tract.id == id) return tract;
            throw new KeyNotFoundException($"No tract '{id}'.");
        }
    }
}
