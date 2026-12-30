using System;
using System.Collections.Generic;
using System.Linq;

namespace BugBottleneck
{
    public enum Cause { None, Input, TooFew, Delivery, Power, SourceLimit, Source, NotMade, Loop }

    // Everything that makes one item, over all planets. Rates are per minute.
    public class Maker
    {
        public int Total, Working, NoInput, Full, NoPower, Slow;  // Slow: runs on a network that meets less than 90% of its demand
        public double Made, Needed, Capacity;  // made in the last minute; needed if every consumer ran; made if every producer ran
        public readonly Dictionary<int, int> Missing = new Dictionary<int, int>(), IdlePlanets = new Dictionary<int, int>();
    }

    public class Link
    {
        public int Item, Parent, Next;  // Parent: the item whose machines wait for this one; Next: the input most of this item's machines wait for
        public Maker Maker;
        public Cause Cause;
        public bool Chosen;
        public double Effect;  // share of a chosen item's machines this link holds up
        public readonly List<int> Inputs = new List<int>();  // the inputs that are followed
        public bool IsBottleneck => Cause != Cause.Input && Cause != Cause.None;
    }

    public static class Chain
    {
        public const int MaxItems = 7;

        // "1101,1104" from the config file: known items only, each once, at most seven.
        public static List<int> ParseItems(string text, Func<int, bool> known) => (text ?? "").Split(',')
            .Select(s => int.TryParse(s.Trim(), out int id) ? id : 0).Where(id => id > 0 && known(id)).Distinct().Take(MaxItems).ToList();

        // Follows every input that machines wait for, from the chosen items back to the links that really limit them. The link
        // with the largest effect comes first, so an item that several others need is met on its most important way.
        public static List<Link> Walk(IList<int> items, Func<int, Maker> maker)
        {
            int maxLinks = 20 + 10 * items.Count;
            var links = new List<Link>();
            var index = new Dictionary<int, int>();
            var open = items.Select(i => new Link { Item = i, Effect = 1, Chosen = true }).ToList();
            while (open.Count > 0 && links.Count < maxLinks)
            {
                var link = open[0];
                foreach (var o in open) if (o.Effect > link.Effect) link = o;
                open.Remove(link);
                link.Maker = maker(link.Item);
                link.Cause = Judge(link.Maker, link.Chosen, out link.Next);
                index[link.Item] = links.Count;
                links.Add(link);
                if (link.Cause != Cause.Input) continue;
                foreach (var kv in link.Maker.Missing.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key))
                {
                    if (kv.Key != link.Next && kv.Value * 20 < link.Maker.Total) continue;  // under 5%: a machine between two deliveries
                    link.Inputs.Add(kv.Key);
                    double effect = link.Effect * Math.Min(1.0, kv.Value / (double)link.Maker.Total);
                    if (index.ContainsKey(kv.Key)) continue;
                    var known = open.Find(o => o.Item == kv.Key);
                    if (known == null) open.Add(known = new Link { Item = kv.Key });
                    if (effect > known.Effect) { known.Effect = effect; known.Parent = link.Item; }
                }
            }
            // A chosen item with enough output is still a bottleneck when another one's machines wait for it.
            foreach (var l in links)
                if (l.Cause == Cause.None && Waiting(links, l.Item) > 0) l.Cause = Cause.Delivery;
            MarkLoops(links, index);
            return links;
        }

        // Items that wait only for each other never reach a limiting link; the place where such a circle closes is the bottleneck.
        static void MarkLoops(List<Link> links, Dictionary<int, int> index)
        {
            var ends = new HashSet<int>(links.Where(l => l.Cause != Cause.Input).Select(l => l.Item));
            bool more = true;
            while (more)
            {
                more = false;
                foreach (var l in links)
                    if (!ends.Contains(l.Item) && l.Inputs.Any(i => !index.ContainsKey(i) || ends.Contains(i))) more = ends.Add(l.Item);
            }
            for (int i = 0; i < links.Count; i++)
                if (!ends.Contains(links[i].Item) && index[links[i].Next] <= i) links[i].Cause = Cause.Loop;
        }

