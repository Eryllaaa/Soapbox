#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Soapbox.Builder.Core;
using Soapbox.Builder.Juice;
using Soapbox.Builder.Painting;
using Soapbox.Builder.Parts;
using Soapbox.Builder.SaveSystem;
using Soapbox.Builder.UI;
using Soapbox.Builder.Vehicle;

namespace Soapbox.EditorTools
{
    /// <summary>
    /// Regenerates the whole Builder-scene UI in a Mario-Kart-inspired style (chunky
    /// rounded panels, thick outlines, bright yellow/blue accents, slight tilts),
    /// following the paper mockup: left panel = category tabs + part grid + undo/redo +
    /// save/test, floating right panel = brush (swatches, size slider 1-10, eraser).
    /// Everything is rewired automatically (PartBrowserUI, BuilderHUD, BrushPanelUI,
    /// StatsPanelUI, ChassisMenuUI, BuilderController._chassisMenu).
    /// </summary>
    public static class SoapboxBuilderUiGenerator
    {
        // ==========================================
        // PALETTE (Mario Kart-ish)
        // ==========================================
        private static readonly Color Cream = new Color32(255, 246, 224, 255);
        private static readonly Color CreamDark = new Color32(238, 223, 191, 255);
        private static readonly Color Navy = new Color32(38, 42, 74, 255);
        private static readonly Color Yellow = new Color32(255, 196, 0, 255);
        private static readonly Color Blue = new Color32(41, 171, 226, 255);
        private static readonly Color Red = new Color32(232, 68, 58, 255);
        private static readonly Color Green = new Color32(62, 197, 75, 255);
        private static readonly Color Orange = new Color32(255, 128, 0, 255);

        private const string SpriteFolder = "Assets/03_Assets/UI";
        private const string RoundedPath = SpriteFolder + "/UI_RoundedRect.png";
        private const string CirclePath = SpriteFolder + "/UI_Circle.png";
        private const string PartButtonPrefabPath = "Assets/02_Prefabs/UI/PB_PartButton_MK.prefab";

        private static Sprite _rounded;
        private static Sprite _circle;
        private static Font _font;

        [MenuItem("Tools/Soapbox/3. Générer UI Builder (Mario Kart)")]
        public static void BuildBuilderUi()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureSprites();

            // --- Scene references -------------------------------------------------
            GameObject canvasGO = GameObject.Find("Canvas");
            if (canvasGO == null) { Debug.LogError("Canvas introuvable dans la scène Builder."); return; }

            BuilderController builder = Object.FindFirstObjectByType<BuilderController>(FindObjectsInactive.Include);
            TexturePainter painter = Object.FindFirstObjectByType<TexturePainter>(FindObjectsInactive.Include);
            VehicleStatsTracker tracker = Object.FindFirstObjectByType<VehicleStatsTracker>(FindObjectsInactive.Include);
            PartCatalog catalog = AssetDatabase.LoadAssetAtPath<PartCatalog>("Assets/05_ScriptableObjects/PartCatalog.asset");
            PartCategory catChassis = AssetDatabase.LoadAssetAtPath<PartCategory>("Assets/05_ScriptableObjects/0_Chassis.asset");
            PartCategory catWheel = AssetDatabase.LoadAssetAtPath<PartCategory>("Assets/05_ScriptableObjects/1_Wheel.asset");
            PartCategory catDeco = AssetDatabase.LoadAssetAtPath<PartCategory>("Assets/05_ScriptableObjects/4_Decoration.asset");

            PartButton partButtonPrefab = EnsurePartButtonPrefab();

