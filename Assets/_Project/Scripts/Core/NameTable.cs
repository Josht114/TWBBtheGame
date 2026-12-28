using System;
using System.Collections.Generic;
using UnityEngine;

namespace Oil.Core
{
    /// <summary>
    /// The only place character, place and company names are written.
    /// Code and dialogue refer to neutral ids, so a rename is a single edit.
    /// </summary>
    [CreateAssetMenu(menuName = "Oil/Name Table")]
    public class NameTable : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string id;
            public string displayName;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        public IReadOnlyList<Entry> Entries => entries;

        public string Get(string id)
        {
            foreach (Entry entry in entries)
                if (entry.id == id) return entry.displayName;
            throw new KeyNotFoundException($"No name defined for id '{id}'.");
        }
    }
}
