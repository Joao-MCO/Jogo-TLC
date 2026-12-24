using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HeyHeyThere.PixelUIFantasyFree
{
    /// <summary>
    /// Tools > Pixel UI Fantasy Free > Theme Maker: a theme in five colours of your own (or one, the five made from it),
    /// painted as the kit paints its own from ThemeMaker.json. Make writes its sprites to
    /// Sprites/themes/&lt;name&gt;/, its prefabs to Prefabs/&lt;Name&gt;/ and its PixelTheme to Themes/: the first
    /// theme's, with its sprites and colours swapped for the new ones. Making a name again repaints it in place.
    /// </summary>
    public class ThemeMaker : EditorWindow
    {
        [Serializable] class Table { public string theme; public Preset[] presets; public Role[] roles; public Part[] parts; public Key[] colors; }
        [Serializable] class Preset { public string name; public int[] colors; }
        [Serializable] class Role { public double[] coef; public int alpha; }
        [Serializable] class Part { public string name, file; public int width, height; public string roles; }
        [Serializable] class Key { public string key; public int role; public float alpha; }

        static readonly string[] Names = { "Outline", "Shade", "Base", "Light", "Highlight" };
        static readonly string[] Shown = { "window", "panel", "button_normal", "button_hover", "button_pressed", "slot_selected", "checkbox_on", "progress_fill" };

        Color[] ramp;
        string themeName = "my_theme";
        Dictionary<string, Texture2D> preview;

        [MenuItem("Tools/Pixel UI Fantasy Free/Theme Maker")]
        static void Open() => GetWindow<ThemeMaker>("Theme Maker");

        void OnGUI()
        {
            var table = Load();
            if (ramp == null || ramp.Length != 5)
                ramp = Colours(table.presets.First(p => p.name == table.theme));
            EditorGUILayout.LabelField("Start from a theme", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
                foreach (var p in table.presets)
                    if (GUILayout.Button(Title(p.name)))
                        Set(Colours(p));
            EditorGUILayout.Space();
            EditorGUI.BeginChangeCheck();
            var one = EditorGUILayout.ColorField(new GUIContent("One colour", "The five made from it, as the kit's own run"), ramp[2], true, false, false);
            if (EditorGUI.EndChangeCheck())
                Set(RampFrom(one));
            EditorGUILayout.LabelField("Or the five, dark to light", EditorStyles.boldLabel);
            for (int i = 0; i < 5; i++)
            {
                EditorGUI.BeginChangeCheck();
                var c = EditorGUILayout.ColorField(new GUIContent(Names[i]), ramp[i], true, false, false);
                if (EditorGUI.EndChangeCheck())
                {
                    var next = (Color[])ramp.Clone();
                    next[i] = c;
                    Set(next);
                }
            }
            preview ??= Paint(ramp);
            var row = GUILayoutUtility.GetRect(position.width - 8, 132);
            float x = row.x;
            foreach (var name in Shown.Where(preview.ContainsKey))
            {
                var t = preview[name];
                var r = new Rect(x, row.y, t.width * 3, t.height * 3);
                if (r.xMax > row.xMax)
                    break;
                GUI.DrawTexture(r, t, ScaleMode.StretchToFill);
                x = r.xMax + 6;
            }
            themeName = EditorGUILayout.TextField("Name", themeName);
            if (GUILayout.Button("Make"))
            {
                var path = Make(themeName, ramp);
                Selection.activeObject = AssetDatabase.LoadMainAssetAtPath(path);
                Debug.Log($"Theme Maker: made {path}");
            }
        }

        void Set(Color[] next)
        {
            ramp = next;
            preview = null;
            Repaint();
        }

        /// <summary>Five colours from one, the base, as the kit's ramps run: darker and more saturated down to
        /// the outline, lighter and paler up to the highlight.</summary>
        public static Color[] RampFrom(Color base_)
        {
            Color.RGBToHSV(base_, out var h, out var s, out var v);
            return new[]
            {
                Color.HSVToRGB(h, Mathf.Min(1, s * 0.95f), Mathf.Max(0.06f, v * 0.25f)),
                Color.HSVToRGB(h, Mathf.Min(1, s * 1.05f), v * 0.68f),
                base_,
                Color.HSVToRGB(h, s * 0.8f, v + (1 - v) * 0.55f),
                Color.HSVToRGB(h, s * 0.45f, v + (1 - v) * 0.88f),
            };
        }

        /// <summary>Every part's texture, by its name in the Godot kit ("button_normal"), for the five colours.</summary>
        public static Dictionary<string, Texture2D> Paint(Color[] ramp)
        {
            var table = Load();
            var values = Inputs(ramp);
            var colours = table.roles.Select(r => Paint(r, values)).ToArray();
            var result = new Dictionary<string, Texture2D>();
            foreach (var p in table.parts)
            {
                var ids = Convert.FromBase64String(p.roles);
                var pixels = new Color32[ids.Length];
                for (int y = 0; y < p.height; y++)  // the table's rows run down, a texture's up
                    for (int x = 0; x < p.width; x++)
                    {
                        var id = ids[y * p.width + x];
                        pixels[(p.height - 1 - y) * p.width + x] = id == 255 ? default : colours[id];
                    }
                var t = new Texture2D(p.width, p.height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave };
                t.SetPixels32(pixels);
                t.Apply();
                result[p.name] = t;
            }
            return result;
        }

        /// <summary>
        /// The theme `name` (letters, digits and underscores, lower case) made, or made again, from the five
        /// colours; returns its PixelTheme's path.
        /// </summary>
        public static string Make(string name, Color[] ramp)
        {
            var table = Load();
            name = new string(name.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray()).Trim('_');
            if (name == "")
                throw new ArgumentException("a theme needs a name");
            string root = Root(), title = Title(name);
            var first = AssetDatabase.FindAssets("t:PixelTheme", new[] { $"{root}/Themes" })
                .Select(g => AssetDatabase.LoadAssetAtPath<PixelTheme>(AssetDatabase.GUIDToAssetPath(g)))
                .FirstOrDefault(t => t != null && t.Title == Title(table.theme)) ?? throw new Exception($"{root}/Themes has no {Title(table.theme)} to copy");
            if (first.Title == title)
                throw new ArgumentException($"{title} is the kit's own theme the others are copied from");
            var paths = new Dictionary<string, string>();

            string sprites = $"{root}/Sprites/themes/{table.theme}", made = $"{root}/Sprites/themes/{name}";
            Folder(made);
            var painted = Paint(ramp);
            var parts = table.parts.ToDictionary(p => p.file, p => p.name);
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var from in Directory.GetFiles(sprites, "*.png").Select(f => f.Replace('\\', '/')))
                {
                    var to = $"{made}/{Path.GetFileName(from)}";
                    if (!File.Exists(to))
                        AssetDatabase.CopyAsset(from, to);  // its importer too: the 9-slice borders, point filter
                    if (parts.TryGetValue(Path.GetFileName(from), out var part))
                        File.WriteAllBytes(to, painted[part].EncodeToPNG());
                    paths[from] = to;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            foreach (var to in paths.Values)
                AssetDatabase.ImportAsset(to, ImportAssetOptions.ForceUpdate);

            var colours = Recolour(table, first, ramp);
            string prefabs = $"{root}/Prefabs/{first.Title}", madePrefabs = $"{root}/Prefabs/{title}";
            Folder(madePrefabs);
            foreach (var from in first.prefabs.Select(AssetDatabase.GetAssetPath).Where(p => p.StartsWith(prefabs + "/")))
            {
                var to = $"{madePrefabs}/{Path.GetFileName(from)}";
                var go = PrefabUtility.LoadPrefabContents(from);
                try
                {
                    foreach (var c in go.GetComponentsInChildren<Component>(true))
                        Remap(c, paths, colours);
                    PrefabUtility.SaveAsPrefabAsset(go, to);  // over a made one, its GUID kept
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(go);
                }
                paths[from] = to;
            }

            var themePath = $"{Path.GetDirectoryName(AssetDatabase.GetAssetPath(first)).Replace('\\', '/')}/{Path.GetFileName(AssetDatabase.GetAssetPath(first)).Replace(first.Title, title)}";
            var theme = AssetDatabase.LoadAssetAtPath<PixelTheme>(themePath);
            bool fresh = theme == null;
            if (fresh)
                theme = CreateInstance<PixelTheme>();
            EditorUtility.CopySerialized(first, theme);
            theme.name = Path.GetFileNameWithoutExtension(themePath);
            Remap(theme, paths, colours);
            if (fresh)
                AssetDatabase.CreateAsset(theme, themePath);
            else
                EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            return themePath;
        }

        /// <summary>The first theme's colours, by their 8-bit value, to the new theme's: each the role its key has.</summary>
        static Dictionary<int, Color> Recolour(Table table, PixelTheme first, Color[] ramp)
        {
            var values = Inputs(ramp);
            var result = new Dictionary<int, Color>();
            for (int i = 0; i < first.colorNames.Length; i++)
            {
                var key = table.colors.FirstOrDefault(k => k.key == first.colorNames[i]);
                if (key == null)
                    continue;
                Color made = Paint(table.roles[key.role], values);
                made.a = first.colors[i].a;
                result[Of(first.colors[i])] = made;
            }
            return result;
        }

        /// <summary>A component's or asset's references into the first theme swapped for the made theme's, and its
        /// colours for the made theme's. A text's colour through its own setter, which keeps its two in step.</summary>
        static void Remap(Object o, Dictionary<string, string> paths, Dictionary<int, Color> colours)
        {
            if (o == null)
                return;
            var so = new SerializedObject(o);
            var p = so.GetIterator();
            while (p.Next(true))
            {
                if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue is { } r
                    && paths.TryGetValue(AssetDatabase.GetAssetPath(r), out var to))
                    p.objectReferenceValue = r is Sprite ? AssetDatabase.LoadAssetAtPath<Sprite>(to) : AssetDatabase.LoadMainAssetAtPath(to);
                else if (p.propertyType == SerializedPropertyType.Color && o is not TMP_Text && colours.TryGetValue(Of(p.colorValue), out var c))
                    p.colorValue = c;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            if (o is TMP_Text text && colours.TryGetValue(Of(text.color), out var textColour))
                text.color = textColour;
        }

        // --- the table ---

        static Table cached;

        static Table Load()
        {
            if (cached == null)
            {
                var path = $"{Root()}/Scripts/Editor/ThemeMaker.json";
                cached = JsonUtility.FromJson<Table>(File.ReadAllText(path));
            }
            return cached;
        }

        /// <summary>The kit's folder: two above this script, wherever the kit was moved to.</summary>
        static string Root()
        {
            var w = CreateInstance<ThemeMaker>();
            try
            {
                var script = AssetDatabase.GetAssetPath(MonoScript.FromScriptableObject(w));
                return Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(script))).Replace('\\', '/');
            }
            finally
            {
                DestroyImmediate(w);
            }
        }

        static string Title(string name) => CultureInfo.InvariantCulture.TextInfo.ToTitleCase(name);

        static Color[] Colours(Preset p) => Enumerable.Range(0, 5).Select(i => (Color)new Color32((byte)p.colors[i * 3], (byte)p.colors[i * 3 + 1], (byte)p.colors[i * 3 + 2], 255)).ToArray();

        static int Of(Color c)
        {
            Color32 k = c;
            return k.r << 24 | k.g << 16 | k.b << 8 | k.a;
        }

        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            Folder(Path.GetDirectoryName(path).Replace('\\', '/'));
            AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
        }

        // --- painting: the kit's own drawing, as tools/ui_maker.py fitted it ---

        static Color32 Paint(Role role, int[][] values)
        {
            var c = Evaluate(role.coef, values);
            return new Color32((byte)c[0], (byte)c[1], (byte)c[2], (byte)role.alpha);
        }

        static int[] Evaluate(double[] coef, int[][] values)
        {
            int k = values.Length;
            var result = new int[3];
            for (int ch = 0; ch < 3; ch++)
            {
                double x = coef[k + ch];
                for (int i = 0; i < k; i++)
                    x += coef[i] * values[i][ch];
                result[ch] = Mathf.Clamp((int)Math.Round(x, MidpointRounding.ToEven), 0, 255);
            }
            return result;
        }

        /// <summary>The colours a role is made of: the five, then the Label's text and the panel's fill, which
        /// the kit picks so the text reads on the panel (WCAG AA).</summary>
        static int[][] Inputs(Color[] ramp)
        {
            var r = ramp.Select(c => { Color32 k = c; return new int[] { k.r, k.g, k.b }; }).ToArray();
            int[] s = r[1], b = r[2], hi = r[4], white = { 255, 255, 255 };
            var text = Mix(hi, white, 7 / 20.0);
            for (int k = 0; k < 8; k++)
                if (Ratio(Mix(hi, white, k / 20.0), b) >= 4.6)
                {
                    text = Mix(hi, white, k / 20.0);
                    break;
                }
            var fill = Mix(b, s, 1);
            for (int k = 0; k <= 40; k++)
                if (Ratio(text, Mix(b, s, k / 40.0)) >= 4.6)
                {
                    fill = Mix(b, s, k / 40.0);
                    break;
                }
            return r.Append(text).Append(fill).ToArray();
        }

        static int[] Mix(int[] a, int[] b, double t) =>
            Enumerable.Range(0, 3).Select(i => (int)Math.Round(a[i] + (b[i] - a[i]) * t, MidpointRounding.ToEven)).ToArray();

        static double Ratio(int[] a, int[] b)
        {
            double x = Luminance(a), y = Luminance(b);
            return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
        }

        static double Luminance(int[] c)
        {
            double L(int v)
            {
                double s = v / 255.0;
                return s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
            }
            return 0.2126 * L(c[0]) + 0.7152 * L(c[1]) + 0.0722 * L(c[2]);
        }
    }
}
