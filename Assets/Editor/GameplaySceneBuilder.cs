#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SkylineEscape.EditorTools
{
    /// <summary>
    /// Menu: Skyline Escape > Build Gameplay Scene (Placeholders).
    /// Generates materials, placeholder prefabs, WorldTheme assets and Assets/Scenes/Gameplay.unity
    /// with every component and reference wired. Safe to re-run: assets are overwritten, the scene is rebuilt.
    /// </summary>
    public static class GameplaySceneBuilder
    {
        const string Root = "Assets/Prefabs/Placeholders";
        const string MatDir = "Assets/Materials/Placeholders";
        const string ThemeDir = "Assets/ScriptableObjects/Worlds";
        const string ScenePath = "Assets/Scenes/Gameplay.unity";
        const float LaneWidth = 2.5f;
        const float TileLength = 20f;

        static Shader litShader;

        [MenuItem("Skyline Escape/Build Gameplay Scene (Placeholders)")]
        public static void Build()
        {
            foreach (var d in new[] { Root, MatDir, ThemeDir, "Assets/Scenes", "Assets/Settings" })
                Directory.CreateDirectory(d);

            EnsureRenderPipeline();
            litShader = GraphicsSettings.currentRenderPipeline != null
                ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
            if (litShader == null) litShader = Shader.Find("Standard");

            if (Resources.Load<TMP_Settings>("TMP Settings") == null)
                Debug.LogWarning("TMP Essential Resources not imported: use Window > TextMeshPro > Import TMP Essential Resources, " +
                                 "otherwise HUD text will not render.");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------- materials ----------
            var mRoad = Mat("Road", new Color(0.17f, 0.17f, 0.2f));
            var mLine = Mat("LaneLine", new Color(0.9f, 0.9f, 0.9f));
            var mRail = Mat("Rail", new Color(1f, 0.8f, 0.1f));
            var mLow = Mat("ObstacleLow", new Color(1f, 0.5f, 0.1f));
            var mHigh = Mat("ObstacleHigh", new Color(0.8f, 0.2f, 0.75f));
            var mFull = Mat("ObstacleFull", new Color(0.85f, 0.15f, 0.15f));
            var mPost = Mat("Post", new Color(0.35f, 0.35f, 0.4f));
            var mCoin = Mat("Coin", new Color(1f, 0.82f, 0.1f));
            var mGem = Mat("Gem", new Color(0.2f, 0.9f, 1f));
            var mPlayer = Mat("Player", new Color(0.2f, 0.8f, 0.6f));
            var mNose = Mat("PlayerNose", Color.white);
            var mBuildA = Mat("BuildingA", new Color(0.45f, 0.5f, 0.6f));
            var mBuildB = Mat("BuildingB", new Color(0.6f, 0.5f, 0.45f));

            // ---------- prefabs ----------
            string[] worldNames = { "ModernCity", "TropicalIsland", "SnowMountains", "NeonCity", "LostKingdom" };
            Color[] roadCols = {
                new Color(0.17f, 0.17f, 0.2f), new Color(0.75f, 0.65f, 0.45f), new Color(0.8f, 0.85f, 0.9f),
                new Color(0.1f, 0.06f, 0.2f), new Color(0.55f, 0.42f, 0.28f) };
            Color[] sky = {
                new Color(0.55f, 0.75f, 0.95f), new Color(0.35f, 0.8f, 0.9f), new Color(0.8f, 0.88f, 0.95f),
                new Color(0.06f, 0.04f, 0.14f), new Color(0.95f, 0.75f, 0.45f) };
            Color[] fog = {
                new Color(0.75f, 0.85f, 0.95f), new Color(0.7f, 0.9f, 0.9f), new Color(0.9f, 0.93f, 0.97f),
                new Color(0.15f, 0.05f, 0.25f), new Color(0.9f, 0.8f, 0.6f) };

            var buildingA = SavePrefab("Building_A", () => Prim(PrimitiveType.Cube, "Building_A", null, new Vector3(0, 4, 0), new Vector3(4, 8, 4), mBuildA, false));
            var buildingB = SavePrefab("Building_B", () => Prim(PrimitiveType.Cube, "Building_B", null, new Vector3(0, 7, 0), new Vector3(5, 14, 5), mBuildB, false));

            var low = SavePrefab("Obstacle_Low", () =>
            {
                var r = Prim(PrimitiveType.Cube, "Obstacle_Low", null, new Vector3(0, 0.5f, 0), new Vector3(2f, 1f, 1f), mLow, true);
                r.GetComponent<Collider>().isTrigger = true;
                r.AddComponent<Obstacle>().kind = ObstacleKind.Low;
                return r;
            });

            var high = SavePrefab("Obstacle_High", () =>
            {
                var r = new GameObject("Obstacle_High");
                var bc = r.AddComponent<BoxCollider>();            // only the bar blocks; posts are visual
                bc.isTrigger = true; bc.center = new Vector3(0, 1.5f, 0); bc.size = new Vector3(2.2f, 0.6f, 0.8f);
                r.AddComponent<Obstacle>().kind = ObstacleKind.High;
                Prim(PrimitiveType.Cube, "Bar", r.transform, new Vector3(0, 1.5f, 0), new Vector3(2.2f, 0.6f, 0.8f), mHigh, false);
                Prim(PrimitiveType.Cube, "PostL", r.transform, new Vector3(-1.05f, 0.6f, 0), new Vector3(0.15f, 1.2f, 0.15f), mPost, false);
                Prim(PrimitiveType.Cube, "PostR", r.transform, new Vector3(1.05f, 0.6f, 0), new Vector3(0.15f, 1.2f, 0.15f), mPost, false);
                return r;
            });

            var full = SavePrefab("Obstacle_Full", () =>
            {
                var r = Prim(PrimitiveType.Cube, "Obstacle_Full", null, new Vector3(0, 1.1f, 0), new Vector3(2f, 2.2f, 4f), mFull, true);
                r.GetComponent<Collider>().isTrigger = true;
                r.AddComponent<Obstacle>().kind = ObstacleKind.Full;
                return r;
            });

            var coin = SavePrefab("Coin", () => MakePickup("Coin", mCoin, PrimitiveType.Cylinder, new Vector3(0.6f, 0.06f, 0.6f), new Vector3(90, 0, 0), 0.5f, PickupKind.Coin, 1));
            var gem = SavePrefab("Gem", () => MakePickup("Gem", mGem, PrimitiveType.Cube, new Vector3(0.5f, 0.5f, 0.5f), new Vector3(45, 45, 0), 0.5f, PickupKind.Gem, 1));

            var puTypes = (PowerUpType[])Enum.GetValues(typeof(PowerUpType));
            var puColors = new[] {
                new Color(0.9f, 0.2f, 0.2f), new Color(0.2f, 0.8f, 1f), new Color(1f, 0.9f, 0.1f),
                new Color(0.3f, 0.9f, 0.3f), new Color(0.7f, 0.3f, 1f), new Color(1f, 0.6f, 0.1f) };
            var puPrefabs = new GameObject[puTypes.Length];
            for (int i = 0; i < puTypes.Length; i++)
            {
                var t = puTypes[i];
                var m = Mat("PowerUp_" + t, puColors[i]);
                puPrefabs[i] = SavePrefab("PowerUp_" + t, () =>
                {
                    var r = new GameObject("PowerUp_" + t);
                    var sc = r.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 0.7f;
                    r.AddComponent<PowerUpPickup>().type = t;
                    Prim(PrimitiveType.Sphere, "Visual", r.transform, Vector3.zero, Vector3.one * 0.7f, m, false);
                    Prim(PrimitiveType.Cube, "Marker", r.transform, Vector3.zero, new Vector3(0.45f, 0.45f, 0.45f), mLine, false); // so rotation is visible
                    return r;
                });
            }

            // ---------- world themes ----------
            var themes = new WorldTheme[5];
            for (int i = 0; i < 5; i++)
            {
                int w = i;
                var road = Mat("Road_" + worldNames[w], roadCols[w]);
                var ground = SavePrefab("Ground_" + worldNames[w], () => MakeGround(road, mLine, mRail));

                string p = $"{ThemeDir}/World_{worldNames[w]}.asset";
                var th = AssetDatabase.LoadAssetAtPath<WorldTheme>(p);
                if (th == null) { th = ScriptableObject.CreateInstance<WorldTheme>(); AssetDatabase.CreateAsset(th, p); }
                th.displayName = worldNames[w];
                th.groundPrefab = ground;
                th.sideDecorPrefabs = new[] { buildingA, buildingB };
                th.lowObstacles = new[] { low };
                th.highObstacles = new[] { high };
                th.fullObstacles = new[] { full };
                th.skyColor = sky[w]; th.fogColor = fog[w]; th.fogDensity = 0.012f;
                EditorUtility.SetDirty(th);
                themes[w] = th;
            }
            AssetDatabase.SaveAssets();

            // ---------- scene ----------
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional; light.intensity = 1.1f; light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var player = new GameObject("Player") { tag = "Player" };
            var rb = player.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            var cap = player.AddComponent<CapsuleCollider>(); cap.radius = 0.4f; cap.height = 2f; cap.center = new Vector3(0, 1, 0);
            var pc = player.AddComponent<PlayerController>();
            Prim(PrimitiveType.Capsule, "Visual", player.transform, new Vector3(0, 1, 0), new Vector3(0.8f, 1f, 0.8f), mPlayer, false);
            Prim(PrimitiveType.Cube, "Nose", player.transform, new Vector3(0, 1.4f, 0.4f), new Vector3(0.25f, 0.2f, 0.25f), mNose, false);

            var managers = new GameObject("Managers");
            managers.AddComponent<GameManager>();
            managers.AddComponent<SaveManager>();
            var pum = managers.AddComponent<PowerUpManager>();
            var swipe = managers.AddComponent<SwipeInput>();
            managers.AddComponent<RunShortcuts>();
            SetRef(pum, "player", pc);
            SetRef(pc, "input", swipe);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = sky[0];
            cam.nearClipPlane = 0.3f; cam.farClipPlane = 250f; cam.fieldOfView = 60f;
            camGo.AddComponent<AudioListener>();
            var fc = camGo.AddComponent<FollowCamera>();
            camGo.transform.position = new Vector3(0, 4.2f, -7f);
            camGo.transform.LookAt(new Vector3(0, 1.2f, 6f));
            SetRef(fc, "target", player.transform);

            var spawnerGo = new GameObject("LevelSpawner");
            var spawner = spawnerGo.AddComponent<LevelSpawner>();
            {
                var so = new SerializedObject(spawner);
                so.FindProperty("player").objectReferenceValue = player.transform;
                so.FindProperty("coinPrefab").objectReferenceValue = coin;
                so.FindProperty("gemPrefab").objectReferenceValue = gem;
                SetArray(so.FindProperty("worlds"), themes);
                SetArray(so.FindProperty("powerUpPrefabs"), puPrefabs);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            BuildUi(puTypes, puColors);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.65f);

            // ---------- project settings ----------
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("Skyline Escape: Gameplay scene built at " + ScenePath + ". Press Play.");
        }

        // ================= helpers =================

        static void EnsureRenderPipeline()
        {
            if (GraphicsSettings.defaultRenderPipeline != null) return;
            try
            {
                var asm = AppDomain.CurrentDomain.GetAssemblies();
                Type assetType = asm.Select(a => a.GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset")).FirstOrDefault(t => t != null);
                Type dataType = asm.Select(a => a.GetType("UnityEngine.Rendering.Universal.UniversalRendererData")).FirstOrDefault(t => t != null);
                if (assetType == null || dataType == null) throw new Exception("URP package not loaded yet");

                var data = ScriptableObject.CreateInstance(dataType);
                AssetDatabase.CreateAsset(data, "Assets/Settings/URP_Renderer.asset");
                var create = assetType.GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .First(m => m.Name == "Create" && m.GetParameters().Length == 1);
                var rp = (RenderPipelineAsset)create.Invoke(null, new object[] { data });
                AssetDatabase.CreateAsset(rp, "Assets/Settings/URP_Asset.asset");
                GraphicsSettings.defaultRenderPipeline = rp;
                QualitySettings.renderPipeline = rp;
                Debug.Log("Created and assigned a URP pipeline asset in Assets/Settings.");
            }
            catch (Exception e)
            {
                Debug.LogWarning("Could not auto-create a URP asset (" + e.Message + "). Materials fall back to the Standard shader; " +
                                 "create a URP asset and rebuild if you want URP materials.");
            }
        }

        static Material Mat(string name, Color c)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(litShader); AssetDatabase.CreateAsset(m, path); }
            m.shader = litShader;
            m.color = c;
            EditorUtility.SetDirty(m);
            return m;
        }

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (parent) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static GameObject SavePrefab(string name, Func<GameObject> make)
        {
            var go = make();
            go.name = name;
            go.transform.position = Vector3.zero;
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{Root}/{name}.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        static GameObject MakeGround(Material road, Material line, Material rail)
        {
            var r = new GameObject("Ground");
            Prim(PrimitiveType.Cube, "Road", r.transform, new Vector3(0, -0.1f, 0), new Vector3(9f, 0.2f, TileLength), road, false);
            foreach (float x in new[] { -LaneWidth * 0.5f, LaneWidth * 0.5f })
                Prim(PrimitiveType.Cube, "LaneLine", r.transform, new Vector3(x, 0.011f, 0), new Vector3(0.08f, 0.02f, TileLength), line, false);
            foreach (float x in new[] { -4.7f, 4.7f })
                Prim(PrimitiveType.Cube, "Rail", r.transform, new Vector3(x, 0.25f, 0), new Vector3(0.3f, 0.5f, TileLength), rail, false);
            return r;
        }

        static GameObject MakePickup(string name, Material m, PrimitiveType shape, Vector3 scale, Vector3 euler, float radius, PickupKind kind, int value)
        {
            var r = new GameObject(name);
            var sc = r.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = radius;
            var c = r.AddComponent<Coin>(); c.kind = kind; c.value = value;
            var v = Prim(shape, "Visual", r.transform, Vector3.zero, scale, m, false);
            v.transform.localRotation = Quaternion.Euler(euler);
            return r;
        }

        static void SetRef(UnityEngine.Object target, string prop, UnityEngine.Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(prop);
            if (p == null) { Debug.LogError($"Missing serialized field '{prop}' on {target.GetType().Name}"); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetArray(SerializedProperty arr, UnityEngine.Object[] items)
        {
            arr.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        // ================= UI =================

        static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        /// <summary>Anchor == pivot, so pos is an offset from that point of the parent.</summary>
        static void Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = r.pivot = anchor;
            r.anchoredPosition = pos; r.sizeDelta = size;
        }

        static TMP_Text Label(Transform parent, string name, string text, float fontSize, TextAlignmentOptions align,
            Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var r = Rect(name, parent);
            Place(r, anchor, pos, size);
            var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = fontSize; t.alignment = align; t.color = Color.white;
            t.raycastTarget = false;
            return t;
        }

        static Button MakeButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color col)
        {
            var r = Rect(name, parent);
            Place(r, anchor, pos, size);
            var img = r.gameObject.AddComponent<Image>(); img.color = col;
            var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = img;
            var t = Label(r, "Label", label, 48, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            t.GetComponent<RectTransform>().anchorMin = Vector2.zero;
            t.GetComponent<RectTransform>().anchorMax = Vector2.one;
            t.GetComponent<RectTransform>().sizeDelta = Vector2.zero;
            return b;
        }

        static GameObject MakePanel(Transform parent, string name)
        {
            var r = Rect(name, parent);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            var img = r.gameObject.AddComponent<Image>(); img.color = new Color(0, 0, 0, 0.7f);
            r.gameObject.SetActive(false);
            return r.gameObject;
        }

        static void BuildUi(PowerUpType[] puTypes, Color[] puColors)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
            var module = es.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();

            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var hud = canvasGo.AddComponent<HudController>();
            var ct = canvasGo.transform;

            var TL = new Vector2(0, 1); var TC = new Vector2(0.5f, 1); var TR = new Vector2(1, 1);
            var BL = new Vector2(0, 0); var BC = new Vector2(0.5f, 0); var C = new Vector2(0.5f, 0.5f);

            var score = Label(ct, "ScoreText", "0", 64, TextAlignmentOptions.Left, TL, new Vector2(40, -40), new Vector2(520, 80));
            var coins = Label(ct, "CoinText", "0", 44, TextAlignmentOptions.Left, TL, new Vector2(40, -125), new Vector2(520, 60));
            coins.color = new Color(1f, 0.82f, 0.1f);
            var dist = Label(ct, "DistanceText", "0 m", 44, TextAlignmentOptions.Center, TC, new Vector2(0, -40), new Vector2(400, 60));
            var obj = Label(ct, "ObjectiveText", "", 36, TextAlignmentOptions.Center, TC, new Vector2(0, -105), new Vector2(700, 50));
            Label(ct, "ControlsHint", "Arrows/WASD  |  Space = jump  |  R = restart  |  P = pause", 28,
                TextAlignmentOptions.Center, BC, new Vector2(0, 20), new Vector2(1000, 40)).color = new Color(1, 1, 1, 0.6f);

            var pause = MakeButton(ct, "PauseButton", "II", TR, new Vector2(-40, -40), new Vector2(120, 120), new Color(0, 0, 0, 0.5f));

            // power-up timer icons (radial fill, hidden until active)
            var icons = new Image[puTypes.Length];
            for (int i = 0; i < puTypes.Length; i++)
            {
                var r = Rect("Icon_" + puTypes[i], ct);
                Place(r, BL, new Vector2(40 + i * 110, 70), new Vector2(90, 90));
                var img = r.gameObject.AddComponent<Image>();
                img.color = puColors[i];
                img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
                img.type = Image.Type.Filled; img.fillMethod = Image.FillMethod.Radial360; img.fillAmount = 1f;
                img.raycastTarget = false;
                r.gameObject.SetActive(false);
                icons[i] = img;
            }

            // panels
            var pausePanel = MakePanel(ct, "PausePanel");
            Label(pausePanel.transform, "Title", "PAUSED", 96, TextAlignmentOptions.Center, C, new Vector2(0, 250), new Vector2(900, 140));
            var resume = MakeButton(pausePanel.transform, "ResumeButton", "RESUME", C, new Vector2(0, 0), new Vector2(520, 130), new Color(0.2f, 0.7f, 0.4f));
            var replayP = MakeButton(pausePanel.transform, "RestartButton", "RESTART", C, new Vector2(0, -170), new Vector2(520, 130), new Color(0.8f, 0.4f, 0.2f));

            var overPanel = MakePanel(ct, "GameOverPanel");
            Label(overPanel.transform, "Title", "CRASHED!", 96, TextAlignmentOptions.Center, C, new Vector2(0, 250), new Vector2(900, 140));
            var overScore = Label(overPanel.transform, "Score", "Score 0", 60, TextAlignmentOptions.Center, C, new Vector2(0, 110), new Vector2(900, 90));
            var replayO = MakeButton(overPanel.transform, "RestartButton", "RESTART", C, new Vector2(0, -40), new Vector2(520, 130), new Color(0.8f, 0.4f, 0.2f));

            var winPanel = MakePanel(ct, "LevelCompletePanel");
            Label(winPanel.transform, "Title", "LEVEL COMPLETE", 84, TextAlignmentOptions.Center, C, new Vector2(0, 250), new Vector2(1000, 140));
            var winScore = Label(winPanel.transform, "Score", "Score 0", 60, TextAlignmentOptions.Center, C, new Vector2(0, 110), new Vector2(900, 90));
            var next = MakeButton(winPanel.transform, "NextButton", "NEXT LEVEL", C, new Vector2(0, -40), new Vector2(520, 130), new Color(0.2f, 0.7f, 0.4f));
            var replayW = MakeButton(winPanel.transform, "ReplayButton", "REPLAY", C, new Vector2(0, -210), new Vector2(520, 130), new Color(0.8f, 0.4f, 0.2f));

            // wire HudController
            var so = new SerializedObject(hud);
            void R(string p, UnityEngine.Object v) => so.FindProperty(p).objectReferenceValue = v;
            R("scoreText", score); R("coinText", coins); R("distanceText", dist); R("objectiveText", obj);
            R("pauseButton", pause); R("pausePanel", pausePanel); R("gameOverPanel", overPanel); R("levelCompletePanel", winPanel);
            R("gameOverScoreText", overScore); R("completeScoreText", winScore);
            R("resumeButton", resume); R("replayButtonPause", replayP); R("replayButtonOver", replayO);
            R("replayButtonWin", replayW); R("nextButton", next);
            var list = so.FindProperty("powerUpIcons");
            list.arraySize = puTypes.Length;
            for (int i = 0; i < puTypes.Length; i++)
            {
                var e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("type").enumValueIndex = (int)puTypes[i];
                e.FindPropertyRelative("fill").objectReferenceValue = icons[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
