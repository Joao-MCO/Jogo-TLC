using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeyHeyThere.PixelUIFantasyFree
{
    /// <summary>
    /// The demo's screens on a dungeon wall: an adventure (the hero's portrait and bars, settings, an
    /// inventory of rarity slots, a hotbar, a quest scroll and a line of dialogue), the menus (pause,
    /// settings with switches and steppers, key bindings, save slots, a confirm box) and play (a bag and
    /// its item card, toasts, a quick-pick wheel, a hotbar, key prompts, dialogue).
    /// </summary>
    public partial class UIDemo
    {
        static readonly Color Background = new Color(0.07f, 0.05f, 0.06f);
        static readonly string[] Pages = { "Adventure", "Menus", "Play" };
        static readonly string[] PageIcons = { "quest", "gear", "pouch" };
        static readonly Vector2 CountAt = new Vector2(19, 6);

        /// <summary>A dim dungeon wall behind the UI.</summary>
        static Texture2D Backdrop()
        {
            var t = Paper(640, 360, out var rect);
            var rng = new System.Random(11);
            for (int y = 0; y < 400; y += 12)
            {
                int shift = y / 12 % 2 == 1 ? 12 : 0;
                for (int x = -24; x < 700; x += 24)
                {
                    var v = 0.08f + 0.04f * (float)rng.NextDouble();
                    rect(x + shift, y, 23, 11, new Color(v * 1.1f, v * 0.9f, v));
                }
            }
            t.Apply();
            return t;
        }

        void Layout()
        {
            switch (Page(Pages))
            {
                case "Menus":
                    Menus();
                    break;
                case "Play":
                    Play();
                    break;
                default:
                    Hud();
                    Settings();
                    Inventory();
                    Hotbar();
                    Quests();
                    Dialogue();
                    break;
            }
            Switcher(6, 334, 3);
            Screens(334, 3, Pages, PageIcons);
        }

        /// <summary>A 24x24 item slot (rarity "" for a plain one) holding the icon, and its count above 1.</summary>
        RectTransform Slot(Transform parent, string item, int count = 1, string rarity = "")
        {
            var type = rarity != "" && theme.Has(Title(rarity) + "Slot") ? Title(rarity) + "Slot" : "InsetPanel";
            var slot = Make(type, parent);
            MinSize(slot, 24, 24);
            if (item == "" || !Has(item))
                return slot;
            Tip(Icon(slot, item), Title(item));
            var pad = slot.GetComponent<VerticalLayoutGroup>().padding;
            if (count > 1)
                Over(slot, count.ToString(), new Vector2(pad.left + 19, pad.top + 6), true, Color.white, Color.black);
            return slot;
        }

        void Hud()
        {
            var top = Place(Row(screen, 4), 6, 6);
            Portrait(top, "aria");
            var rows = Column(top, 0);
            Label(rows, "Aria  Lv 7", "Nameplate");
            foreach (var (icon, colour, value) in new[] { ("heart", "Red", 72), ("mana", "Blue", 48), ("xp", "Gold", 64) })
            {
                var r = Row(rows, 2);
                Icon(r, icon);
                Centre((RectTransform)Bar(r, colour, value, 96, 10).transform);
            }
            var purse = Make("Panel", screen);
            Fit(purse);
            purse.anchorMin = purse.anchorMax = purse.pivot = Vector2.one;
            purse.anchoredPosition = new Vector2(-6, -6);
            var money = Row(purse, 2);
            foreach (var (icon, text) in new[] { ("coin", "1250"), ("gem", "12"), ("key", "3") })
            {
                Icon(money, icon);
                MinSize(Label(money, text), 28);
            }
        }

        void Settings()
        {
            var box = Window("Settings", 6, 76, 166);
            Slider(box, "Music", 70, 42);
            Slider(box, "Sound", 45, 42);
            Check(box, "Show hints", true);
            var modes = Row(box, 6);
            var group = modes.gameObject.AddComponent<ToggleGroup>();
            foreach (var m in new[] { "Classic", "Heroic" })
            {
                var radio = Check(modes, m, false, true);
                radio.group = group;
                radio.isOn = m == "Heroic";
            }
            Dropdown(box, 0, "Text: normal", "Text: fast", "Text: instant");
            Input(box, "Hero name");
            var buttons = Row(box);
            foreach (var t in new[] { "Back", "Apply" })
                Expand(Button(buttons, t));
        }

        void Inventory()
        {
            var box = Window("Inventory", 178, 30, 256);
            var pages = Tabs(box, "Bag", "Gear");
            var bag = Grid(pages[0], 9, 2);
            var items = new[] { ("sword", 1, "rare"), ("shield", 1, "uncommon"), ("bow", 1, "common"), ("staff", 1, "epic"),
                ("amulet", 1, "legendary"), ("ring", 1, "rare"), ("potion_red", 5, "common"), ("potion_blue", 3, "common"),
                ("potion_green", 2, "uncommon"), ("bread", 4, "common"), ("meat", 2, "common"), ("herb", 9, "common"),
                ("mushroom", 3, "uncommon"), ("scroll", 2, "rare"), ("gem", 12, "epic"), ("key", 1, "common"),
                ("apple", 6, "common"), ("", 1, "") };
            if (!Has("bow"))
                items = items.Where(it => Has(it.Item1)).Concat(new[] { ("helmet", 1, "common"), ("chest", 1, "legendary") })
                    .Concat(Enumerable.Repeat(("", 1, ""), 18)).Take(18).ToArray();
            foreach (var (item, count, rarity) in items)
            {
                bool shown = item != "" && Has(item);
                Slot(bag, shown ? item : "", count, shown ? rarity : "");
            }
            var gear = Has("boots")
                ? new[] { ("helmet", "Iron helm", "+4"), ("chestplate", "Knight's plate", "+9"), ("boots", "Swift boots", "+2") }
                : new[] { ("helmet", "Iron helm", "+4"), ("shield", "Oak shield", "+5"), ("sword", "Iron sword", "+8") };
            foreach (var (item, text, bonus) in gear)
            {
                var r = Row(pages[1]);
                Slot(r, item);
                Expand(Label(r, text));
                Label(r, bonus);
            }
            Make("Separator", box);
            var weight = Row(box);
            Icon(weight, Has("pouch") ? "pouch" : "chest");
            Label(weight, "Weight 34/50");
            var load = Bar(weight, "Green", 68, 0, 10);
            Expand(load);
            Centre((RectTransform)load.transform);
            var actions = Row(box);
            foreach (var (icon, text) in new[] { ("check", "Use"), ("cross", "Drop"), ("quest", "Info") })
                Expand(Button(actions, text, icon));
        }

        void Hotbar()
        {
            var panel = Place(Make("Panel", screen), 183, 198);
            var r = Row(panel, 2);
            var keys = Has("bow")
                ? new[] { "sword", "bow", "fireball", "frost", "lightning", "potion_red", "potion_blue", "torch", "map" }
                : new[] { "sword", "shield", "helmet", "scroll", "key", "potion_red", "potion_blue", "gem", "quest" };
            for (int i = 0; i < keys.Length; i++)
            {
                var key = keys[i];
                Keyed(r, i + 1, c => Slot(c, key));
            }
        }

        /// <summary>A hotbar slot `make` puts in a column of `parent`, its key's number under it, clear of the icon.</summary>
        RectTransform Keyed(Transform parent, int n, System.Func<Transform, RectTransform> make)
        {
            var col = Column(parent, 0);
            var slot = make(col);
            Label(col, n.ToString(), "Count").Text.alignment = TMPro.TextAlignmentOptions.Top;
            return slot;
        }

        void Quests()
        {
            var scroll = Place(Make(theme.Has("ParchmentPanel") ? "ParchmentPanel" : "Panel", screen), 442, 42);
            MinSize(scroll, 192);
            scroll.GetComponent<VerticalLayoutGroup>().spacing = 2;
            Label(scroll, "Quest Log", "Ribbon").Text.alignment = TMPro.TextAlignmentOptions.Top;
            foreach (var (icon, text) in new[] { ("check", "Find the lost key"), ("check", "Light the old beacon"), ("quest", "Slay the swamp troll"),
                         ("quest", "Return to the sage"), ("lock", "The sunken crypt") })
            {
                var r = Row(scroll, 3);
                Icon(r, icon);
                Label(r, text, "Ink");
            }
            Label(scroll, "Reward: 300 gold", "Ink").Text.alignment = TMPro.TextAlignmentOptions.Top;
        }

        void Dialogue()
        {
            var panel = Place(Make("Panel", screen), 6, 262);
            MinSize(panel, 628);
            var r = Row(panel, 6);
            Portrait(r, "sage");
            var box = Column(r, 0);
            Expand(box);
            Label(Row(box, 0), "Old Sage", "Ribbon");
            Label(box, "The troll guards the bridge by night. Take this torch,\nand the frost scroll: fire alone won't do.");
            Centre((RectTransform)Button(r, "", "arrow_right").transform);
        }

        void Menus()
        {
            var pause = Window("Paused", 6, 6, 120);
            OneOf(new[] { "Resume", "Save", "Load", "Settings", "Controls", "Quit" }.Select(t => MenuLine(pause, t, t == "Settings")).ToArray());
            var quit = Window("Quit?", 6, 150, 120);
            Label(quit, "Progress since the\nlast save will be\nlost.");
            var answer = Row(quit);
            foreach (var t in new[] { "Yes", "No" })
                Expand(Button(answer, t));

            var box = Window("Settings", 132, 6, 220);
            Slider(box, "Music", 70, 60);
            Slider(box, "Sound", 40, 60);
            Switch(box, "Vsync", true);
            Switch(box, "Subtitles", false);
            Stepper(box, "Difficulty", new[] { "Easy", "Normal", "Hard" }, 1, 60);
            Stepper(box, "Window", new[] { "Windowed", "Fullscreen", "Borderless" }, 1, 60);
            Make("Separator", box);
            var buttons = Row(box);
            foreach (var t in new[] { "Back", "Apply" })
                Expand(Button(buttons, t));

            var rebind = Window("Press a key", 132, 210, 220);
            Label(rebind, "Press a key for Attack").Text.alignment = TextAlignmentOptions.Top;
            Prompt(rebind, "Cancel", "Esc").GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;

            var keys = Window("Controls", 358, 6, 276);
            foreach (var (action, caps) in new[] { ("Move", new[] { "W", "A", "S", "D" }), ("Attack", new[] { "Space" }), ("Use", new[] { "E" }),
                         ("Spells", new[] { "1", "2", "3" }), ("Pause", new[] { "Esc" }) })
            {
                var r = Row(keys, 2);
                Expand(Label(r, action));
                Prompt(r, "", caps);
            }

            var saves = Window("Load game", 358, 150, 276);
            OneOf(SaveSlot(saves, "crown", "Castle Varn\nAria  Lv 7   12h 40m", true), SaveSlot(saves, "skull", "The Sunken Crypt\nAria  Lv 5   8h 02m", false),
                SaveSlot(saves, "plus", "New game\n", false));
        }

        void Play()
        {
            var bag = Window("Bag", 6, 6, 0);
            var grid = Grid(bag, 8, 2);
            var stock = new[] { ("sword", 1), ("potion_blue", 3), ("shield", 1), ("bread", 5), ("herb", 9), ("key", 2), ("gem", 12),
                ("potion_red", 2), ("ring", 1), ("scroll", 4), ("torch", 1), ("mushroom", 3), ("bomb", 3) }.Where(p => Has(p.Item1)).ToArray();
            for (int i = 0; i < 32; i++)
                ItemSlot(grid, i < stock.Length ? stock[i].Item1 : "", i < stock.Length ? stock[i].Item2 : 0, i == 1);

            var card = Place(Make(theme.Has("ParchmentPanel") ? "ParchmentPanel" : "Panel", screen), 226, 6);
            MinSize(card, 150);
            card.GetComponent<VerticalLayoutGroup>().spacing = 3;
            var top = Row(card, 3);
            Icon(top, "potion_blue");
            Centre((RectTransform)Label(top, "Blue potion", "Nameplate").transform);
            Label(card, "Restores 40 mana\nover five seconds.", "Ink");
            var worth = Row(card, 2);
            Icon(worth, "coin");
            Label(worth, "15", "Ink");
            var use = Row(card, 6);
            foreach (var (key, text) in new[] { ("E", "Use"), ("Q", "Drop") })
                Label(Prompt(use, "", key), text, "Ink");

            var toasts = Column(screen, 3);
            Fit(toasts);
            toasts.anchorMin = toasts.anchorMax = toasts.pivot = Vector2.one;
            toasts.anchoredPosition = new Vector2(-6, -6);
            foreach (var (icon, text) in new[] { ("quest", "Quest updated"), ("coin", "+50 gold"), ("scroll", "Game saved") })
                Toast(toasts, icon, text);

            Radial(new Vector2(548, 190), 64, new[] { "sword", "shield", "bow", "potion_red", "potion_blue", "bread", "torch", "map" }, 3, "Red potion", 70, "Q");

            var talk = Place(Make("Panel", screen), 6, 196);
            MinSize(talk, 440);
            var r = Row(talk, 6);
            Portrait(r, "ranger");
            var said = Column(r, 2);
            Expand(said);
            Label(Row(said, 0), "Lirael the Ranger", "Nameplate");
            Label(said, "The east tunnel caved in. Bring three bombs\nfrom the crypt and we can clear it.");
            Prompt(said, "Next", "E").GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperRight;

            var hotbar = Place(Make("Panel", screen), 6, 142);
            var keys = Row(hotbar, 2);
            var items = new[] { "sword", "shield", "bow", "potion_red", "potion_blue", "bread", "torch", "map", "herb" };
            for (int i = 0; i < items.Length; i++)
            {
                var (item, picked) = (items[i], i == 2);
                Keyed(keys, i + 1, c => ItemSlot(c, item, 1, picked));
            }

            var hints = Place(Column(screen, 3), 276, 144);
            Prompt(hints, "Bag", "Tab");
            Prompt(hints, "Menu", "Esc");
        }
    }
}
