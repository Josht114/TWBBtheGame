using UnityEngine;

namespace Oil.Core
{
    /// <summary>One chapter: a stable id used in saves, a title, and the scene to load.</summary>
    [CreateAssetMenu(menuName = "Oil/Chapter")]
    public class ChapterDef : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string title;
        [SerializeField] private string sceneName;

        public string Id => id;
        public string Title => title;
        public string SceneName => sceneName;
    }
}