        // The chosen items whose chain leads to this one.
        public static List<int> Affected(List<Link> links, int item)
        {
            var users = new HashSet<int> { item };
            bool more = true;
            while (more)
            {
                more = false;
                foreach (var l in links)
                    if (!users.Contains(l.Item) && l.Inputs.Any(users.Contains)) more = users.Add(l.Item);
            }
            return links.Where(l => l.Chosen && users.Contains(l.Item)).Select(l => l.Item).ToList();
        }

        // Machines in the chain that wait for this item.
        public static int Waiting(List<Link> links, int item) =>
            links.Where(l => l.Inputs.Contains(item)).Sum(l => l.Maker.Missing[item]);

        // first: an item the player chose; the others are items somebody is waiting for right now.
        public static Cause Judge(Maker m, bool first, out int next)
        {
            next = 0;
            bool enough = m.Made >= m.Needed * 0.98;
            if (m.Total == 0)
            {
                if (m.Made <= 0 && m.Capacity <= 0) return Cause.NotMade;
                if (enough) return first ? Cause.None : Cause.Delivery;
                return m.Made >= m.Capacity * 0.9 ? Cause.SourceLimit : Cause.Source;
            }
            if ((m.NoPower + m.Slow) * 2 > m.Total) return Cause.Power;
            if ((m.Total - m.Working) * 10 <= m.Total)  // nine in ten run: more output needs more machines
                return !enough ? Cause.TooFew : first ? Cause.None : Cause.Delivery;
            if (m.Full >= m.NoInput) return m.Full >= m.NoPower ? (first ? Cause.None : Cause.Delivery) : Cause.Power;
            if (m.NoPower > m.NoInput) return Cause.Power;
            int most = 0;
            foreach (var kv in m.Missing)
                if (kv.Value > most || (kv.Value == most && kv.Key < next)) { most = kv.Value; next = kv.Key; }
            return next > 0 ? Cause.Input : Cause.TooFew;
        }

        // Machines of all planets by product, in one pass; the rates come from the game's production statistics.
        public static Func<int, Maker> Read(GameData data)
        {
            var makers = new Dictionary<int, Maker>();
            Maker Get(int id)
            {
                if (!makers.TryGetValue(id, out var m)) makers[id] = m = new Maker();
                return m;
            }
            int count = Math.Min(data.factoryCount, data.factories.Length);
            for (int f = 0; f < count; f++)
            {
                var factory = data.factories[f];
                if (factory == null) continue;
                Machines.Each(factory, (products, state, missing, power) =>
                {
                    if (products == null) return;  // research makes no item
                    foreach (int id in products)
                    {
                        var m = Get(id);
                        m.Total++;
                        if (state == State.Working) { m.Working++; if (power < 0.9) m.Slow++; continue; }
                        if (state == State.Full) m.Full++; else if (state == State.NoPower) m.NoPower++; else m.NoInput++;
                        Machines.Count(m.IdlePlanets, factory.planetId);
                        foreach (int input in missing) Machines.Count(m.Missing, input);
                    }
                });
            }
            // The whole pool, not only the planets: More Mega Structure keeps its star assemblies behind them.
            foreach (var stat in data.statistics.production.factoryStatPool)
            {
                for (int i = 1; stat?.productPool != null && i < stat.productCursor && i < stat.productPool.Length; i++)
                {
                    var p = stat.productPool[i];
                    if (p == null || p.itemId <= 0) continue;
                    var m = Get(p.itemId);
                    m.Made += p.total[1];  // the last minute, as the statistics window shows it
                    m.Needed += Math.Max(p.refConsumeSpeed, p.total[8]);  // total[8]: really used in the last minute, also by what has no reference rate
                    m.Capacity += p.refProductSpeed;
                }
            }
            return Get;
        }

        const int MaxLines = 5;

