using System.Collections.Generic;

namespace BugBottleneck
{
    public enum Language { English, Chinese, Turkish }

    // The window's own texts; the English text is the key. Item and planet names come from the game.
    public static class Lang
    {
        public static Language Current = Language.English;

        // English -> { Chinese, Turkish }
        static readonly Dictionary<string, string[]> texts = new Dictionary<string, string[]>
        {
            ["Bottleneck finder"] = new[] { "瓶颈查找", "Darboğaz bulucu" },
            ["Add an item"] = new[] { "添加物品", "Ürün ekle" },
            ["Clear"] = new[] { "清空", "Temizle" },
            ["{0} of {1} chosen. Click an icon to remove it."] = new[] { "已选 {0}/{1}。点击图标可移除。", "{0}/{1} ürün seçili. Çıkarmak için simgeye tıkla." },
            ["Read again"] = new[] { "重新读取", "Yeniden oku" },
            ["Choose up to {0} items to see what holds them back."] = new[] { "最多选择 {0} 个物品，查看是什么限制了它们。", "Neyin yavaşlattığını görmek için en fazla {0} ürün seç." },
            ["No bottleneck: enough of every chosen item is made."] = new[] { "没有瓶颈：所选物品的产量都充足。", "Darboğaz yok: seçilen ürünlerin hepsi yeterince üretiliyor." },
            ["holds up {0}"] = new[] { "影响：{0}", "yavaşlattığı: {0}" },
            ["Reading the factories…"] = new[] { "正在读取工厂…", "Fabrikalar okunuyor…" },
            ["The chain could not be read; see the log file."] = new[] { "无法读取生产链；请查看日志文件。", "Zincir okunamadı; günlük dosyasına bak." },
            ["No bottleneck: {0} fills its machines, nobody takes more."] = new[] { "没有瓶颈：{0}已堆满机器，没有更多需求。", "Darboğaz yok: {0} makinelerde birikmiş, daha fazlasını alan yok." },
            ["No bottleneck: enough {0} is made."] = new[] { "没有瓶颈：{0}产量充足。", "Darboğaz yok: {0} yeterince üretiliyor." },
            ["Bottleneck: too few machines make {0}. They run at full speed; build more or speed them up."] = new[] { "瓶颈：生产{0}的机器太少。它们已满负荷运转；请增建或提速。", "Darboğaz: {0} üreten makine az. Hepsi tam çalışıyor; yenilerini kur ya da hızlandır." },
            ["Bottleneck: enough {0} is made, but it does not arrive. Check stations, vessels, belts and sorters."] = new[] { "瓶颈：{0}产量充足，但没有送达。请检查物流站、运输船、传送带和分拣器。", "Darboğaz: {0} yeterince üretiliyor ama yerine ulaşmıyor. İstasyon, gemi, bant ve sorterları kontrol et." },
            ["Bottleneck: the machines making {0} do not get enough power."] = new[] { "瓶颈：生产{0}的机器电力不足。", "Darboğaz: {0} üreten makineler yeterli elektrik almıyor." },
            ["Bottleneck: {0} comes from miners, pumps, collectors or megastructures that work at their limit. Add more of them."] = new[] { "瓶颈：{0}来自已达上限的矿机、泵、采集器或巨构。请增建。", "Darboğaz: {0} üreten madenci, pompa, toplayıcı ya da mega yapılar sınırında. Yenilerini ekle." },
            ["Bottleneck: {0} comes in slower than its miners, pumps or collectors could deliver. Check their power, ore and belts."] = new[] { "瓶颈：{0}的产出低于矿机、泵或采集器的能力。请检查电力、矿脉和传送带。", "Darboğaz: {0}, madenci, pompa ya da toplayıcıların verebileceğinden yavaş geliyor. Elektriği, madeni ve bantları kontrol et." },
            ["Bottleneck: nothing makes {0}."] = new[] { "瓶颈：没有任何设施生产{0}。", "Darboğaz: {0} üreten hiçbir şey yok." },
            ["Bottleneck: {0} waits for {1}, which the same chain makes. Put some in by hand to start it."] = new[] { "瓶颈：{0}在等待{1}，而它由同一条生产链制造。请手动放入一些以启动。", "Darboğaz: {0}, aynı zincirin ürettiği {1} ürününü bekliyor. Başlatmak için elle biraz koy." },
            ["The chain is longer than shown; add {0} to go on from there."] = new[] { "生产链比显示的更长；添加{0}以从那里继续。", "Zincir gösterilenden uzun; devamı için {0} ürününü ekle." },
            ["Bottlenecks, the most important first:"] = new[] { "瓶颈，按重要性排序：", "Darboğazlar, en önemlisi başta:" },
            ["machines waiting: {0}"] = new[] { "{0} 台机器在等待", "{0} makine bekliyor" },
            ["(+{0} more below)"] = new[] { "（下方还有 {0} 个）", "(aşağıda {0} tane daha)" },
            ["too few machines"] = new[] { "机器太少", "makine az" },
            ["enough is made but does not arrive"] = new[] { "产量充足但没有送达", "yeterince üretiliyor ama yerine ulaşmıyor" },
            ["not enough power"] = new[] { "电力不足", "elektriği yetersiz" },
            ["its miners, pumps or collectors are at their limit"] = new[] { "矿机、泵或采集器已达上限", "madenci, pompa ya da toplayıcıları sınırında" },
            ["comes in slower than it could"] = new[] { "产出低于应有速度", "olabileceğinden yavaş geliyor" },
            ["nothing makes it"] = new[] { "没有任何设施生产", "üreten hiçbir şey yok" },
            ["waits for its own chain"] = new[] { "等待自身生产链", "kendi zincirini bekliyor" },
            ["Made {0} of {1} needed per minute ({2}%)"] = new[] { "每分钟生产 {0}，需要 {1}（{2}%）", "Dakikada {0} üretiliyor, {1} gerekli (%{2})" },
            ["Made {0} per minute, nothing uses it"] = new[] { "每分钟生产 {0}，没有消耗", "Dakikada {0} üretiliyor, kullanan yok" },
            ["No machine with a recipe makes it"] = new[] { "没有设定配方的机器生产它", "Tarifi olan hiçbir makine üretmiyor" },
            ["{0} of {1} machines run"] = new[] { "{1} 台机器中 {0} 台运转", "{1} makineden {0} tanesi çalışıyor" },
            ["waiting for: {0}"] = new[] { "等待：{0}", "beklenen: {0}" },
            ["output full: {0}"] = new[] { "产物堆满：{0}", "çıkışı dolu: {0}" },
            ["short of power: {0}"] = new[] { "电力不足：{0}", "elektriği yetersiz: {0}" },
            ["Standing still on: {0}"] = new[] { "停机所在：{0}", "Duranların yeri: {0}" },
        };

        public static string T(string english)
        {
            int idx = (int)Current - 1;
            return idx >= 0 && texts.TryGetValue(english, out var t) && idx < t.Length ? t[idx] : english;
        }

        public static string F(string english, params object[] args) => string.Format(System.Globalization.CultureInfo.InvariantCulture, T(english), args);

        public static IEnumerable<KeyValuePair<string, string[]>> All => texts;
    }
}
