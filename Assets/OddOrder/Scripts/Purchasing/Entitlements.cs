using System;
using System.Collections.Generic;

namespace OddOrder
{
    /// <summary>
    /// What the player owns. Only <see cref="PurchaseService"/> writes to it, and only from answers the store gave.
    /// A cached copy of the real store's answer is saved so purchases work offline; it is replaced whenever the
    /// store answers again. The development mock store never touches the saved copy.
    /// </summary>
    public static class Entitlements
    {
        private static readonly HashSet<string> owned = new HashSet<string>();

        /// <summary>Raised whenever the owned set changes.</summary>
        public static event Action Changed;

        public static bool IsOwned(string productId) => !string.IsNullOrEmpty(productId) && owned.Contains(productId);

        public static IReadOnlyCollection<string> All => owned;

        /// <summary>Loads the offline cache written by earlier real store answers.</summary>
        internal static void LoadCache()
        {
            owned.Clear();
            foreach (string id in SaveSystem.Data.ownedProducts)
                if (!string.IsNullOrEmpty(id)) owned.Add(id);
            Changed?.Invoke();
        }

        /// <summary>Forgets everything in memory (the saved cache is untouched).</summary>
        internal static void ClearMemory()
        {
            if (owned.Count == 0) return;
            owned.Clear();
            Changed?.Invoke();
        }

        /// <summary>Adds one confirmed purchase. Returns true when it was new.</summary>
        internal static bool Grant(string productId, bool persist)
        {
            if (string.IsNullOrEmpty(productId)) return false;
            bool added = owned.Add(productId);
            if (persist && added) SaveCache();
            if (added) Changed?.Invoke();
            return added;
        }

        /// <summary>
        /// Makes the owned set exactly what the store reported (plus anything confirmed earlier this session).
        /// Returns the IDs that were removed, for example after a refund.
        /// </summary>
        internal static List<string> ReplaceWith(IEnumerable<string> storeOwned, IEnumerable<string> alsoKeep, bool persist)
        {
            var next = new HashSet<string>();
            if (storeOwned != null) foreach (string id in storeOwned) if (!string.IsNullOrEmpty(id)) next.Add(id);
            if (alsoKeep != null) foreach (string id in alsoKeep) if (!string.IsNullOrEmpty(id)) next.Add(id);

            var removed = new List<string>();
            foreach (string id in owned) if (!next.Contains(id)) removed.Add(id);
            bool changed = removed.Count > 0;
            foreach (string id in next) if (!owned.Contains(id)) changed = true;

            owned.Clear();
            foreach (string id in next) owned.Add(id);
            if (persist && changed) SaveCache();
            if (changed) Changed?.Invoke();
            return removed;
        }

        private static void SaveCache()
        {
            var list = new List<string>(owned);
            list.Sort(StringComparer.Ordinal);
            SaveSystem.Data.ownedProducts = list;
            SaveSystem.Save();
        }
    }
}