        public static string Verdict(List<Link> links, Func<int, string> name)
        {
            var ends = links.FindAll(l => l.IsBottleneck);
            bool several = links.Count(l => l.Chosen) > 1;
            if (several && links.All(l => l.Cause == Cause.None)) return Lang.T("No bottleneck: enough of every chosen item is made.");
            if (ends.Count < 2) return Sentence(links, ends.Count == 1 ? ends[0] : links[links.Count - 1], name);
            var lines = new List<string> { Lang.T("Bottlenecks, the most important first:") };
            for (int i = 0; i < ends.Count && i < MaxLines; i++)
            {
                int item = ends[i].Item, waiting = Waiting(links, item);
                string line = i + 1 + ". " + name(item) + ": " + Lang.T(Short(ends[i].Cause));
                if (waiting > 0) line += ", " + Lang.F("machines waiting: {0}", waiting);
                var affected = several ? Affected(links, item).Where(a => a != item).ToList() : new List<int>();
                if (affected.Count > 0) line += " (" + Lang.F("holds up {0}", string.Join(", ", affected.Select(name).ToArray())) + ")";
                lines.Add(line);
            }
            if (ends.Count > MaxLines) lines[MaxLines] += "  " + Lang.F("(+{0} more below)", ends.Count - MaxLines);
            return string.Join("\n", lines.ToArray());
        }

        public static string Short(Cause cause)
        {
            switch (cause)
            {
                case Cause.TooFew: return "too few machines";
                case Cause.Delivery: return "enough is made but does not arrive";
                case Cause.Power: return "not enough power";
                case Cause.SourceLimit: return "its miners, pumps or collectors are at their limit";
                case Cause.Source: return "comes in slower than it could";
                case Cause.NotMade: return "nothing makes it";
                default: return "waits for its own chain";
            }
        }

        static string Sentence(List<Link> links, Link last, Func<int, string> name)
        {
            string item = name(last.Item);
            switch (last.Cause)
            {
                case Cause.None:
                    return Lang.F(last.Maker.Full > 0 && last.Maker.Full >= last.Maker.NoInput ? "No bottleneck: {0} fills its machines, nobody takes more." : "No bottleneck: enough {0} is made.", item);
                case Cause.TooFew: return Lang.F("Bottleneck: too few machines make {0}. They run at full speed; build more or speed them up.", item);
                case Cause.Delivery: return Lang.F("Bottleneck: enough {0} is made, but it does not arrive. Check stations, vessels, belts and sorters.", item);
                case Cause.Power: return Lang.F("Bottleneck: the machines making {0} do not get enough power.", item);
                case Cause.SourceLimit: return Lang.F("Bottleneck: {0} comes from miners, pumps, collectors or megastructures that work at their limit. Add more of them.", item);
                case Cause.Source: return Lang.F("Bottleneck: {0} comes in slower than its miners, pumps or collectors could deliver. Check their power, ore and belts.", item);
                case Cause.NotMade: return Lang.F("Bottleneck: nothing makes {0}.", item);
                case Cause.Loop: return Lang.F("Bottleneck: {0} waits for {1}, which the same chain makes. Put some in by hand to start it.", item, name(last.Next));
                default: return Lang.F("The chain is longer than shown; add {0} to go on from there.", item);
            }
        }

        public static string Rates(Maker m) => m.Needed > 0.5
            ? Lang.F("Made {0} of {1} needed per minute ({2}%)", Number(m.Made), Number(m.Needed), (int)Math.Min(999, m.Made / m.Needed * 100))
            : Lang.F("Made {0} per minute, nothing uses it", Number(m.Made));

        public static string Number(double n) => n.ToString(n < 10 ? "0.#" : "N0", System.Globalization.CultureInfo.InvariantCulture);

        public static string Status(Maker m, Func<int, string> name, Func<int, string> planet)
        {
            if (m.Total == 0) return Lang.T("No machine with a recipe makes it");
            var parts = new List<string> { Lang.F("{0} of {1} machines run", m.Working, m.Total) };
            if (m.NoInput > 0) parts.Add(Lang.F("waiting for: {0}", Machines.Top(m.Missing, 3, name)));
            if (m.Full > 0) parts.Add(Lang.F("output full: {0}", m.Full));
            if (m.NoPower + m.Slow > 0) parts.Add(Lang.F("short of power: {0}", m.NoPower + m.Slow));
            string text = string.Join("; ", parts.ToArray());
            if (m.IdlePlanets.Count > 0) text += "\n" + Lang.F("Standing still on: {0}", Machines.Top(m.IdlePlanets, 3, planet));
            return text;
        }
    }
}
