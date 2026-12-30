using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace BugBottleneck
{
    [BepInPlugin(Guid, "BUG_Bottleneck", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "bug.dsp.bottleneck";
        const float Width = 640f, Inner = Width - 2 * Ui.Edge, Slot = 48f, SlotStep = 54f, SlotsTop = Ui.Top - 38f, VerdictTop = SlotsTop - Slot - 12f, MaxView = 380f;

        static ConfigEntry<KeyboardShortcut> hotkey;
        static ConfigEntry<Language> language;
        static ConfigEntry<string> position;
        static ConfigEntry<string> items;
        static BepInEx.Logging.ManualLogSource log;
        static Harmony harmony;
        static GameObject win;
        static ScrollRect scroll;
        static Text hint, verdict;
        static Image verdictBox;
        static readonly UIButton[] slots = new UIButton[Chain.MaxItems];
        static readonly Image[] slotIcons = new Image[Chain.MaxItems];
        static readonly Text[] slotPlus = new Text[Chain.MaxItems];
        static List<int> chosen = new List<int>();
        static readonly List<GameObject> linkObjects = new List<GameObject>();
        static readonly Action<ItemProto> OnPicked = p => { if (p != null) Add(p.ID); };
        static readonly Action<double> OnRates = _ => ratesReady = true;
        static ProductionExtraInfoCalculator asked;  // the calculator OnRates is attached to while a reading is under way
        static volatile bool ratesReady;

        static bool Open => win != null && win.activeSelf;

        void Awake()
        {
            log = Logger;
            hotkey = Config.Bind("General", "Hotkey", new KeyboardShortcut(KeyCode.N, KeyCode.LeftControl, KeyCode.LeftShift), "Opens and closes the bottleneck finder.");
            language = Config.Bind("General", "Language", Language.English, "Language of the window; also chosen in the window.");
            Lang.Current = language.Value;
            position = Config.Bind("General", "WindowPosition", "", "Where the window was last left (x,y); empty: the default place.");
            items = Config.Bind("General", "Items", "", "The items chosen last (ids, up to " + Chain.MaxItems + ").");
            harmony = new Harmony(Guid);
            try { harmony.Patch(AccessTools.Method(typeof(VFInput), nameof(VFInput.UpdateGameStates)), postfix: new HarmonyMethod(typeof(Plugin), nameof(OnEscape))); }
            catch (Exception e) { log.LogWarning("Esc will not close the window: " + e.Message); }
        }

        void OnDestroy()
        {
            harmony?.UnpatchSelf();
            Hide();
            if (win != null) Destroy(win);
            win = null;
        }

        static void OnEscape()
        {
            if (!VFInput.escape || !Open || UIItemPicker.isOpened) return;  // the game closes the picker first
            Hide();
            VFInput.UseEscape();
        }

        void Update()
        {
            var ui = UIRoot.instance?.uiGame;
            if (!GameMain.isRunning || DSPGame.IsMenuDemo || GameMain.mainPlayer == null || GameMain.isPaused || ui == null || !ui.active) { Hide(); return; }
            if (hotkey.Value.IsDown() && !VFInput.inputing)
            {
                if (Open) Hide(); else Show();
            }
            if (!Open || asked == null || !ratesReady) return;
            Forget();
            try { Fill(Chain.Walk(chosen, Chain.Read(GameMain.data))); }
            catch (Exception e)
            {
                log.LogError(e);
                Clear();
                Say(Lang.T("The chain could not be read; see the log file."), Ui.Accent);
                Resize(0f);
            }
        }

        // The needed and possible rates are the reference rates of the statistics window; the game works them out over the
        // next ticks, one planet per tick, and says when it is done. The last reading stays on screen until then.
        static void Read()
        {
            Forget();
            for (int i = 0; i < slots.Length; i++)
            {
                var proto = i < chosen.Count ? LDB.items.Select(chosen[i]) : null;
                slots[i].tips.itemId = proto?.ID ?? 0;
                slotIcons[i].sprite = proto?.iconSprite;
                slotIcons[i].enabled = slotIcons[i].sprite != null;
                slotPlus[i].text = i == chosen.Count ? "+" : "";
            }
            hint.text = Lang.F("{0} of {1} chosen. Click an icon to remove it.", chosen.Count, Chain.MaxItems);
            var data = GameMain.data;
            var calculator = data?.statistics?.production?.extraInfoCalculator;
            if (chosen.Count == 0 || calculator == null || data.factoryCount == 0)
            {
                Clear();
                Say(Lang.F("Choose up to {0} items to see what holds them back.", Chain.MaxItems), Ui.Ink);
                Resize(0f);
                return;
            }
            Say(Lang.T("Reading the factories…"), Ui.Ink);
            Resize(scroll.content.sizeDelta.y);
            ratesReady = false;
            asked = calculator;
            calculator.onEndCalculate += OnRates;
            for (int i = 0; i < data.factoryCount; i++)
                if (data.factories[i] != null) calculator.AddFactory(i);
        }

        static void Forget()
        {
            if (asked != null) asked.onEndCalculate -= OnRates;
            asked = null;
        }

        static void Add(int id)
        {
            if (chosen.Contains(id) || chosen.Count >= Chain.MaxItems) return;
            chosen.Add(id);
            Save();
        }

        static void ClickSlot(int slot)
        {
            if (slot >= chosen.Count) { Pick(); return; }
            chosen.RemoveAt(slot);
            Save();
        }

        static void Save()
        {
            items.Value = string.Join(",", chosen.ConvertAll(id => id.ToString()).ToArray());
            if (Open) Read();
        }

        static void Pick()
        {
            if (UIItemPicker.isOpened || chosen.Count >= Chain.MaxItems) return;
            UIItemPicker.showAll = false;
            UIItemPicker.Popup(((RectTransform)win.transform).anchoredPosition, OnPicked);
            if (UIItemPicker.isOpened) Dragging.PlaceBeside(UIRoot.instance.uiGame.itemPicker.pickerTrans, (RectTransform)win.transform);
        }

        static void Show()
        {
            if (win == null) Build();
            win.SetActive(true);
            win.transform.SetAsLastSibling();
            chosen = Chain.ParseItems(items.Value, id => LDB.items.Select(id) != null);
            Read();
        }

        static void Hide()
        {
            Forget();
            if (!Open) return;
            position.Value = Dragging.FormatPosition(((RectTransform)win.transform).anchoredPosition);
            win.SetActive(false);
            var picker = UIRoot.instance?.uiGame?.itemPicker;
            if (UIItemPicker.isOpened && picker != null && picker.onReturn == OnPicked) UIItemPicker.Close();  // only our own picker
        }

        static void SetLanguage(Language l)
        {
            if (l == Lang.Current) return;
            language.Value = Lang.Current = l;
            Hide();
            Destroy(win);
            win = null;
            Show();
        }

        static void Clear()
        {
            foreach (var o in linkObjects) if (o != null) Destroy(o);
            linkObjects.Clear();
            scroll.content.sizeDelta = Vector2.zero;
        }

        static string ItemName(int id) => LDB.items.Select(id)?.name ?? "#" + id;

        static void Say(string text, Color color)
        {
            verdict.text = text;
            verdict.color = color;
        }

        // The box takes the height of its text and the window that of its contents.
        static void Resize(float listHeight)
        {
            float textHeight = Ui.TextHeight(verdict, Inner - 24f), view = Mathf.Min(listHeight, MaxView);
            verdict.rectTransform.sizeDelta = new Vector2(Inner - 24f, textHeight);
            verdictBox.rectTransform.sizeDelta = new Vector2(Inner, textHeight + 16f);
            float listTop = VerdictTop - textHeight - 16f - 10f;
            scroll.viewport.anchoredPosition = new Vector2(Ui.Edge, listTop);
            ((RectTransform)scroll.verticalScrollbar.transform).anchoredPosition = new Vector2(Ui.Edge + Inner - 5f, listTop);
            // The cards end where the box above does; only a list that scrolls leaves room for its bar.
            float width = listHeight > MaxView ? Inner - 14f : Inner;
            scroll.viewport.sizeDelta = new Vector2(width, view);
            foreach (var card in linkObjects) ((RectTransform)card.transform).sizeDelta = new Vector2(width, ((RectTransform)card.transform).sizeDelta.y);
            Ui.SizeScrollArea(scroll, view);
            var root = (RectTransform)win.transform;
            root.sizeDelta = new Vector2(Width, -listTop + view + (view > 0f ? Ui.Edge : Ui.Edge - 10f));
            Dragging.ClampToParent(root);
        }

        static void Fill(List<Link> links)
        {
            Clear();
            Say(Chain.Verdict(links, ItemName), links.Exists(l => l.Cause != Cause.None) ? Ui.Accent : Ui.Ink);
            int rank = 0;
            float y = 0f, width = Inner - 14f, textWidth = width - 76f;
            foreach (var link in links)
            {
                int id = link.Item;
                var card = Ui.Card(scroll.content, new Vector2(0f, -y), new Vector2(width, 0f), Ui.Well);
                linkObjects.Add(card.gameObject);
                var b = Ui.NewButton(card.transform, new Vector2(10f, -10f), new Vector2(46f, 46f), "", () => Add(id));
                b.tips.type = UIButton.ItemTipType.Item;
                b.tips.itemId = id;
                b.tips.corner = 3;
                b.tips.delay = 0.3f;
                var icon = Ui.Card(b.transform, new Vector2(3f, -3f), new Vector2(40f, 40f), Color.white);
                icon.sprite = LDB.items.Select(id)?.iconSprite;
                icon.enabled = icon.sprite != null;
                var title = Ui.NewText(Ui.ValueTpl, card.transform, new Vector2(66f, -7f), new Vector2(textWidth, 24f), TextAnchor.MiddleLeft,
                    (link.IsBottleneck ? ++rank + ". " : "") + ItemName(id) + (link.Parent > 0 ? "  → " + ItemName(link.Parent) : ""));
                title.color = link.IsBottleneck ? Ui.Accent : Ui.Ink;
                Fit(title, 11, 15);
                var status = Ui.NewText(Ui.LabelTpl, card.transform, new Vector2(66f, -31f), Vector2.zero, TextAnchor.UpperLeft,
                    Chain.Rates(link.Maker) + "\n" + Chain.Status(link.Maker, ItemName, p => GameMain.galaxy.PlanetById(p)?.displayName ?? "#" + p));
                status.fontSize = 13;
                status.horizontalOverflow = HorizontalWrapMode.Wrap;
                status.verticalOverflow = VerticalWrapMode.Overflow;
                float statusHeight = Ui.TextHeight(status, textWidth);
                status.rectTransform.sizeDelta = new Vector2(textWidth, statusHeight);
                float height = Mathf.Max(66f, 31f + statusHeight + 6f);
                card.rectTransform.sizeDelta = new Vector2(width, height);
                y += height + 6f;
            }
            scroll.content.sizeDelta = new Vector2(0f, y - 6f);
            Resize(y - 6f);
        }

        static void Fit(Text t, int min, int max)
        {
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = min;
            t.resizeTextMaxSize = max;
        }

        static void Build()
        {
            linkObjects.Clear();
            win = Ui.Window(Lang.T("Bottleneck finder"), Width, Hide);
            var root = (RectTransform)win.transform;
            var handle = Ui.Card(root, Vector2.zero, new Vector2(Width - 80f, 46f), Color.clear);
            handle.raycastTarget = true;
            handle.gameObject.AddComponent<DragHandle>().Moved = () => position.Value = Dragging.FormatPosition(root.anchoredPosition);
            if (Dragging.ParsePosition(position.Value, out var saved)) root.anchoredPosition = saved;

            Ui.NewButton(root, new Vector2(Ui.Edge, Ui.Top), new Vector2(130f, 28f), Lang.T("Add an item"), Pick);
            Ui.NewButton(root, new Vector2(Ui.Edge + 136f, Ui.Top), new Vector2(130f, 28f), Lang.T("Read again"), Read);
            Ui.NewButton(root, new Vector2(Ui.Edge + 272f, Ui.Top), new Vector2(100f, 28f), Lang.T("Clear"), () => { chosen.Clear(); Save(); });
            var names = new[] { "EN", "中文", "TR" };
            for (int i = 0; i < names.Length; i++)
            {
                var l = (Language)i;
                Ui.NewButton(root, new Vector2(Width - Ui.Edge - 146f + i * 50f, Ui.Top), new Vector2(46f, 28f), names[i], () => SetLanguage(l)).highlighted = l == Lang.Current;
            }
            for (int i = 0; i < slots.Length; i++)
            {
                int slot = i;
                slots[i] = Ui.NewButton(root, new Vector2(Ui.Edge + i * SlotStep, SlotsTop), new Vector2(Slot, Slot), "", () => ClickSlot(slot));
                slots[i].tips.type = UIButton.ItemTipType.Item;
                slots[i].tips.corner = 3;
                slots[i].tips.delay = 0.3f;
                slotPlus[i] = slots[i].GetComponentInChildren<Text>();
                slotPlus[i].fontSize = 22;
                slotIcons[i] = Ui.Card(slots[i].transform, new Vector2(4f, -4f), new Vector2(Slot - 8f, Slot - 8f), Color.white);
            }
            float hintX = Ui.Edge + slots.Length * SlotStep + 8f;
            hint = Ui.NewText(Ui.LabelTpl, root, new Vector2(hintX, SlotsTop), new Vector2(Width - Ui.Edge - hintX, Slot), TextAnchor.MiddleLeft, "");
            Fit(hint, 10, 13);

            verdictBox = Ui.Card(root, new Vector2(Ui.Edge, VerdictTop), new Vector2(Inner, 0f), Ui.Well);
            verdict = Ui.NewText(Ui.LabelTpl, root, new Vector2(Ui.Edge + 12f, VerdictTop - 8f), Vector2.zero, TextAnchor.UpperLeft, "");
            verdict.fontSize = 14;
            verdict.horizontalOverflow = HorizontalWrapMode.Wrap;
            verdict.verticalOverflow = VerticalWrapMode.Overflow;
            scroll = Ui.ScrollArea(root, new Vector2(Ui.Edge, VerdictTop), Inner - 13f, 40f);
        }
    }
}