            // --- Wipe the old UI --------------------------------------------------
            for (int i = canvasGO.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(canvasGO.transform.GetChild(i).gameObject);

            Transform canvas = canvasGO.transform;

            // ==========================================
            // LEFT PANEL — tabs + part grid + actions (the sketch's tall panel)
            // ==========================================
            GameObject browserPanel = Panel(canvas, "BrowserPanel", Cream);
            RT(browserPanel, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(440f, 950f));
            AddSlideIn(browserPanel, UISlideIn.Entrance.Left, 0f, true);

            PartBrowserUI browserUi = browserPanel.AddComponent<PartBrowserUI>();
            BuilderHUD hud = browserPanel.AddComponent<BuilderHUD>();

            // --- Category tabs (ALL / CHASSIS / WHEEL / DECO) ---
            string[] tabNames = { "ALL", "CHASSIS", "WHEEL", "DECO" };
            PartCategory[] tabCats = { null, catChassis, catWheel, catDeco };
            for (int i = 0; i < 4; i++)
            {
                Button tab = RoundButton(browserPanel.transform, "Tab_" + tabNames[i], tabNames[i],
                    i == 0 ? Yellow : Blue, i == 0 ? Navy : Color.white, 16, _rounded);
                RT(tab.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(14f + i * 104f, -12f), new Vector2(98f, 54f));

                CategoryTabButton tabBtn = tab.gameObject.AddComponent<CategoryTabButton>();
                var so = new SerializedObject(tabBtn);
                so.FindProperty("_browser").objectReferenceValue = browserUi;
                so.FindProperty("_category").objectReferenceValue = tabCats[i];
                so.FindProperty("_selectedColor").colorValue = Yellow;
                so.FindProperty("_normalColor").colorValue = Blue;
                so.FindProperty("_selectedTextColor").colorValue = Navy;
                so.FindProperty("_normalTextColor").colorValue = Color.white;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // --- Scrollable part grid ---
            GameObject scroll = new GameObject("PartScroll", typeof(RectTransform));
            scroll.transform.SetParent(browserPanel.transform, false);
            StretchRT(scroll, new Vector2(14f, 250f), new Vector2(-14f, -78f));
            Image scrollBg = scroll.AddComponent<Image>();
            scrollBg.sprite = _rounded; scrollBg.type = Image.Type.Sliced; scrollBg.color = CreamDark;
            scroll.AddComponent<RectMask2D>();
            ScrollRect scrollRect = scroll.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;

            GameObject content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(scroll.transform, false);
            RectTransform contentRT = content.GetComponent<RectTransform>();
            contentRT.anchorMin = new Vector2(0f, 1f); contentRT.anchorMax = new Vector2(1f, 1f);
            contentRT.pivot = new Vector2(0.5f, 1f); contentRT.anchoredPosition = Vector2.zero;
            GridLayoutGroup grid = content.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(120f, 120f);
            grid.spacing = new Vector2(12f, 12f);
            grid.padding = new RectOffset(12, 12, 12, 12);
            grid.childAlignment = TextAnchor.UpperCenter;
            ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scrollRect.content = contentRT;
            scrollRect.viewport = scroll.GetComponent<RectTransform>();

            // --- Small utility row (undo / redo / copy / delete / load / kart) ---
            string[] smallNames = { "UNDO", "REDO", "COPY", "DEL", "LOAD", "KART" };
            Color[] smallColors = { Blue, Blue, Blue, Red, Blue, Orange };
            Button[] smallButtons = new Button[6];
            for (int i = 0; i < 6; i++)
            {
                smallButtons[i] = RoundButton(browserPanel.transform, "Btn_" + smallNames[i], smallNames[i],
                    smallColors[i], Color.white, 13, _rounded);
                RT(smallButtons[i].gameObject, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                    new Vector2(14f + i * 68f, 192f), new Vector2(62f, 48f));
            }

            // --- Kart name field ---
            InputField nameField = MakeInputField(browserPanel.transform, "NameField", "Nom du kart...");
            RT(nameField.gameObject, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 136f), new Vector2(-28f, 46f));

            // --- SAVE + TEST (the sketch's bottom-right actions) ---
            Button saveBtn = RoundButton(browserPanel.transform, "Btn_Save", "SAVE", Blue, Color.white, 24, _rounded);
            RT(saveBtn.gameObject, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(14f, 20f), new Vector2(160f, 96f));
            AddOutline(saveBtn.GetComponentInChildren<Text>(), Navy);

            Button testBtn = RoundButton(browserPanel.transform, "Btn_Test", "TEST !", Yellow, Navy, 30, _rounded);
            RT(testBtn.gameObject, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(186f, 20f), new Vector2(240f, 96f));
            Text testLabel = testBtn.GetComponentInChildren<Text>();
            AddOutline(testLabel, Color.white);
            // Pulse the label (not the Button root, which the hover juice animates).
            testLabel.gameObject.AddComponent<UIPulse>();

            // ==========================================
            // BRUSH PANEL — floating top-right (sketch)
            // ==========================================
            GameObject brushPanel = Panel(canvas, "BrushPanel", Cream);
            RT(brushPanel, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(320f, 440f));
            AddSlideIn(brushPanel, UISlideIn.Entrance.Right, 0.08f, true);
            BrushPanelUI brushUi = brushPanel.AddComponent<BrushPanelUI>();

            Text brushTitle = MakeText(brushPanel.transform, "Title", "BRUSH", 30, FontStyle.BoldAndItalic, Navy);
            RT(brushTitle.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -12f), new Vector2(280f, 40f));
            AddOutline(brushTitle, Yellow);

