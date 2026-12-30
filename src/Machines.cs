using System;
using System.Collections.Generic;

namespace BugBottleneck
{
    public enum State { Working, NoInput, Full, NoPower }

    // What the production machines of a factory are doing right now, read with the game's own rules for starting a cycle.
    public static class Machines
    {
        // products: what the machine makes, null for a lab doing research. power: share of demand its network meets.
        public delegate void Visit(int[] products, State state, List<int> missing, double power);

        static readonly List<int> missing = new List<int>();

        // As AssemblerComponent and LabComponent decide it: a finished cycle that cannot be put out keeps its full time;
        // otherwise a stopped machine waits for the inputs that do not cover one cycle.
        public static State Of(bool replicating, int time, int timeSpend, int[] requires, int[] counts, int[] served, double power, List<int> missing)
        {
            missing.Clear();
            if (power < 0.1) return State.NoPower;
            if (replicating) return State.Working;
            if (time >= timeSpend) return State.Full;
            for (int i = 0; i < counts.Length && i < served.Length; i++)
                if (counts[i] > 0 && (served[i] < counts[i] || served[i] == 0)) missing.Add(requires[i]);
            return missing.Count > 0 ? State.NoInput : State.Working;
        }

        public static void Each(PlanetFactory factory, Visit visit)
        {
            var system = factory?.factorySystem;
            var power = factory?.powerSystem;
            if (system?.assemblerPool == null || power?.consumerPool == null || power.networkServes == null) return;
            double Serve(int pcId)
            {
                int net = pcId > 0 && pcId < power.consumerPool.Length ? power.consumerPool[pcId].networkId : 0;
                return net > 0 && net < power.networkServes.Length ? power.networkServes[net] : 0;
            }
            int count = Math.Min(system.assemblerCursor, system.assemblerPool.Length);
            for (int i = 1; i < count; i++)
            {
                ref AssemblerComponent a = ref system.assemblerPool[i];
                var r = a.recipeExecuteData;
                if (a.id != i || a.recipeId <= 0 || r == null || a.served == null) continue;
                double serve = Serve(a.pcId);
                visit(r.products, Of(a.replicating, a.time, r.timeSpend, r.requires, r.requireCounts, a.served, serve, missing), missing, serve);
            }
            if (system.labPool == null) return;
            count = Math.Min(system.labCursor, system.labPool.Length);
            for (int i = 1; i < count; i++)
            {
                ref LabComponent l = ref system.labPool[i];
                if (l.id != i) continue;
                double serve = Serve(l.pcId);
                if (l.matrixMode)
                {
                    var r = l.recipeExecuteData;
                    if (r != null && l.served != null) visit(r.products, Of(l.replicating, l.time, r.timeSpend, r.requires, r.requireCounts, l.served, serve, missing), missing, serve);
                }
                else if (l.researchMode && l.techId > 0 && l.matrixServed != null)
                    visit(null, Of(l.replicating, 0, 1, LabComponent.matrixIds, LabComponent.matrixPoints, l.matrixServed, serve, missing), missing, serve);
            }
        }

        // The largest entries first, as "name count, name count".
        public static string Top(Dictionary<int, int> counts, int max, Func<int, string> name)
        {
            var list = new List<KeyValuePair<int, int>>(counts);
            list.Sort((a, b) => b.Value != a.Value ? b.Value.CompareTo(a.Value) : a.Key.CompareTo(b.Key));
            string text = string.Join(", ", list.GetRange(0, Math.Min(max, list.Count)).ConvertAll(kv => name(kv.Key) + " " + kv.Value).ToArray());
            return list.Count > max ? text + " …" : text;
        }

        public static void Count(Dictionary<int, int> counts, int id) => counts[id] = (counts.TryGetValue(id, out int n) ? n : 0) + 1;
    }
}
