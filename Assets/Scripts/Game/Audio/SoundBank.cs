using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Okey.Game
{
    internal static class SoundBank
    {
        sealed class ClipGroup
        {
            public AudioClip[] clips;
            public int last = -1;
        }

        static readonly Dictionary<(string, string), ClipGroup> groups = new();

        static ClipGroup Group(string folder, string prefix)
        {
            if (!groups.TryGetValue((folder, prefix), out var group))
            {
                groups[(folder, prefix)] = group = new ClipGroup
                {
                    clips = Resources.LoadAll<AudioClip>(folder)
                        .Where(c => c && c.name.StartsWith(prefix, StringComparison.Ordinal))
                        .OrderBy(c => c.name, StringComparer.Ordinal).ToArray()
                };
            }
            return group;
        }

        public static bool Has(string folder, string prefix) => Group(folder, prefix).clips.Length > 0;

        public static AudioClip Pick(string folder, string prefix)
        {
            var group = Group(folder, prefix);
            int count = group.clips.Length;
            if (count == 0) return null;
            if (count == 1) return group.clips[0];

            // Önceki seçimin dizinini atla.
            int index = UnityEngine.Random.Range(0, group.last < 0 ? count : count - 1);
            if (group.last >= 0 && index >= group.last) index++;
            group.last = index;
            return group.clips[index];
        }
    }
}