            Button toggleBtn = RoundButton(brushPanel.transform, "Btn_Toggle", "Brush: OFF", Blue, Color.white, 18, _rounded);
            RT(toggleBtn.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -60f), new Vector2(210f, 46f));

            // --- Colour swatches (2 rows of 3, like the sketch's blobs) ---
            Color[] swatchCols = { Red, Orange, Yellow, Green, Blue, Navy };
            Button[] swatches = new Button[swatchCols.Length];
            for (int i = 0; i < swatchCols.Length; i++)
            {
                swatches[i] = RoundButton(brushPanel.transform, "Swatch_" + i, "", swatchCols[i], Color.white, 12, _circle);
                RT(swatches[i].gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(-62f + (i % 3) * 62f, -122f - (i / 3) * 60f), new Vector2(48f, 48f));
            }

            // --- SIZE 1 ----o---- 10 ---
            Text sizeLabel = MakeText(brushPanel.transform, "SizeLabel", "SIZE", 20, FontStyle.BoldAndItalic, Navy);
            RT(sizeLabel.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(20f, -250f), new Vector2(80f, 30f));

            Text one = MakeText(brushPanel.transform, "SizeMin", "1", 18, FontStyle.Bold, Navy);
            RT(one.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -286f), new Vector2(24f, 30f));
            Text ten = MakeText(brushPanel.transform, "SizeMax", "10", 18, FontStyle.Bold, Navy);
            RT(ten.gameObject, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-14f, -286f), new Vector2(34f, 30f));

            Slider sizeSlider = MakeSlider(brushPanel.transform, "SizeSlider");
            RT(sizeSlider.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -284f), new Vector2(-96f, 30f));

            // --- ERASER ---
            Button eraserBtn = RoundButton(brushPanel.transform, "Btn_Eraser", "ERASER", Color.white, Navy, 18, _rounded);
            RT(eraserBtn.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -336f), new Vector2(150f, 52f));

            // ==========================================
            // STATS PANEL — bottom-right, discreet
            // ==========================================
            GameObject statsPanel = Panel(canvas, "StatsPanel", Cream);
            RT(statsPanel, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-30f, 30f), new Vector2(310f, 250f));
            AddSlideIn(statsPanel, UISlideIn.Entrance.Bottom, 0.16f, true);
            StatsPanelUI statsUi = statsPanel.AddComponent<StatsPanelUI>();

            Text statsTitle = MakeText(statsPanel.transform, "Title", "STATS", 24, FontStyle.BoldAndItalic, Navy);
            RT(statsTitle.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -10f), new Vector2(200f, 32f));
            AddOutline(statsTitle, Yellow);

            Text statsText = MakeText(statsPanel.transform, "Text", "", 16, FontStyle.Bold, Navy);
            statsText.alignment = TextAnchor.UpperLeft;
            StretchRT(statsText.gameObject, new Vector2(18f, 12f), new Vector2(-18f, -48f));

            // ==========================================
            // STATUS TEXT — floating bottom-centre toast
            // ==========================================
            Text statusText = MakeText(canvas, "StatusText", "", 22, FontStyle.BoldAndItalic, Color.white);
            RT(statusText.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(120f, 18f), new Vector2(760f, 36f));
            AddOutline(statusText, Navy);
            statusText.gameObject.AddComponent<CanvasGroup>();
            statusText.gameObject.AddComponent<UIStatusToast>(); // pop + auto fade-out on change

            // ==========================================
            // BACK BUTTON — only visible while test-driving
            // ==========================================
            Button backBtn = RoundButton(canvas, "Btn_Back", "RETOUR", Red, Color.white, 26, _rounded);
            RT(backBtn.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -24f), new Vector2(230f, 72f));
            AddOutline(backBtn.GetComponentInChildren<Text>(), Navy);
            AddSlideIn(backBtn.gameObject, UISlideIn.Entrance.Top, 0f, true); // drops in when shown
            backBtn.gameObject.SetActive(false); // BuilderHUD reveals it on Test

            // ==========================================
            // CHASSIS MENU — full-screen modal
            // ==========================================
            GameObject chassisMenu = new GameObject("ChassisMenu", typeof(RectTransform));
            chassisMenu.transform.SetParent(canvas, false);
            StretchRT(chassisMenu, Vector2.zero, Vector2.zero);
            Image dim = chassisMenu.AddComponent<Image>();
            dim.color = new Color(Navy.r, Navy.g, Navy.b, 0.62f);
            chassisMenu.AddComponent<CanvasGroup>();
            AddSlideIn(chassisMenu, UISlideIn.Entrance.None, 0f, false); // fade only
            ChassisMenuUI chassisUi = chassisMenu.AddComponent<ChassisMenuUI>();

            GameObject window = Panel(chassisMenu.transform, "Window", Cream);
            RT(window, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 540f));
            AddSlideIn(window, UISlideIn.Entrance.ScalePop, 0.05f, false);

            Text chassisTitle = MakeText(window.transform, "Title", "CHOISIS TON CHASSIS !", 40, FontStyle.BoldAndItalic, Navy);
            RT(chassisTitle.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -22f), new Vector2(860f, 52f));
            AddOutline(chassisTitle, Yellow);

            GameObject chassisContent = new GameObject("Content", typeof(RectTransform));
            chassisContent.transform.SetParent(window.transform, false);
            StretchRT(chassisContent, new Vector2(30f, 30f), new Vector2(-30f, -90f));
            GridLayoutGroup chassisGrid = chassisContent.AddComponent<GridLayoutGroup>();
            chassisGrid.cellSize = new Vector2(180f, 180f);
            chassisGrid.spacing = new Vector2(24f, 24f);
            chassisGrid.childAlignment = TextAnchor.MiddleCenter;

            // ==========================================
            // WIRING (SerializedObject, like the menu generator)
            // ==========================================
            var browserSO = new SerializedObject(browserUi);
            browserSO.FindProperty("_catalog").objectReferenceValue = catalog;
            browserSO.FindProperty("_builder").objectReferenceValue = builder;
            browserSO.FindProperty("_content").objectReferenceValue = content.transform;
            browserSO.FindProperty("_buttonPrefab").objectReferenceValue = partButtonPrefab;
            browserSO.ApplyModifiedPropertiesWithoutUndo();

            var hudSO = new SerializedObject(hud);
            hudSO.FindProperty("_builder").objectReferenceValue = builder;
            hudSO.FindProperty("_saveButton").objectReferenceValue = saveBtn;
            hudSO.FindProperty("_loadButton").objectReferenceValue = smallButtons[4];
            hudSO.FindProperty("_deleteButton").objectReferenceValue = smallButtons[3];
            hudSO.FindProperty("_duplicateButton").objectReferenceValue = smallButtons[2];
            hudSO.FindProperty("_testButton").objectReferenceValue = testBtn;
            hudSO.FindProperty("_undoButton").objectReferenceValue = smallButtons[0];
            hudSO.FindProperty("_redoButton").objectReferenceValue = smallButtons[1];
            hudSO.FindProperty("_chassisButton").objectReferenceValue = smallButtons[5];
            hudSO.FindProperty("_nameField").objectReferenceValue = nameField;
            hudSO.FindProperty("_statusText").objectReferenceValue = statusText;
            hudSO.FindProperty("_backButton").objectReferenceValue = backBtn;
            SerializedProperty hidden = hudSO.FindProperty("_hiddenWhileTesting");
            hidden.arraySize = 3;
            hidden.GetArrayElementAtIndex(0).objectReferenceValue = browserPanel;
            hidden.GetArrayElementAtIndex(1).objectReferenceValue = brushPanel;
            hidden.GetArrayElementAtIndex(2).objectReferenceValue = statsPanel;
            hudSO.ApplyModifiedPropertiesWithoutUndo();

            var brushSO = new SerializedObject(brushUi);
            brushSO.FindProperty("_builder").objectReferenceValue = builder;
            brushSO.FindProperty("_painter").objectReferenceValue = painter;
            brushSO.FindProperty("_toggleButton").objectReferenceValue = toggleBtn;
            brushSO.FindProperty("_toggleLabel").objectReferenceValue = toggleBtn.GetComponentInChildren<Text>();
            brushSO.FindProperty("_eraserButton").objectReferenceValue = eraserBtn;
            brushSO.FindProperty("_sizeSlider").objectReferenceValue = sizeSlider;
            SerializedProperty swBtns = brushSO.FindProperty("_swatchButtons");
            SerializedProperty swCols = brushSO.FindProperty("_swatchColors");
            swBtns.arraySize = swatches.Length;
            swCols.arraySize = swatchCols.Length;
            for (int i = 0; i < swatches.Length; i++)
            {
                swBtns.GetArrayElementAtIndex(i).objectReferenceValue = swatches[i];
                swCols.GetArrayElementAtIndex(i).colorValue = swatchCols[i];
            }
            brushSO.ApplyModifiedPropertiesWithoutUndo();

            var statsSO = new SerializedObject(statsUi);
            statsSO.FindProperty("_tracker").objectReferenceValue = tracker;
            statsSO.FindProperty("_text").objectReferenceValue = statsText;
            statsSO.ApplyModifiedPropertiesWithoutUndo();

            var chassisSO = new SerializedObject(chassisUi);
            chassisSO.FindProperty("_builder").objectReferenceValue = builder;
            chassisSO.FindProperty("_catalog").objectReferenceValue = catalog;
            chassisSO.FindProperty("_content").objectReferenceValue = chassisContent.transform;
            chassisSO.FindProperty("_buttonPrefab").objectReferenceValue = partButtonPrefab;
            chassisSO.FindProperty("_browser").objectReferenceValue = browserUi;
            chassisSO.FindProperty("_afterPickCategory").objectReferenceValue = catWheel;
            chassisSO.ApplyModifiedPropertiesWithoutUndo();

            if (builder != null)
            {
                var builderSO = new SerializedObject(builder);
                builderSO.FindProperty("_chassisMenu").objectReferenceValue = chassisMenu;
                builderSO.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Selection.activeGameObject = canvasGO;
            Debug.Log("✅ UI Builder (Mario Kart) générée et câblée !");
        }

        // ==========================================
        // PART BUTTON PREFAB (grid entry, MK style)
        // ==========================================
        private static PartButton EnsurePartButtonPrefab()
        {
            GameObject root = new GameObject("PB_PartButton_MK", typeof(RectTransform));
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(120f, 120f);

            Image bg = root.AddComponent<Image>();
            bg.sprite = _rounded; bg.type = Image.Type.Sliced; bg.color = Color.white;
            Button button = root.AddComponent<Button>();
            button.targetGraphic = bg;
            root.AddComponent<UIButtonJuice>();
            root.AddComponent<UIPopInStagger>(); // grid entries cascade in
            PartButton part = root.AddComponent<PartButton>();

            GameObject iconGO = new GameObject("Icon", typeof(RectTransform));
            iconGO.transform.SetParent(root.transform, false);
            StretchRT(iconGO, new Vector2(10f, 34f), new Vector2(-10f, -10f));
            Image icon = iconGO.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            Text label = MakeText(root.transform, "Label", "Part", 14, FontStyle.Bold, Navy);
            RT(label.gameObject, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 4f), new Vector2(-8f, 26f));
            label.raycastTarget = false;

            var so = new SerializedObject(part);
            so.FindProperty("_icon").objectReferenceValue = icon;
            so.FindProperty("_label").objectReferenceValue = label;
            so.ApplyModifiedPropertiesWithoutUndo();

            EnsureFolder("Assets/02_Prefabs/UI");
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PartButtonPrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<PartButton>();
        }

        // ==========================================
        // GENERATED SPRITES (rounded rect + circle, thick navy outline)
        // ==========================================
        private static void EnsureSprites()
        {
            EnsureFolder(SpriteFolder);
            WriteRoundedSprite(RoundedPath, 96, 26f, 7f, false);
            WriteRoundedSprite(CirclePath, 64, 0f, 5f, true);
            AssetDatabase.Refresh();

            ConfigureSpriteImport(RoundedPath, new Vector4(36f, 36f, 36f, 36f));
            ConfigureSpriteImport(CirclePath, Vector4.zero);

            _rounded = AssetDatabase.LoadAssetAtPath<Sprite>(RoundedPath);
            _circle = AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath);
        }

        private static void WriteRoundedSprite(string path, int size, float radius, float outlineWidth, bool circle)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f - 2f;
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - center;
                    float d = circle
                        ? p.magnitude - half
                        : RoundedRectSDF(p, new Vector2(half, half), radius);

                    float alpha = Mathf.Clamp01(0.5f - d);                    // 1px AA on the silhouette
                    float t = Mathf.Clamp01(d + outlineWidth + 0.5f);          // fill -> outline blend
                    Color c = Color.Lerp(Color.white, Navy, t);
                    tex.SetPixel(x, y, new Color(c.r, c.g, c.b, alpha));
                }
            }

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static float RoundedRectSDF(Vector2 p, Vector2 half, float r)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - (half - Vector2.one * r);
            Vector2 qMax = Vector2.Max(q, Vector2.zero);
            return qMax.magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
        }

        private static void ConfigureSpriteImport(string path, Vector4 border)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        // ==========================================
        // SMALL CREATION HELPERS (KISS & DRY)
        // ==========================================
        private static void AddSlideIn(GameObject go, UISlideIn.Entrance direction, float delay, bool idleFloat)
        {
            UISlideIn slide = go.AddComponent<UISlideIn>();
            var so = new SerializedObject(slide);
            so.FindProperty("_direction").enumValueIndex = (int)direction;
            so.FindProperty("_delay").floatValue = delay;
            so.FindProperty("_idleFloat").boolValue = idleFloat;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject Panel(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.sprite = _rounded; img.type = Image.Type.Sliced; img.color = color;
            return go;
        }

        private static Button RoundButton(Transform parent, string name, string label, Color fill, Color textColor, int fontSize, Sprite sprite)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.sprite = sprite; img.type = sprite == _rounded ? Image.Type.Sliced : Image.Type.Simple; img.color = fill;
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            if (!string.IsNullOrEmpty(label))
            {
                Text txt = MakeText(go.transform, "Text", label, fontSize, FontStyle.BoldAndItalic, textColor);
                StretchRT(txt.gameObject, Vector2.zero, Vector2.zero);
            }
            return btn;
        }

        private static Text MakeText(Transform parent, string name, string content, int fontSize, FontStyle style, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Text txt = go.AddComponent<Text>();
            txt.text = content;
            txt.font = _font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            return txt;
        }

        private static void AddOutline(Text text, Color color)
        {
            if (text == null) return;
            Outline outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(2f, -2f);
        }

        private static InputField MakeInputField(Transform parent, string name, string placeholderText)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.sprite = _rounded; img.type = Image.Type.Sliced; img.color = Color.white;

            InputField field = go.AddComponent<InputField>();

            Text txt = MakeText(go.transform, "Text", "", 18, FontStyle.Bold, Navy);
            txt.alignment = TextAnchor.MiddleLeft;
            txt.supportRichText = false;
            StretchRT(txt.gameObject, new Vector2(14f, 4f), new Vector2(-14f, -4f));

            Text placeholder = MakeText(go.transform, "Placeholder", placeholderText, 18, FontStyle.Italic, new Color(0.45f, 0.45f, 0.5f));
            placeholder.alignment = TextAnchor.MiddleLeft;
            StretchRT(placeholder.gameObject, new Vector2(14f, 4f), new Vector2(-14f, -4f));

            field.textComponent = txt;
            field.placeholder = placeholder;
            return field;
        }

        private static Slider MakeSlider(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Slider slider = go.AddComponent<Slider>();

            GameObject bg = new GameObject("Background", typeof(RectTransform));
            bg.transform.SetParent(go.transform, false);
            RT(bg, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 12f));
            Image bgImg = bg.AddComponent<Image>();
            bgImg.sprite = _rounded; bgImg.type = Image.Type.Sliced; bgImg.color = CreamDark;

            GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            RT(fillArea, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-24f, 12f));

            GameObject fill = new GameObject("Fill", typeof(RectTransform));
            fill.transform.SetParent(fillArea.transform, false);
            fill.GetComponent<RectTransform>().sizeDelta = new Vector2(12f, 0f);
            Image fillImg = fill.AddComponent<Image>();
            fillImg.sprite = _rounded; fillImg.type = Image.Type.Sliced; fillImg.color = Yellow;

            GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(go.transform, false);
            StretchRT(handleArea, new Vector2(12f, 0f), new Vector2(-12f, 0f));

            GameObject handle = new GameObject("Handle", typeof(RectTransform));
            handle.transform.SetParent(handleArea.transform, false);
            handle.GetComponent<RectTransform>().sizeDelta = new Vector2(26f, 26f);
            Image handleImg = handle.AddComponent<Image>();
            handleImg.sprite = _circle; handleImg.color = Color.white;

            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.targetGraphic = handleImg;
            slider.minValue = 1f;
            slider.maxValue = 10f;
            slider.wholeNumbers = true;
            slider.value = 3f;
            return slider;
        }

        private static void RT(GameObject go, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        /// <summary>Stretches to the parent with pixel offsets (min = bottom-left inset, max = top-right inset).</summary>
        private static void StretchRT(GameObject go, Vector2 offsetMin, Vector2 offsetMax)
        {
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
#endif
