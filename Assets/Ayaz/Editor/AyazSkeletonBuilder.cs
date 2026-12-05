using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace AyazAta.EditorTools
{
    // Меню Ayaz Ata -> Build Skeleton Scene: собирает сцену-скелет с нуля.
    // Ничего из старых файлов проекта не трогает, всё кладёт в Assets/Ayaz.
    public static class AyazSkeletonBuilder
    {
        const string Root = "Assets/Ayaz";
        const string ArtDir = Root + "/Art";
        const string SceneDir = Root + "/Scenes";
        const string ScenePath = SceneDir + "/Skeleton.unity";
        const string SpritePath = ArtDir + "/Square.png";
        const string NoFrictionPath = ArtDir + "/NoFriction.physicsMaterial2D";

        static Sprite square;
        static Material spriteMaterial;

        [MenuItem("Ayaz Ata/Build Skeleton Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EnsureFolder(Root);
            EnsureFolder(ArtDir);
            EnsureFolder(SceneDir);

            square = CreateSquareSprite();
            spriteMaterial = FindUnlitSpriteMaterial();
            var noFriction = CreateNoFrictionMaterial();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // --- Уровень ---
            var level = new GameObject("Level").transform;
            Color snow = new Color(0.92f, 0.95f, 1f);
            Color ice = new Color(0.6f, 0.8f, 0.95f);

            // Земля с ямами. Верх земли на y = 0.
            Ground(level, -10f, 12f, snow);
            Ground(level, 15f, 28f, snow);
            Ground(level, 31f, 45f, snow);
            Ground(level, 48f, 65f, snow);

            // Платформы.
            Block(level, "Platform", new Vector2(6f, 2.5f), new Vector2(4f, 0.5f), ice);
            Block(level, "Platform", new Vector2(22f, 3f), new Vector2(3f, 0.5f), ice);
            Block(level, "Platform", new Vector2(36f, 2.5f), new Vector2(3f, 0.5f), ice);
            Block(level, "Platform", new Vector2(40f, 4.5f), new Vector2(3f, 0.5f), ice);
            Block(level, "Platform", new Vector2(55f, 2.5f), new Vector2(4f, 0.5f), ice);

            // Шанырак (цель) в конце уровня.
            var goal = Block(level, "Goal_Shanyrak", new Vector2(62f, 1.5f), new Vector2(1.5f, 3f), new Color(1f, 0.82f, 0.25f));
            goal.GetComponent<BoxCollider2D>().isTrigger = true;
            var goalScript = goal.AddComponent<AyazGoal>();
            goal.GetComponent<SpriteRenderer>().color = goalScript.closedColor;

            // Подарки: на земле, на платформах и один над ямой (нужен прыжок).
            Vector2[] giftSpots =
            {
                new Vector2(2f, 0.8f),
                new Vector2(6f, 3.5f),     // на первой платформе
                new Vector2(13.5f, 2.2f),  // над ямой
                new Vector2(22f, 4f),      // на платформе
                new Vector2(40f, 5.5f),    // на верхней платформе
                new Vector2(55f, 3.5f),    // на последней платформе
            };
            var gifts = new AyazGift[giftSpots.Length];
            for (int i = 0; i < giftSpots.Length; i++)
                gifts[i] = Gift(level, giftSpots[i]);

            // Злые снеговики: позиция на земле и сколько ходят в каждую сторону.
            var snowmen = new[]
            {
                Snowman(level, new Vector2(8f, 0f), 3f),
                Snowman(level, new Vector2(21f, 0f), 4f),
                Snowman(level, new Vector2(38f, 0f), 3.5f),
                Snowman(level, new Vector2(52f, 0f), 3f),
            };

            // Зона падения под уровнем.
            var kill = new GameObject("KillZone");
            kill.transform.SetParent(level);
            kill.transform.position = new Vector3(27f, -10f, 0f);
            var killCol = kill.AddComponent<BoxCollider2D>();
            killCol.size = new Vector2(200f, 2f);
            killCol.isTrigger = true;
            kill.AddComponent<AyazKillZone>();

            // --- Герой ---
            var playerGo = new GameObject("Player");
            playerGo.transform.position = new Vector3(-6f, 1f, 0f);
            playerGo.transform.localScale = new Vector3(0.9f, 1.4f, 1f);
            var sr = playerGo.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
            sr.color = new Color(0.25f, 0.45f, 0.95f);
            sr.sortingOrder = 10;
            var playerCol = playerGo.AddComponent<BoxCollider2D>();
            playerCol.sharedMaterial = noFriction;
            var player = playerGo.AddComponent<AyazPlayer>();
            var rb = playerGo.GetComponent<Rigidbody2D>();
            rb.gravityScale = 3.5f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            // --- Камера ---
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(-3f, 2.5f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.08f, 0.2f);
            camGo.AddComponent<AudioListener>();
            var follow = camGo.AddComponent<AyazCamera>();
            follow.target = playerGo.transform;

            // --- Игра и интерфейс ---
            var game = new GameObject("Game").AddComponent<AyazGame>();
            game.player = player;
            game.gifts = gifts;
            game.goal = goalScript;
            game.snowmen = snowmen;
            BuildUI(game);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Ayaz] Skeleton scene built: " + ScenePath);
        }

        // ---------- Интерфейс ----------

        static void BuildUI(AyazGame game)
        {
            var canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            // Стартовый экран.
            var start = Panel(canvasGo.transform, "StartPanel", new Color(0f, 0f, 0.05f, 0.85f));
            Text(start, "Title", "AYAZ ATA", 120, new Vector2(0f, 220f), new Color(0.75f, 0.9f, 1f));
            Text(start, "Hint", "A/D - RUN    SPACE - JUMP\nCOLLECT ALL GIFTS AND REACH THE SHANYRAK BEFORE 00:00", 40, new Vector2(0f, 20f), Color.white);
            var play = ButtonUI(start, "PlayButton", "PLAY", new Vector2(0f, -170f));
            UnityEventTools.AddPersistentListener(play.onClick, game.StartGame);

            // Часы во время игры.
            var hud = new GameObject("HUD", typeof(RectTransform));
            hud.transform.SetParent(canvasGo.transform, false);
            Stretch(hud.GetComponent<RectTransform>());
            var clock = Text(hud.transform, "Clock", "23:58:00", 64, Vector2.zero, Color.white);
            var clockRt = clock.rectTransform;
            clockRt.anchorMin = clockRt.anchorMax = new Vector2(0.5f, 1f);
            clockRt.pivot = new Vector2(0.5f, 1f);
            clockRt.anchoredPosition = new Vector2(0f, -30f);

            // Счётчик подарков в левом верхнем углу.
            var giftText = Text(hud.transform, "Gifts", "GIFTS 0/0", 48, Vector2.zero, Color.white);
            var giftRt = giftText.rectTransform;
            giftRt.anchorMin = giftRt.anchorMax = new Vector2(0f, 1f);
            giftRt.pivot = new Vector2(0f, 1f);
            giftRt.sizeDelta = new Vector2(500f, 80f);
            giftRt.anchoredPosition = new Vector2(40f, -40f);
            giftText.alignment = TextAlignmentOptions.Left;

            // Подсказка, если пришёл к шаныраку без всех подарков.
            var warnText = Text(hud.transform, "Warn", "COLLECT ALL GIFTS FIRST!", 56, new Vector2(0f, 250f), new Color(1f, 0.45f, 0.45f));
            warnText.gameObject.SetActive(false);

            // Экран результата.
            var result = Panel(canvasGo.transform, "ResultPanel", new Color(0f, 0f, 0.05f, 0.8f));
            var resultText = Text(result, "ResultText", "RESULT", 90, new Vector2(0f, 120f), Color.white);
            resultText.rectTransform.sizeDelta = new Vector2(1600f, 300f);
            var again = ButtonUI(result, "AgainButton", "PLAY AGAIN", new Vector2(0f, -150f));
            UnityEventTools.AddPersistentListener(again.onClick, game.Restart);

            game.startPanel = start.gameObject;
            game.hudPanel = hud;
            game.resultPanel = result.gameObject;
            game.clockText = clock;
            game.giftText = giftText;
            game.warnText = warnText;
            game.resultText = resultText;
        }

        static Transform Panel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>());
            go.GetComponent<Image>().color = color;
            return go.transform;
        }

        static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Vector2 pos, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            var rt = t.rectTransform;
            rt.sizeDelta = new Vector2(1600f, size * 2.6f);
            rt.anchoredPosition = pos;
            return t;
        }

        static Button ButtonUI(Transform parent, string name, string label, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(420f, 110f);
            rt.anchoredPosition = pos;
            go.GetComponent<Image>().color = new Color(0.2f, 0.45f, 0.85f);
            var t = Text(go.transform, "Label", label, 48, Vector2.zero, Color.white);
            Stretch(t.rectTransform);
            return go.GetComponent<Button>();
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        // ---------- Уровень ----------

        // Кусок земли от x = fromX до x = toX, верх на y = 0, толщина 4.
        static void Ground(Transform parent, float fromX, float toX, Color color)
        {
            float width = toX - fromX;
            Block(parent, "Ground", new Vector2(fromX + width / 2f, -2f), new Vector2(width, 4f), color);
        }

        static GameObject Block(Transform parent, string name, Vector2 center, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = center;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
            sr.color = color;
            go.AddComponent<BoxCollider2D>();
            return go;
        }

        // Подарок: красная коробка с жёлтой лентой, триггер без физики.
        static AyazGift Gift(Transform parent, Vector2 pos)
        {
            var go = new GameObject("Gift");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(0.7f, 0.7f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
            sr.color = new Color(0.9f, 0.2f, 0.25f);
            sr.sortingOrder = 5;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;

            var ribbon = new GameObject("Ribbon");
            ribbon.transform.SetParent(go.transform, false);
            ribbon.transform.localScale = new Vector3(0.25f, 1f, 1f);
            var rsr = ribbon.AddComponent<SpriteRenderer>();
            rsr.sprite = square;
            if (spriteMaterial != null) rsr.sharedMaterial = spriteMaterial;
            rsr.color = new Color(1f, 0.85f, 0.3f);
            rsr.sortingOrder = 6;

            return go.AddComponent<AyazGift>();
        }

        // Снеговик: корень стоит ногами на земле (feet), тело и голова — дочерние спрайты.
        static AyazSnowman Snowman(Transform parent, Vector2 feet, float patrol)
        {
            var go = new GameObject("Snowman");
            go.transform.SetParent(parent);
            go.transform.position = feet;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1f, 1.7f);
            col.offset = new Vector2(0f, 0.85f);

            Color white = Color.white;
            Part(go.transform, "Body", new Vector2(0f, 0.5f), new Vector2(1f, 1f), white, 7);
            Part(go.transform, "Head", new Vector2(0f, 1.35f), new Vector2(0.7f, 0.7f), white, 7);
            Part(go.transform, "Scarf", new Vector2(0f, 1.02f), new Vector2(0.8f, 0.15f), new Color(0.85f, 0.15f, 0.2f), 8);
            Part(go.transform, "Eye", new Vector2(0.15f, 1.45f), new Vector2(0.12f, 0.12f), Color.black, 8);
            Part(go.transform, "Brow", new Vector2(0.17f, 1.58f), new Vector2(0.22f, 0.06f), Color.black, 8);  // злая бровь
            Part(go.transform, "Nose", new Vector2(0.42f, 1.32f), new Vector2(0.22f, 0.1f), new Color(1f, 0.55f, 0.1f), 8);

            var s = go.AddComponent<AyazSnowman>();
            s.patrolDistance = patrol;
            return s;
        }

        static void Part(Transform parent, string name, Vector2 localPos, Vector2 size, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
            sr.color = color;
            sr.sortingOrder = order;
        }

        // ---------- Ассеты ----------

        // Белый квадрат 1x1 юнит: из него собраны все блоки и герой.
        static Sprite CreateSquareSprite()
        {
            if (!File.Exists(SpritePath))
            {
                var tex = new Texture2D(4, 4);
                var pixels = new Color[16];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(SpritePath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(SpritePath);

                var importer = (TextureImporter)AssetImporter.GetAtPath(SpritePath);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 4f;
                importer.filterMode = FilterMode.Point;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        }

        // В URP 2D обычный спрайтовый материал без 2D-света рисуется чёрным, поэтому берём Unlit.
        static Material FindUnlitSpriteMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
            if (mat != null)
                return mat;

            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null)
                return null;   // Не URP: оставляем материал по умолчанию.

            const string path = ArtDir + "/SpriteUnlit.mat";
            mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        // Без трения герой не прилипает к стенам в прыжке.
        static PhysicsMaterial2D CreateNoFrictionMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(NoFrictionPath);
            if (mat == null)
            {
                mat = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
                AssetDatabase.CreateAsset(mat, NoFrictionPath);
            }
            return mat;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
