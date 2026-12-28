using System.Collections.Generic;
using UnityEngine;

namespace Oil.Core
{
    /// <summary>All chapters in play order. The first entry starts a new game.</summary>
    [CreateAssetMenu(menuName = "Oil/Chapter Catalog")]
    public class ChapterCatalog : ScriptableObject
    {
        [SerializeField] private List<ChapterDef> chapters = new List<ChapterDef>();

        public IReadOnlyList<ChapterDef> Chapters => chapters;
        public ChapterDef First => chapters[0];

        /// <summary>The chapter after this one, or null at the end.</summary>
        public ChapterDef After(ChapterDef chapter)
        {
            int next = chapters.IndexOf(chapter) + 1;
            return next < chapters.Count ? chapters[next] : null;
        }

        public bool TryGet(string id, out ChapterDef chapter)
        {
            chapter = chapters.Find(c => c.Id == id);
            return chapter != null;
        }
    }
}
