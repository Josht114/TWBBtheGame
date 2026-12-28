using Ink.UnityIntegration;
using UnityEngine;

namespace Oil.Core
{
    /// <summary>One chapter: a stable id used in saves, a title, and its story.</summary>
    [CreateAssetMenu(menuName = "Oil/Chapter")]
    public class ChapterDef : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string title;
        [SerializeField] private InkFile story;

        public string Id => id;
        public string Title => title;
        public string StoryJson => story.storyJson;
    }
}
