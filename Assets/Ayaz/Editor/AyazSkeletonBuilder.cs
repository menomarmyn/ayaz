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

        const string CirclePath = ArtDir + "/Circle.png";

        static Sprite square;
        static Sprite circle;
        static Material spriteMaterial;
        static Material particleMaterial;

        // Арт из наборов pzUH (CC0), см. Assets/Ayaz/Art/Packs/CREDITS.txt.
        const string PacksDir = ArtDir + "/Packs";
        static Sprite tileTopLeft, tileTop, tileTopRight, tileLeft, tileMiddle, tileRight;
        static Sprite snowmanSprite, treeSprite, iceBoxSprite, crystalSprite, signSprite;
        static Sprite[] heroIdle, heroRun;
        static Sprite heroJumpUp, heroJumpFall;

        [MenuItem("Ayaz Ata/Build Skeleton Scene")]
        public static void Build()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Ayaz Ata", "Сначала останови игру (кнопка Play), потом собирай сцену.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EnsureFolder(Root);
            EnsureFolder(ArtDir);
            EnsureFolder(SceneDir);

            square = CreateSquareSprite();
            circle = CreateCircleSprite();
            LoadArt();
            spriteMaterial = FindUnlitSpriteMaterial();
            var noFriction = CreateNoFrictionMaterial();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // --- Уровень ---
            var level = new GameObject("Level").transform;
            Color snow = new Color(0.92f, 0.95f, 1f);
            Color ice = new Color(0.6f, 0.8f, 0.95f);

            // Земля из снега с ямами. Верх земли на y = 0.
            // Две первые ямы перепрыгиваются, последняя (45..53) — слишком широкая:
            // через неё надо построить снежный мост.
            Ground(level, -10f, 12f, snow);
            Ground(level, 15f, 28f, snow);
            Ground(level, 31f, 45f, snow);
            Ground(level, 53f, 66f, snow);

            // Ледяные платформы: скользкие, снега не дают.
            IcePlatform(level, new Vector2(6f, 2.5f), new Vector2(4f, 0.5f), ice);
            IcePlatform(level, new Vector2(22f, 3f), new Vector2(3f, 0.5f), ice);
            IcePlatform(level, new Vector2(36f, 2.5f), new Vector2(3f, 0.5f), ice);
            IcePlatform(level, new Vector2(40f, 4.5f), new Vector2(3f, 0.5f), ice);
            IcePlatform(level, new Vector2(57f, 2.5f), new Vector2(4f, 0.5f), ice);

            // Подсказки прямо на уровне — чтобы было понятно без объяснений.
            WorldText(level, new Vector2(-6f, 4f), "A/D - RUN   SPACE - JUMP");
            WorldText(level, new Vector2(33.5f, 4.5f), "ICY SNOWMAN? X - ROLL A SNOWBALL");
            WorldText(level, new Vector2(43f, 3f), "TOO WIDE? E - BUILD A SNOW BRIDGE");

            // Шанырак (юрта, цель) в конце уровня.
            var goalScript = Yurt(level, new Vector2(64f, 0f));

            // Указатели у подсказок.
            Decor(level, "Sign", signSprite, new Vector2(32.2f, 0f), 1f);
            Decor(level, "Sign", signSprite, new Vector2(42f, 0f), 1f);

            // Подарки. Обычные (красные) нужны для шанырака, бонусные (золотые) — за звезду.
            var gifts = new[]
            {
                Gift(level, new Vector2(2f, 0.8f), false),
                Gift(level, new Vector2(6f, 3.5f), false),     // на первой платформе
                Gift(level, new Vector2(13.5f, 2.2f), true),   // бонус: над ямой
                Gift(level, new Vector2(22f, 4f), false),      // на платформе
                Gift(level, new Vector2(40f, 5.5f), true),     // бонус: на верхней платформе
                Gift(level, new Vector2(57f, 3.5f), false),    // на последней платформе, за снежным мостом
            };

            // Ёлка-чекпоинт в начале второй половины уровня.
            var checkpoints = new[] { Checkpoint(level, new Vector2(32f, 0f)) };

            // Злые снеговики: позиция на земле, сколько ходят в каждую сторону, ледяной ли.
            // Первый — на ровной земле (учимся прыгать сверху), второй — у ямы,
            // ледяные (на них прыгать нельзя) — только во второй половине уровня.
            var snowmen = new[]
            {
                Snowman(level, new Vector2(8f, 0f), 3f, false),
                Snowman(level, new Vector2(21f, 0f), 4f, false),
                Snowman(level, new Vector2(38f, 0f), 3.5f, true),
                Snowman(level, new Vector2(60f, 0f), 2f, true),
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
            // Корень — физика (коллайдер 0.8 x 1.4), картинка — дочерний спрайт с ногами на дне коллайдера.
            var playerGo = new GameObject("Player");
            playerGo.transform.position = new Vector3(-6f, 1f, 0f);
            var playerCol = playerGo.AddComponent<BoxCollider2D>();
            playerCol.size = new Vector2(0.8f, 1.4f);
            playerCol.sharedMaterial = noFriction;
            var heroGo = new GameObject("Sprite");
            heroGo.transform.SetParent(playerGo.transform, false);
            heroGo.transform.localPosition = new Vector3(0f, -0.7f, 0f);
            var sr = heroGo.AddComponent<SpriteRenderer>();
            sr.sprite = heroIdle.Length > 0 ? heroIdle[0] : square;
            if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
            sr.sortingOrder = 10;
            var player = playerGo.AddComponent<AyazPlayer>();
            var anim = playerGo.AddComponent<AyazPlayerAnim>();
            anim.target = sr;
            anim.idle = heroIdle;
            anim.run = heroRun;
            anim.jumpUp = heroJumpUp;
            anim.jumpFall = heroJumpFall;
            player.blockSprite = iceBoxSprite;
            player.snowballSprite = circle;
            player.spriteMaterial = spriteMaterial;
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
            cam.backgroundColor = new Color(0.03f, 0.05f, 0.14f);   // ночное небо
            camGo.AddComponent<AudioListener>();
            var follow = camGo.AddComponent<AyazCamera>();
            follow.target = playerGo.transform;

            // --- Атмосфера: небо, горы, юрты, снегопад, салют ---
            particleMaterial = CreateParticleMaterial();
            BuildBackground();
            BuildSnowfall(camGo.transform);
            var fireworks = BuildFireworks();

            // --- Игра и интерфейс ---
            var game = new GameObject("Game").AddComponent<AyazGame>();
            game.player = player;
            game.gifts = gifts;
            game.goal = goalScript;
            game.snowmen = snowmen;
            game.checkpoints = checkpoints;
            game.cameraFollow = follow;
            game.fireworks = fireworks;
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
            Text(start, "Hint", "COLLECT THE GIFTS AND REACH THE SHANYRAK BEFORE 00:00\n\nA/D - RUN    SPACE - JUMP\nE - BUILD SNOW BLOCK (MELTS!)    X - ROLL SNOWBALL\nRUN ON SNOW TO GET MORE SNOW.  ICE IS SLIPPERY!", 36, new Vector2(0f, 10f), Color.white);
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
            giftRt.sizeDelta = new Vector2(900f, 80f);
            giftRt.anchoredPosition = new Vector2(40f, -40f);
            giftText.alignment = TextAlignmentOptions.Left;

            // Запас снега под счётчиком подарков.
            var snowText = Text(hud.transform, "Snow", "SNOW #####", 48, Vector2.zero, new Color(0.75f, 0.9f, 1f));
            var snowRt = snowText.rectTransform;
            snowRt.anchorMin = snowRt.anchorMax = new Vector2(0f, 1f);
            snowRt.pivot = new Vector2(0f, 1f);
            snowRt.sizeDelta = new Vector2(900f, 80f);
            snowRt.anchoredPosition = new Vector2(40f, -110f);
            snowText.alignment = TextAlignmentOptions.Left;

            // Подсказка, если пришёл к шаныраку без всех подарков.
            var warnText = Text(hud.transform, "Warn", "COLLECT ALL GIFTS FIRST!", 56, new Vector2(0f, 250f), new Color(1f, 0.45f, 0.45f));
            warnText.gameObject.SetActive(false);

            // Экран результата.
            // Полупрозрачный, чтобы за ним был виден салют.
            var result = Panel(canvasGo.transform, "ResultPanel", new Color(0f, 0f, 0.05f, 0.45f));
            var resultText = Text(result, "ResultText", "RESULT", 64, new Vector2(0f, 130f), Color.white);
            resultText.rectTransform.sizeDelta = new Vector2(1600f, 480f);
            var again = ButtonUI(result, "AgainButton", "PLAY AGAIN", new Vector2(0f, -230f));
            UnityEventTools.AddPersistentListener(again.onClick, game.Restart);

            game.startPanel = start.gameObject;
            game.hudPanel = hud;
            game.resultPanel = result.gameObject;
            game.clockText = clock;
            game.giftText = giftText;
            game.snowText = snowText;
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
            // Корень — один коллайдер на весь кусок, картинка — тайлы 1x1 юнит:
            // верхний ряд со снегом, ниже земля; по краям — краевые тайлы.
            float width = toX - fromX;
            var go = new GameObject("Ground");
            go.transform.SetParent(parent);
            go.transform.position = new Vector2(fromX + width / 2f, -2f);
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(width, 4f);
            go.AddComponent<AyazSurface>().icy = false;   // снег: бег по нему даёт снег

            float left = -width / 2f, right = width / 2f;
            float middle = width - 2f;
            Tiled(go.transform, tileTopLeft, new Vector2(left + 0.5f, 1.5f), new Vector2(1f, 1f));
            Tiled(go.transform, tileTop, new Vector2(0f, 1.5f), new Vector2(middle, 1f));
            Tiled(go.transform, tileTopRight, new Vector2(right - 0.5f, 1.5f), new Vector2(1f, 1f));
            Tiled(go.transform, tileLeft, new Vector2(left + 0.5f, -0.5f), new Vector2(1f, 3f));
            Tiled(go.transform, tileMiddle, new Vector2(0f, -0.5f), new Vector2(middle, 3f));
            Tiled(go.transform, tileRight, new Vector2(right - 0.5f, -0.5f), new Vector2(1f, 3f));
        }

        static void Tiled(Transform parent, Sprite sprite, Vector2 localPos, Vector2 size)
        {
            var go = new GameObject("Tile");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
        }

        // Ледяная платформа из ледяных кубиков 0.5 x 0.5: скользкая, снега не даёт.
        static void IcePlatform(Transform parent, Vector2 center, Vector2 size, Color color)
        {
            var go = new GameObject("IcePlatform");
            go.transform.SetParent(parent);
            go.transform.position = center;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;
            go.AddComponent<AyazSurface>().icy = true;

            int count = Mathf.RoundToInt(size.x / 0.5f);
            for (int i = 0; i < count; i++)
            {
                var cube = new GameObject("Ice");
                cube.transform.SetParent(go.transform, false);
                cube.transform.localPosition = new Vector2(-size.x / 2f + 0.25f + i * 0.5f, 0f);
                cube.transform.localScale = new Vector3(0.5f, 0.5f, 1f);
                var sr = cube.AddComponent<SpriteRenderer>();
                sr.sprite = iceBoxSprite;
                if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
            }
        }

        // Украшение из набора: ногами на точке feet, высотой height юнитов.
        static void Decor(Transform parent, string name, Sprite sprite, Vector2 feet, float height)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = feet;
            float k = height / sprite.bounds.size.y;
            go.transform.localScale = new Vector3(k, k, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
            sr.sortingOrder = 1;
        }

        // Юрта с шаныраком: белый войлок, красный орнамент, дверь светится, когда юрта открыта.
        static AyazGoal Yurt(Transform parent, Vector2 feet)
        {
            var go = new GameObject("Goal_Yurt");
            go.transform.SetParent(parent);
            go.transform.position = feet;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2.5f, 3f);
            col.offset = new Vector2(0f, 1.5f);

            Color felt = new Color(0.95f, 0.92f, 0.84f);
            Color ornament = new Color(0.8f, 0.15f, 0.2f);
            Color wood = new Color(0.45f, 0.28f, 0.14f);
            var glow = SpriteObjLocal(go.transform, "Glow", circle, new Vector2(0f, 0.7f), new Vector2(3.5f, 3.5f), new Color(1f, 0.8f, 0.35f, 0.25f), 0);
            Part(go.transform, "Wall", new Vector2(0f, 0.75f), new Vector2(3.2f, 1.5f), felt, 1);
            SpriteObjLocal(go.transform, "Dome", circle, new Vector2(0f, 1.5f), new Vector2(3.4f, 2.4f), felt, 1);
            Part(go.transform, "Band", new Vector2(0f, 1.45f), new Vector2(3.3f, 0.18f), ornament, 2);
            Part(go.transform, "Band2", new Vector2(0f, 0.15f), new Vector2(3.2f, 0.15f), ornament, 2);
            SpriteObjLocal(go.transform, "Shanyrak", circle, new Vector2(0f, 2.65f), new Vector2(0.7f, 0.25f), wood, 2);
            var door = Part(go.transform, "Door", new Vector2(0f, 0.6f), new Vector2(0.8f, 1.2f), wood, 3);

            var goal = go.AddComponent<AyazGoal>();
            goal.door = door.GetComponent<SpriteRenderer>();
            goal.glow = glow.gameObject;
            goal.SetOpen(false);
            return goal;
        }

        static Transform SpriteObjLocal(Transform parent, string name, Sprite sprite, Vector2 localPos, Vector2 scale, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
            sr.color = color;
            sr.sortingOrder = order;
            return go.transform;
        }

        // Надпись-подсказка прямо в мире уровня.
        static void WorldText(Transform parent, Vector2 pos, string text)
        {
            var go = new GameObject("Hint");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var t = go.AddComponent<TextMeshPro>();
            t.text = text;
            t.fontSize = 4f;
            t.color = new Color(0.75f, 0.9f, 1f, 0.9f);
            t.alignment = TextAlignmentOptions.Center;
            t.rectTransform.sizeDelta = new Vector2(12f, 2f);
            t.sortingOrder = 1;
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

        // Подарок: коробка с лентой, триггер без физики.
        // Обычный — красный с жёлтой лентой, бонусный — золотой с красной.
        static AyazGift Gift(Transform parent, Vector2 pos, bool bonus)
        {
            Color box = bonus ? new Color(1f, 0.8f, 0.2f) : new Color(0.9f, 0.2f, 0.25f);
            Color tape = bonus ? new Color(0.9f, 0.2f, 0.25f) : new Color(1f, 0.85f, 0.3f);
            var go = new GameObject("Gift");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(0.7f, 0.7f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
            sr.color = box;
            sr.sortingOrder = 5;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;

            Part(go.transform, "Ribbon", Vector2.zero, new Vector2(0.25f, 1f), tape, 6);

            var gift = go.AddComponent<AyazGift>();
            gift.isBonus = bonus;
            return gift;
        }

        // Ёлка-чекпоинт: корень на земле, ствол и три яруса. Огоньки и звезда — отдельный объект,
        // выключен, пока герой не пробежал мимо.
        static AyazCheckpoint Checkpoint(Transform parent, Vector2 feet)
        {
            var go = new GameObject("Checkpoint_Tree");
            go.transform.SetParent(parent);
            go.transform.position = feet;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.6f, 3f);
            col.offset = new Vector2(0f, 1.5f);

            // Ёлка из набора, высотой 3 юнита, ногами на земле.
            var tree = new GameObject("Tree");
            tree.transform.SetParent(go.transform, false);
            float k = 3f / treeSprite.bounds.size.y;
            tree.transform.localScale = new Vector3(k, k, 1f);
            var treeSr = tree.AddComponent<SpriteRenderer>();
            treeSr.sprite = treeSprite;
            if (spriteMaterial != null) treeSr.sharedMaterial = spriteMaterial;
            treeSr.sortingOrder = 2;

            var lights = new GameObject("Lights");
            lights.transform.SetParent(go.transform, false);
            Color yellow = new Color(1f, 0.9f, 0.3f);
            Color red = new Color(1f, 0.3f, 0.3f);
            Color blue = new Color(0.4f, 0.7f, 1f);
            Part(lights.transform, "L1", new Vector2(-0.5f, 0.8f), new Vector2(0.15f, 0.15f), yellow, 3);
            Part(lights.transform, "L2", new Vector2(0.15f, 1.0f), new Vector2(0.15f, 0.15f), red, 3);
            Part(lights.transform, "L3", new Vector2(0.55f, 0.75f), new Vector2(0.15f, 0.15f), blue, 3);
            Part(lights.transform, "L4", new Vector2(-0.3f, 1.55f), new Vector2(0.15f, 0.15f), blue, 3);
            Part(lights.transform, "L5", new Vector2(0.3f, 1.7f), new Vector2(0.15f, 0.15f), yellow, 3);
            Part(lights.transform, "L6", new Vector2(0f, 2.2f), new Vector2(0.15f, 0.15f), red, 3);
            var star = Part(lights.transform, "Star", new Vector2(0f, 3.05f), new Vector2(0.35f, 0.35f), yellow, 3);
            star.localRotation = Quaternion.Euler(0f, 0f, 45f);
            lights.SetActive(false);

            var cp = go.AddComponent<AyazCheckpoint>();
            cp.lights = lights;
            return cp;
        }

        // Снеговик: корень стоит ногами на земле (feet), тело и голова — дочерние спрайты.
        // Ледяной (spiky) — голубоватый, с сосульками на голове, ходит медленнее.
        static AyazSnowman Snowman(Transform parent, Vector2 feet, float patrol, bool spiky)
        {
            var go = new GameObject("Snowman");
            go.transform.SetParent(parent);
            go.transform.position = feet;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1f, 1.7f);
            col.offset = new Vector2(0f, 0.85f);

            // Снеговик из набора, высотой 1.8 юнита; ледяной — голубоватый.
            var body = new GameObject("Body");
            body.transform.SetParent(go.transform, false);
            float k = 1.8f / snowmanSprite.bounds.size.y;
            body.transform.localScale = new Vector3(k, k, 1f);
            var bodySr = body.AddComponent<SpriteRenderer>();
            bodySr.sprite = snowmanSprite;
            if (spriteMaterial != null) bodySr.sharedMaterial = spriteMaterial;
            bodySr.color = spiky ? new Color(0.7f, 0.85f, 1f) : Color.white;
            bodySr.sortingOrder = 7;

            // Злые брови — чтобы было видно, что это враг.
            var brow = Part(go.transform, "Brow", new Vector2(0.1f, 1.62f), new Vector2(0.3f, 0.06f), new Color(0.15f, 0.15f, 0.2f), 8);
            brow.localRotation = Quaternion.Euler(0f, 0f, -20f);

            if (spiky)
            {
                // Ледяные кристаллы на голове: прыгать на такого нельзя.
                var crown = new GameObject("IceCrown");
                crown.transform.SetParent(go.transform, false);
                crown.transform.localPosition = new Vector2(0f, 1.6f);
                float c = 0.8f / crystalSprite.bounds.size.x;
                crown.transform.localScale = new Vector3(c, c, 1f);
                var crownSr = crown.AddComponent<SpriteRenderer>();
                crownSr.sprite = crystalSprite;
                if (spriteMaterial != null) crownSr.sharedMaterial = spriteMaterial;
                crownSr.sortingOrder = 8;
            }

            var s = go.AddComponent<AyazSnowman>();
            s.patrolDistance = patrol;
            s.spiky = spiky;
            if (spiky) s.speed = 1.2f;
            return s;
        }

        static Transform Part(Transform parent, string name, Vector2 localPos, Vector2 size, Color color, int order)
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
            return go.transform;
        }

        // ---------- Арт из наборов ----------

        static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        static readonly Vector2 Bottom = new Vector2(0.5f, 0f);

        static void LoadArt()
        {
            string w = PacksDir + "/Winter/";
            tileTopLeft = PackSprite(w + "Tile_TopLeft.png", 128f, Center, true);
            tileTop = PackSprite(w + "Tile_Top.png", 128f, Center, true);
            tileTopRight = PackSprite(w + "Tile_TopRight.png", 128f, Center, true);
            tileLeft = PackSprite(w + "Tile_Left.png", 128f, Center, true);
            tileMiddle = PackSprite(w + "Tile_Middle.png", 128f, Center, true);
            tileRight = PackSprite(w + "Tile_Right.png", 128f, Center, true);
            iceBoxSprite = PackSprite(w + "IceBox.png", 101f, Center, false);
            snowmanSprite = PackSprite(w + "SnowMan.png", 100f, Bottom, false);
            treeSprite = PackSprite(w + "Tree_2.png", 100f, Bottom, false);
            crystalSprite = PackSprite(w + "Crystal.png", 100f, Bottom, false);
            signSprite = PackSprite(w + "Sign_2.png", 100f, Bottom, false);

            // Кадры героя 173x200: 114 px на юнит даёт рост около 1.75 юнита.
            // Ноги в кадре стойки чуть выше нижнего края — поднимаем опорную точку.
            string h = PacksDir + "/Hero/";
            var heroPivot = new Vector2(0.5f, 0.045f);
            heroIdle = new Sprite[8];
            for (int i = 0; i < heroIdle.Length; i++)
                heroIdle[i] = PackSprite(h + "idle_" + (i + 1).ToString("00") + ".png", 114f, heroPivot, false);
            heroRun = new Sprite[11];
            for (int i = 0; i < heroRun.Length; i++)
                heroRun[i] = PackSprite(h + "run_" + (i + 1).ToString("00") + ".png", 114f, heroPivot, false);
            heroJumpUp = PackSprite(h + "jump_01.png", 114f, heroPivot, false);
            heroJumpFall = PackSprite(h + "jump_02.png", 114f, heroPivot, false);
        }

        // Настроить импорт картинки как спрайта (плотность, опорная точка) и загрузить её.
        // fullRect нужен для тайлов, которые растягиваются плиткой (SpriteDrawMode.Tiled).
        static Sprite PackSprite(string path, float ppu, Vector2 pivot, bool fullRect)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("[Ayaz] Нет картинки: " + path + " — используется квадрат.");
                return square;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            var s = new TextureImporterSettings();
            importer.ReadTextureSettings(s);
            s.spritePixelsPerUnit = ppu;
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spritePivot = pivot;
            s.spriteMeshType = fullRect ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            s.mipmapEnabled = false;
            s.alphaIsTransparency = true;
            s.filterMode = FilterMode.Bilinear;
            importer.SetTextureSettings(s);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ---------- Атмосфера ----------

        // Ночное небо со звёздами и луной, две гряды гор (Алатау) и юрты на горизонте.
        // Каждый слой — со своим параллаксом: чем дальше, тем медленнее движется.
        static void BuildBackground()
        {
            var bg = new GameObject("Background").transform;
            var rnd = new System.Random(2026);   // одинаковое небо при каждой сборке
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

            // Звёзды: почти не двигаются относительно камеры.
            var stars = Layer(bg, "Stars", 0.95f, 0.95f);
            for (int i = 0; i < 160; i++)
            {
                float s = R(0.04f, 0.12f);
                var c = new Color(1f, 1f, R(0.8f, 1f), R(0.4f, 1f));
                SpriteObj(stars, "Star", circle, new Vector2(R(-20f, 26f), R(0.5f, 8.5f)), new Vector2(s, s), c, -50);
            }

            // Луна с ореолом.
            var moon = Layer(bg, "Moon", 0.95f, 0.95f);
            SpriteObj(moon, "Glow", circle, new Vector2(9f, 6.5f), new Vector2(3.2f, 3.2f), new Color(1f, 0.95f, 0.75f, 0.12f), -46);
            SpriteObj(moon, "Moon", circle, new Vector2(9f, 6.5f), new Vector2(1.6f, 1.6f), new Color(1f, 0.96f, 0.82f), -45);

            // Две гряды гор со снежными шапками.
            var farSprite = CreateMountainSprite(ArtDir + "/Mountains_Far.png", 11,
                new Color(0.13f, 0.17f, 0.33f), new Color(0.55f, 0.62f, 0.8f), 1f);
            var nearSprite = CreateMountainSprite(ArtDir + "/Mountains_Near.png", 47,
                new Color(0.08f, 0.1f, 0.22f), new Color(0.75f, 0.82f, 0.95f), 0.75f);

            var far = Layer(bg, "Mountains_Far", 0.85f, 0.9f);
            for (float x = -24f; x <= 40f; x += 16f)
                SpriteObj(far, "Mountains", farSprite, new Vector2(x, 1.6f), Vector2.one, Color.white, -40);

            var near = Layer(bg, "Mountains_Near", 0.6f, 0.8f);
            for (float x = -24f; x <= 56f; x += 16f)
                SpriteObj(near, "Mountains", nearSprite, new Vector2(x, 1f), Vector2.one, Color.white, -35);

            // Юрты на горизонте: тёмный силуэт, тёплый свет в двери.
            var yurts = Layer(bg, "Yurts", 0.3f, 0.5f);
            Color dark = new Color(0.06f, 0.07f, 0.16f);
            Color warm = new Color(1f, 0.72f, 0.3f);
            for (float x = -10f; x <= 64f; x += R(7f, 11f))
            {
                float k = R(0.7f, 1f);   // юрты чуть разного размера
                SpriteObj(yurts, "YurtWall", square, new Vector2(x, 0.45f * k), new Vector2(2.2f * k, 0.9f * k), dark, -30);
                SpriteObj(yurts, "YurtDome", circle, new Vector2(x, 0.9f * k), new Vector2(2.2f * k, 1.4f * k), dark, -30);
                SpriteObj(yurts, "YurtDoor", square, new Vector2(x, 0.3f * k), new Vector2(0.35f * k, 0.6f * k), warm, -29);
            }
        }

        static Transform Layer(Transform parent, string name, float factorX, float factorY)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            var p = go.AddComponent<AyazParallax>();
            p.factorX = factorX;
            p.factorY = factorY;
            return go.transform;
        }

        static void SpriteObj(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 scale, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
            sr.color = color;
            sr.sortingOrder = order;
        }

        // Снегопад: облако снежинок над камерой, медленно падают и покачиваются.
        static void BuildSnowfall(Transform cam)
        {
            var go = new GameObject("Snowfall");
            go.transform.SetParent(cam, false);
            go.transform.localPosition = new Vector3(2f, 7.5f, 10f);   // над экраном, на z = 0
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = 11f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.startColor = new Color(1f, 1f, 1f, 0.85f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 1500;

            var emission = ps.emission;
            emission.rateOverTime = 70f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(34f, 0.5f, 0.1f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.4f, 0.2f);
            vel.y = new ParticleSystem.MinMaxCurve(-1.8f, -1f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.3f;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = particleMaterial;
            r.sortingOrder = 20;

            ps.Play();
        }

        // Салют: система частиц без своего выпуска — искры выпускает AyazFireworks при победе.
        static AyazFireworks BuildFireworks()
        {
            var go = new GameObject("Fireworks");
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.25f;
            main.maxParticles = 3000;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = false;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

            var color = ps.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = particleMaterial;
            r.sortingOrder = 30;

            return go.AddComponent<AyazFireworks>();
        }

        // Материал для частиц: тот же спрайтовый Unlit-шейдер, но с текстурой круга.
        static Material CreateParticleMaterial()
        {
            const string path = ArtDir + "/Particle.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null)
                return mat;

            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            mat = new Material(shader) { mainTexture = circle.texture };
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        // Гряда гор: силуэт из суммы синусоид, у высоких вершин — снежные шапки.
        // 256x96 пикселей при 16 px на юнит = 16x6 юнитов; края стыкуются (период = ширина).
        static Sprite CreateMountainSprite(string path, int seed, Color body, Color cap, float heightScale)
        {
            if (!File.Exists(path))
            {
                const int w = 256, h = 96;
                var tex = new Texture2D(w, h);
                var pixels = new Color[w * h];
                float twoPi = Mathf.PI * 2f;
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    float n = 0.5f
                            + 0.25f * Mathf.Sin(twoPi * (u * 2f + seed * 0.13f))
                            + 0.15f * Mathf.Sin(twoPi * (u * 5f + seed * 0.37f))
                            + 0.07f * Mathf.Sin(twoPi * (u * 11f + seed * 0.71f));
                    int top = Mathf.Clamp(Mathf.RoundToInt(h * (0.25f + 0.65f * n * heightScale)), 1, h);
                    bool snowy = top > h * 0.6f;   // шапки только на высоких вершинах
                    for (int y = 0; y < h; y++)
                    {
                        Color c = Color.clear;
                        if (y < top) c = snowy && y > top - 7 ? cap : body;
                        pixels[y * w + x] = c;
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);

                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 16f;
                importer.filterMode = FilterMode.Point;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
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

        // Белый круг диаметром 1 юнит — для снежков.
        static Sprite CreateCircleSprite()
        {
            if (!File.Exists(CirclePath))
            {
                const int n = 32;
                var tex = new Texture2D(n, n);
                var pixels = new Color[n * n];
                float r = n / 2f;
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = x + 0.5f - r, dy = y + 0.5f - r;
                        pixels[y * n + x] = dx * dx + dy * dy <= r * r ? Color.white : Color.clear;
                    }
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(CirclePath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(CirclePath);

                var importer = (TextureImporter)AssetImporter.GetAtPath(CirclePath);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = n;
                importer.filterMode = FilterMode.Point;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath);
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
