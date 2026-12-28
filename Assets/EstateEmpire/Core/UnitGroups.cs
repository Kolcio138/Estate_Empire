using System.Collections.Generic;
using System.Linq;

namespace EstateEmpire.Core
{
    /// <summary>
    /// Groups of apartments that share settings. An apartment is in at most one group, and a
    /// group disappears when its last apartment leaves. Group 0 means none.
    /// </summary>
    public partial class Tenancy
    {
        private readonly Dictionary<int, int> groupOf = new Dictionary<int, int>(); // apartment to group
        private readonly Dictionary<int, bool> autoRepair = new Dictionary<int, bool>(); // one per group

        public List<int> Groups => autoRepair.Keys.OrderBy(g => g).ToList();
        public int GroupOf(int id) => groupOf.TryGetValue(id, out int g) ? g : 0;
        public List<int> Members(int group) =>
            groupOf.Where(m => m.Value == group).Select(m => m.Key).OrderBy(i => i).ToList();

        /// <summary>An empty group, ready for apartments to be added.</summary>
        public int NewGroup()
        {
            int group = 1;
            while (autoRepair.ContainsKey(group)) group++;
            autoRepair[group] = false;
            return group;
        }

        public void NewGroup(int id) => SetGroup(id, NewGroup());

        public void DeleteGroup(int group)
        {
            foreach (int id in Members(group)) groupOf.Remove(id);
            autoRepair.Remove(group);
        }

        /// <summary>keep is a group still being filled, which may be empty.</summary>
        public void RemoveEmptyGroups(int keep = 0)
        {
            foreach (int empty in Groups.Where(g => g != keep && Members(g).Count == 0))
                autoRepair.Remove(empty);
        }

        /// <summary>Moves the apartment to an existing group, or out of any with 0.</summary>
        public void SetGroup(int id, int group)
        {
            if (group != 0 && !autoRepair.ContainsKey(group)) return;
            int old = GroupOf(id);
            if (group == 0) groupOf.Remove(id);
            else groupOf[id] = group;
            if (old != 0 && old != group && Members(old).Count == 0) autoRepair.Remove(old);
        }

        public bool AutoRepairOn(int group) => autoRepair.TryGetValue(group, out bool on) && on;
        public bool AutoRepairs(int id) => AutoRepairOn(GroupOf(id));

        public void SetAutoRepair(int group, bool on)
        {
            if (autoRepair.ContainsKey(group)) autoRepair[group] = on;
        }
    }
}
