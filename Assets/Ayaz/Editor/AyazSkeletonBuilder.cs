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
        static Sprite triangle;
        // Где камера на старте строящегося уровня: от этой точки считается параллакс его фона.
        static Vector2 layerAnchor;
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

            // --- Города-уровни ---
            // Три уровня лежат в одной сцене далеко друг от друга; игра включает только текущий.
            particleMaterial = CreateParticleMaterial();
            triangle = CreateTriangleSprite();
            var levels = new[]
            {
                BuildAlmaty(0f),
                BuildKaraganda(1000f),
                BuildAstana(2000f),
            };

            // --- Герой ---
            // Корень — физика, картинка — дочерний спрайт с ногами на дне коллайдера.
            // Физика: капсула (не цепляется за стыки блоков и края платформ),
            // без трения, прыжок 15. Гравитация 3.5: с ней прыжок 3.3 юнита и ~6 юнитов в длину,
            // поэтому ямы по 8 юнитов и стены по 5 нельзя взять без снежного моста и ступеньки.
            var playerGo = new GameObject("Player");
            playerGo.transform.position = levels[0].playerStart.position;
            var playerCol = playerGo.AddComponent<CapsuleCollider2D>();
            playerCol.direction = CapsuleDirection2D.Vertical;
            playerCol.size = new Vector2(0.75f, 1.4f);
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
            camGo.transform.position = new Vector3(levels[0].playerStart.position.x + 3f, 2.5f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.05f, 0.14f);   // ночное небо
            camGo.AddComponent<AudioListener>();
            var follow = camGo.AddComponent<AyazCamera>();
            follow.target = playerGo.transform;

            // --- Атмосфера: снегопад и салют (фон у каждого города свой) ---
            BuildSnowfall(camGo.transform);
            var fireworks = BuildFireworks();

            // --- Игра и интерфейс ---
            var game = new GameObject("Game").AddComponent<AyazGame>();
            game.player = player;
            game.levels = levels;
            game.cameraFollow = follow;
            game.fireworks = fireworks;
            BuildAudio(camGo.transform);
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
            Text(start, "Hint", "ALMATY - KARAGANDA - ASTANA\nIN EVERY CITY: COLLECT THE GIFTS AND REACH THE SHANYRAK BEFORE 00:00\n\nA/D - RUN    SPACE - JUMP\nE - BUILD SNOW BLOCK (MELTS!)    X - ROLL SNOWBALL    ESC - PAUSE\nRUN ON SNOW TO GET MORE SNOW.  ICE IS SLIPPERY!", 36, new Vector2(0f, 10f), Color.white);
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

            // Название города при входе в уровень: крупно посередине, пропадает через 3 секунды.
            var cityText = Text(canvasGo.transform, "CityTitle", "1/3  ALMATY", 110, new Vector2(0f, 120f), new Color(1f, 0.9f, 0.55f));
            cityText.rectTransform.sizeDelta = new Vector2(1800f, 360f);
            cityText.gameObject.SetActive(false);

            // Пауза (Esc): поверх игры, мир замирает.
            var pause = Panel(canvasGo.transform, "PausePanel", new Color(0f, 0f, 0.05f, 0.7f));
            Text(pause, "PauseTitle", "PAUSE", 110, new Vector2(0f, 250f), new Color(0.75f, 0.9f, 1f));
            Text(pause, "PauseHint", "ESC - CONTINUE", 36, new Vector2(0f, 150f), Color.white);
            var resume = ButtonUI(pause, "ResumeButton", "CONTINUE", new Vector2(0f, 20f));
            UnityEventTools.AddPersistentListener(resume.onClick, game.Resume);
            var restartCity = ButtonUI(pause, "RestartCityButton", "RESTART CITY", new Vector2(0f, -110f));
            UnityEventTools.AddPersistentListener(restartCity.onClick, game.RestartCity);
            var toMenu = ButtonUI(pause, "MenuButton", "MAIN MENU", new Vector2(0f, -240f));
            UnityEventTools.AddPersistentListener(toMenu.onClick, game.QuitToMenu);
            pause.gameObject.SetActive(false);
            game.pausePanel = pause.gameObject;

            // Экранные кнопки для телефона: включаются сами на сенсорном экране во время игры.
            var touch = new GameObject("TouchControls", typeof(RectTransform));
            touch.transform.SetParent(canvasGo.transform, false);
            Stretch(touch.GetComponent<RectTransform>());
            TouchButton(touch.transform, AyazTouchButton.Kind.Left, "<", new Vector2(0f, 0f), new Vector2(150f, 150f), 210f);
            TouchButton(touch.transform, AyazTouchButton.Kind.Right, ">", new Vector2(0f, 0f), new Vector2(390f, 150f), 210f);
            TouchButton(touch.transform, AyazTouchButton.Kind.Jump, "JUMP", new Vector2(1f, 0f), new Vector2(-170f, 170f), 250f);
            TouchButton(touch.transform, AyazTouchButton.Kind.Build, "E BLOCK", new Vector2(1f, 0f), new Vector2(-440f, 130f), 190f);
            TouchButton(touch.transform, AyazTouchButton.Kind.Roll, "X BALL", new Vector2(1f, 0f), new Vector2(-170f, 450f), 190f);
            TouchButton(touch.transform, AyazTouchButton.Kind.Pause, "II", new Vector2(1f, 1f), new Vector2(-90f, -90f), 120f);
            touch.SetActive(false);
            game.touchPanel = touch;

            game.startPanel = start.gameObject;
            game.hudPanel = hud;
            game.resultPanel = result.gameObject;
            game.clockText = clock;
            game.giftText = giftText;
            game.snowText = snowText;
            game.warnText = warnText;
            game.resultText = resultText;
            game.resultButtonText = again.GetComponentInChildren<TextMeshProUGUI>();
            game.cityText = cityText;
        }

        // Круглая полупрозрачная кнопка в углу экрана. anchor — угол (0,0 — левый нижний), pos — отступ от него.
        static void TouchButton(Transform parent, AyazTouchButton.Kind kind, string label, Vector2 anchor, Vector2 pos, float size)
        {
            var go = new GameObject("Touch_" + kind, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = pos;
            var img = go.GetComponent<Image>();
            img.sprite = circle;
            img.color = new Color(0.75f, 0.9f, 1f, 0.28f);
            go.AddComponent<AyazTouchButton>().kind = kind;
            var t = Text(go.transform, "Label", label, size * 0.3f, Vector2.zero, new Color(1f, 1f, 1f, 0.85f));
            Stretch(t.rectTransform);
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

        // Кусок земли от x = fromX до x = toX, верх на y = topY, низ на y = -4.
        // topY > 0 — уступ или стена: на высокий забираются по снежным ступенькам.
        static void Ground(Transform parent, float fromX, float toX, float topY = 0f)
        {
            // Корень — один коллайдер на весь кусок, картинка — тайлы 1x1 юнит:
            // верхний ряд со снегом, ниже земля; по краям — краевые тайлы.
            float width = toX - fromX;
            float height = topY + 4f;
            var go = new GameObject("Ground");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector2(fromX + width / 2f, (topY - 4f) / 2f);
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(width, height);
            go.AddComponent<AyazSurface>().icy = false;   // снег: бег по нему даёт снег

            float left = -width / 2f, right = width / 2f;
            float middle = width - 2f;
            float top = height / 2f - 0.5f;
            Tiled(go.transform, tileTopLeft, new Vector2(left + 0.5f, top), new Vector2(1f, 1f));
            Tiled(go.transform, tileTop, new Vector2(0f, top), new Vector2(middle, 1f));
            Tiled(go.transform, tileTopRight, new Vector2(right - 0.5f, top), new Vector2(1f, 1f));
            Tiled(go.transform, tileLeft, new Vector2(left + 0.5f, -0.5f), new Vector2(1f, height - 1f));
            Tiled(go.transform, tileMiddle, new Vector2(0f, -0.5f), new Vector2(middle, height - 1f));
            Tiled(go.transform, tileRight, new Vector2(right - 0.5f, -0.5f), new Vector2(1f, height - 1f));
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
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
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
            go.transform.SetParent(parent, false);
            go.transform.localPosition = feet;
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
            go.transform.SetParent(parent, false);
            go.transform.localPosition = feet;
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
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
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
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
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
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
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
            go.transform.SetParent(parent, false);
            go.transform.localPosition = feet;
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
        static AyazSnowman Snowman(Transform parent, Vector2 feet, float patrol, bool spiky, bool thrower = false)
        {
            var go = new GameObject("Snowman");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = feet;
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

            if (thrower)
            {
                // Метатель: красное ведро на голове и снежок в руке.
                Part(go.transform, "Bucket", new Vector2(0f, 1.85f), new Vector2(0.55f, 0.35f), new Color(0.85f, 0.2f, 0.2f), 8);
                Part(go.transform, "BucketRim", new Vector2(0f, 1.68f), new Vector2(0.7f, 0.08f), new Color(0.6f, 0.12f, 0.12f), 8);
                SpriteObjLocal(go.transform, "HeldBall", circle, new Vector2(0.55f, 1.15f), new Vector2(0.4f, 0.4f), new Color(0.85f, 0.93f, 1f), 9);
            }

            var s = go.AddComponent<AyazSnowman>();
            s.patrolDistance = patrol;
            s.spiky = spiky;
            if (spiky) s.speed = 1.2f;
            s.thrower = thrower;
            s.body = bodySr;
            s.ballSprite = circle;
            s.ballMaterial = spriteMaterial;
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
            // Весь мир в одном пиксельном стиле с героем: тайлы, лёд, ёлки, подарки, таблички.
            tileTopLeft = PixelSprite(w + "Tile_TopLeft.png", "Tile_TopLeft", 128f, Center, true);
            tileTop = PixelSprite(w + "Tile_Top.png", "Tile_Top", 128f, Center, true);
            tileTopRight = PixelSprite(w + "Tile_TopRight.png", "Tile_TopRight", 128f, Center, true);
            tileLeft = PixelSprite(w + "Tile_Left.png", "Tile_Left", 128f, Center, true);
            tileMiddle = PixelSprite(w + "Tile_Middle.png", "Tile_Middle", 128f, Center, true);
            tileRight = PixelSprite(w + "Tile_Right.png", "Tile_Right", 128f, Center, true);
            iceBoxSprite = PixelSprite(w + "IceBox.png", "IceBox", 101f, Center);
            // Персонажи — пиксель-арт: уменьшаем исходник до ~32 px в высоту, без сглаживания, с тёмным контуром.
            snowmanSprite = PixelSprite(w + "SnowMan.png", "SnowMan", 100f, Bottom);
            treeSprite = PixelSprite(w + "Tree_2.png", "Tree", 100f, Bottom);
            crystalSprite = PixelSprite(w + "Crystal.png", "Crystal", 100f, Bottom);
            signSprite = PixelSprite(w + "Sign_2.png", "Sign", 100f, Bottom);

            // Кадры героя 173x200: 114 px на юнит даёт рост около 1.75 юнита.
            // Ноги в кадре стойки чуть выше нижнего края — поднимаем опорную точку.
            string h = PacksDir + "/Hero/";
            var heroPivot = new Vector2(0.5f, 0.045f);
            heroIdle = new Sprite[8];
            for (int i = 0; i < heroIdle.Length; i++)
                heroIdle[i] = PixelSprite(h + "idle_" + (i + 1).ToString("00") + ".png", "Hero_idle_" + i, 114f, heroPivot);
            heroRun = new Sprite[11];
            for (int i = 0; i < heroRun.Length; i++)
                heroRun[i] = PixelSprite(h + "run_" + (i + 1).ToString("00") + ".png", "Hero_run_" + i, 114f, heroPivot);
            heroJumpUp = PixelSprite(h + "jump_01.png", "Hero_jump_0", 114f, heroPivot);
            heroJumpFall = PixelSprite(h + "jump_02.png", "Hero_jump_1", 114f, heroPivot);
        }

        // ---------- Пиксель-арт ----------

        const string PixelDir = ArtDir + "/Pixel";
        // Плотность пикселей у всех персонажей одна: 18 пикселей на юнит (герой ~32 px в высоту).
        const float PixelPPU = 18f;
        static readonly Color32 OutlineColor = new Color32(22, 26, 48, 255);

        // Делает из гладкой картинки пиксельную: уменьшает (усреднение с учётом прозрачности),
        // режет полупрозрачность, сокращает цвета, обводит тёмным контуром. Сохраняет PNG в Art/Pixel
        // и импортирует без сглаживания. Исходник (CC0) не меняется.
        static Sprite PixelSprite(string srcPath, string name, float srcPPU, Vector2 pivot, bool tile = false)
        {
            if (!File.Exists(srcPath))
            {
                Debug.LogError("[Ayaz] Нет картинки: " + srcPath + " — используется квадрат.");
                return square;
            }
            var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            src.LoadImage(File.ReadAllBytes(srcPath));

            float scale = PixelPPU / srcPPU;
            int w = Mathf.Max(1, Mathf.RoundToInt(src.width * scale));
            int hgt = Mathf.Max(1, Mathf.RoundToInt(src.height * scale));
            var sp = src.GetPixels32();
            var dst = new Color32[w * hgt];

            for (int y = 0; y < hgt; y++)
            for (int x = 0; x < w; x++)
            {
                int x0 = x * src.width / w, x1 = Mathf.Max(x0 + 1, (x + 1) * src.width / w);
                int y0 = y * src.height / hgt, y1 = Mathf.Max(y0 + 1, (y + 1) * src.height / hgt);
                float r = 0, g = 0, b = 0, a = 0; int n = 0;
                for (int sy = y0; sy < y1; sy++)
                for (int sx = x0; sx < x1; sx++)
                {
                    var c = sp[sy * src.width + sx];
                    float ca = c.a / 255f;
                    r += c.r * ca; g += c.g * ca; b += c.b * ca; a += ca; n++;
                }
                if (a / n < 0.45f) { dst[y * w + x] = new Color32(0, 0, 0, 0); continue; }
                // 8 уровней на канал — ограниченная палитра, как в пиксель-арте.
                dst[y * w + x] = new Color32(Quant(r / a), Quant(g / a), Quant(b / a), 255);
            }

            // Контур: прозрачный пиксель рядом с непрозрачным становится тёмным (у тайлов не нужен — они стыкуются).
            var outlined = (Color32[])dst.Clone();
            for (int y = 0; y < hgt && !tile; y++)
            for (int x = 0; x < w; x++)
            {
                if (dst[y * w + x].a != 0) continue;
                bool edge = (x > 0 && dst[y * w + x - 1].a != 0) || (x < w - 1 && dst[y * w + x + 1].a != 0)
                         || (y > 0 && dst[(y - 1) * w + x].a != 0) || (y < hgt - 1 && dst[(y + 1) * w + x].a != 0);
                if (edge) outlined[y * w + x] = OutlineColor;
            }

            var tex = new Texture2D(w, hgt, TextureFormat.RGBA32, false);
            tex.SetPixels32(outlined);
            tex.Apply();
            EnsureFolder(PixelDir);
            string path = PixelDir + "/" + name + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(src);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            var s = new TextureImporterSettings();
            importer.ReadTextureSettings(s);
            s.spritePixelsPerUnit = PixelPPU;
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spritePivot = pivot;
            s.spriteMeshType = tile ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            s.mipmapEnabled = false;
            s.alphaIsTransparency = true;
            s.filterMode = FilterMode.Point;
            s.wrapMode = tile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.SetTextureSettings(s);
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static byte Quant(float v)
        {
            const int levels = 8;
            int q = Mathf.RoundToInt(Mathf.Clamp(v, 0f, 255f) / 255f * (levels - 1));
            return (byte)(q * 255 / (levels - 1));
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

        // ---------- Звук ----------

        // Объект со всеми звуками висит на камере: AudioListener там же, громкость не зависит от расстояния.
        static void BuildAudio(Transform cam)
        {
            var go = new GameObject("Audio");
            go.transform.SetParent(cam, false);
            var a = go.AddComponent<AyazAudio>();
            a.music = new[] { Clip("Music_JingleBells.mp3", true), Clip("Music_Chiptune.mp3", true) };
            a.wind = Clip("Wind.ogg", true);
            a.jump = Clip("Jump.ogg");
            a.build = Clip("Build.ogg");
            a.snowball = Clip("Snowball.ogg");
            a.gift = Clip("Gift.ogg");
            a.giftDrop = Clip("GiftDrop.ogg");
            a.hit = Clip("Hit.ogg");
            a.stomp = Clip("Stomp.ogg");
            a.checkpoint = Clip("Checkpoint.ogg");
            a.noSnow = Clip("NoSnow.ogg");
            a.tick = Clip("Tick.ogg");
            a.win = Clip("Win.wav", true);
            a.lose = Clip("Lose.ogg");
        }

        // Загрузить звук из Assets/Ayaz/Audio. Длинные (музыку) грузим потоком, чтобы не держать в памяти.
        static AudioClip Clip(string file, bool stream = false)
        {
            string path = Root + "/Audio/" + file;
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null)
            {
                Debug.LogWarning("[Ayaz] Нет звука: " + path);
                return null;
            }
            var s = importer.defaultSampleSettings;
            s.loadType = stream ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.6f;
            importer.defaultSampleSettings = s;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        // ---------- Атмосфера ----------

        // ---------- Города ----------

        // Пустой уровень: корень в точке (ox, 0), старт героя, параметры для экрана.
        static AyazLevel LevelRoot(string name, float ox, string title, string subtitle, float time)
        {
            var go = new GameObject(name);
            go.transform.position = new Vector3(ox, 0f, 0f);
            var level = go.AddComponent<AyazLevel>();
            level.title = title;
            level.subtitle = subtitle;
            level.timeLimit = time;
            var start = new GameObject("PlayerStart");
            start.transform.SetParent(go.transform, false);
            start.transform.localPosition = new Vector3(-6f, 1f, 0f);
            level.playerStart = start.transform;
            // Камера на старте уровня: над героем со сдвигом (3, 1.5) — от неё считается параллакс фона.
            layerAnchor = new Vector2(ox - 3f, 2.5f);
            return level;
        }

        // Зона падения под уровнем.
        static void KillZone(Transform parent)
        {
            var kill = new GameObject("KillZone");
            kill.transform.SetParent(parent, false);
            kill.transform.localPosition = new Vector3(60f, -10f, 0f);
            var col = kill.AddComponent<BoxCollider2D>();
            col.size = new Vector2(400f, 2f);
            col.isTrigger = true;
            kill.AddComponent<AyazKillZone>();
        }

        // Подсказка в мире и табличка под ней на земле.
        static void Hint(Transform parent, Vector2 textPos, string text, float signX, float signY = 0f)
        {
            WorldText(parent, textPos, text);
            Decor(parent, "Sign", signSprite, new Vector2(signX, signY), 1f);
        }

        // 1. Алматы — обучение: каждая механика по очереди, с подсказкой перед ней.
        static AyazLevel BuildAlmaty(float ox)
        {
            var level = LevelRoot("Level1_Almaty", ox, "ALMATY", "LEARN THE SNOW UNDER ALATAU", 120f);
            var t = level.transform;
            Color ice = new Color(0.6f, 0.8f, 0.95f);

            Ground(t, -10f, 14f);
            Ground(t, 17f, 38f);
            Ground(t, 38f, 44f, 5.5f);     // высокая стена: только по снежной ступеньке
            Ground(t, 44f, 58f);
            Ground(t, 66f, 86f);           // яма 58..66 — через снежный мост
            IcePlatform(t, new Vector2(24f, 2.5f), new Vector2(4f, 0.5f), ice);
            IcePlatform(t, new Vector2(72f, 2.5f), new Vector2(4f, 0.5f), ice);

            WorldText(t, new Vector2(-6f, 4f), "A/D - RUN   SPACE - JUMP");
            WorldText(t, new Vector2(5f, 4.5f), "JUMP ON A SNOWMAN TO STOP HIM");
            WorldText(t, new Vector2(21f, 5.5f), "ICE IS SLIPPERY. RUNNING ON SNOW REFILLS YOUR SNOW");
            Hint(t, new Vector2(34f, 7.5f), "TOO HIGH? JUMP, THEN E - A SNOW STEP UNDER YOU", 35.5f);
            Hint(t, new Vector2(51f, 4.5f), "ICY SNOWMAN? X - ROLL A SNOWBALL", 49.5f);
            Hint(t, new Vector2(61f, 4f), "TOO WIDE? E - BUILD A SNOW BRIDGE. BLOCKS MELT!", 56.5f);
            Hint(t, new Vector2(69f, 7f), "HE THROWS SNOWBALLS! HIDE BEHIND A SNOW BLOCK (E) OR STOMP HIM", 67.5f);
            WorldText(t, new Vector2(80f, 5.5f), "ALL RED GIFTS = THE SHANYRAK OPENS");

            level.goal = Yurt(t, new Vector2(83f, 0f));
            level.gifts = new[]
            {
                Gift(t, new Vector2(2f, 0.8f), false),
                Gift(t, new Vector2(24f, 3.5f), false),     // на ледяной платформе
                Gift(t, new Vector2(41f, 6.3f), false),     // на стене
                Gift(t, new Vector2(72f, 3.5f), false),
                Gift(t, new Vector2(15.5f, 2.5f), true),    // бонус над первой ямой
                Gift(t, new Vector2(62f, 2.5f), true),      // бонус над широкой ямой
            };
            level.checkpoints = new[] { Checkpoint(t, new Vector2(46f, 0f)) };
            level.snowmen = new[]
            {
                Snowman(t, new Vector2(9f, 0f), 3f, false),
                Snowman(t, new Vector2(29f, 0f), 2.5f, false),
                Snowman(t, new Vector2(53f, 0f), 2.5f, true),
                Snowman(t, new Vector2(78f, 0f), 0f, false, true),
            };
            KillZone(t);

            BuildSky(t, 9f);
            AlmatyBackground(t);
            return level;
        }

        // 2. Караганда — шахтёрский город: терриконы, копры, шахтные провалы.
        static AyazLevel BuildKaraganda(float ox)
        {
            var level = LevelRoot("Level2_Karaganda", ox, "KARAGANDA", "CITY OF MINERS", 150f);
            var t = level.transform;
            Color ice = new Color(0.6f, 0.8f, 0.95f);

            Ground(t, -10f, 10f);
            Ground(t, 14f, 26f);
            Ground(t, 34f, 44f);            // провал 26..34 — мост
            Ground(t, 44f, 48f, 5f);        // стена
            Ground(t, 48f, 60f, 2f);        // плато
            Ground(t, 64f, 80f);
            Ground(t, 88f, 96f);            // провал 80..88 — мост
            Ground(t, 96f, 99f, 4.5f);      // стена
            Ground(t, 99f, 114f);
            IcePlatform(t, new Vector2(20f, 2.5f), new Vector2(3f, 0.5f), ice);
            IcePlatform(t, new Vector2(68f, 2.5f), new Vector2(3f, 0.5f), ice);
            IcePlatform(t, new Vector2(72f, 4.5f), new Vector2(3f, 0.5f), ice);

            WorldText(t, new Vector2(-5f, 4.5f), "KARAGANDA - CITY OF MINERS");
            Hint(t, new Vector2(29f, 4.5f), "AN OLD MINE SHAFT! BRIDGE IT WITH SNOW", 24.5f);
            WorldText(t, new Vector2(42f, 8f), "MINERS CLIMB - SO CAN YOU");
            Hint(t, new Vector2(73f, 8f), "TWO ICY ONES - ROLL SNOWBALLS", 65.5f);
            WorldText(t, new Vector2(84f, 5f), "GO, SHAKHTER! BUILD THE BRIDGE!");
            WorldText(t, new Vector2(105f, 5f), "GLORY TO THE MINERS - HAPPY NEW YEAR!");

            level.goal = Yurt(t, new Vector2(111f, 0f));
            level.gifts = new[]
            {
                Gift(t, new Vector2(20f, 3.5f), false),
                Gift(t, new Vector2(54f, 3f), false),       // на плато
                Gift(t, new Vector2(92f, 0.8f), false),
                Gift(t, new Vector2(104f, 0.8f), false),
                Gift(t, new Vector2(30f, 3.5f), true),      // бонус над провалом
                Gift(t, new Vector2(72f, 5.5f), true),      // бонус на верхнем льду
            };
            level.checkpoints = new[]
            {
                Checkpoint(t, new Vector2(36f, 0f)),
                Checkpoint(t, new Vector2(90f, 0f)),
            };
            level.snowmen = new[]
            {
                Snowman(t, new Vector2(5f, 0f), 3f, false),
                Snowman(t, new Vector2(23f, 0f), 2f, true),
                Snowman(t, new Vector2(56f, 2f), 0f, false, true),
                Snowman(t, new Vector2(70f, 0f), 2.5f, true),
                Snowman(t, new Vector2(76f, 0f), 2f, true),
                Snowman(t, new Vector2(107f, 0f), 0f, false, true),
            };
            KillZone(t);

            BuildSky(t, 12f);
            KaragandaBackground(t);
            return level;
        }

        // 3. Астана — столица и финал: длинный лёд, высокие стены, ледяные снеговики.
        static AyazLevel BuildAstana(float ox)
        {
            var level = LevelRoot("Level3_Astana", ox, "ASTANA", "THE CAPITAL. MINUS 40 AND ONE LAST SHANYRAK", 160f);
            var t = level.transform;
            Color ice = new Color(0.6f, 0.8f, 0.95f);

            Ground(t, -10f, 12f);
            Ground(t, 16f, 30f);
            Ground(t, 42f, 50f);            // яма 30..42 с ледяным островом посередине
            Ground(t, 50f, 53f, 5.5f);      // стена
            Ground(t, 53f, 64f, 3f);        // плато
            Ground(t, 72f, 96f);            // яма 64..72 — мост
            Ground(t, 100f, 118f);
            IcePlatform(t, new Vector2(19f, 2.5f), new Vector2(3f, 0.5f), ice);
            IcePlatform(t, new Vector2(24f, 4f), new Vector2(3f, 0.5f), ice);
            IcePlatform(t, new Vector2(36f, -0.25f), new Vector2(4f, 0.5f), ice);   // ледяной остров
            IcePlatform(t, new Vector2(84f, 2.5f), new Vector2(4f, 0.5f), ice);

            WorldText(t, new Vector2(-5f, 4.5f), "ASTANA - THE CAPITAL. MINUS 40 TONIGHT!");
            WorldText(t, new Vector2(36f, 4f), "FROZEN ISHIM - DON'T SLIDE OFF THE ICE");
            WorldText(t, new Vector2(68f, 6.5f), "LAST BRIDGE BEFORE THE SQUARE");
            WorldText(t, new Vector2(109f, 5.5f), "BAITEREK IS WATCHING - THE LAST SHANYRAK!");

            level.goal = Yurt(t, new Vector2(115f, 0f));
            level.gifts = new[]
            {
                Gift(t, new Vector2(2f, 0.8f), false),
                Gift(t, new Vector2(24f, 5f), false),       // на верхнем льду
                Gift(t, new Vector2(58f, 4f), false),       // на плато
                Gift(t, new Vector2(84f, 3.5f), false),
                Gift(t, new Vector2(36f, 2.5f), true),      // бонус над ледяным островом
                Gift(t, new Vector2(92f, 5.5f), true),      // бонус высоко: снежная башня
            };
            level.checkpoints = new[]
            {
                Checkpoint(t, new Vector2(44f, 0f)),
                Checkpoint(t, new Vector2(74f, 0f)),
            };
            level.snowmen = new[]
            {
                Snowman(t, new Vector2(6f, 0f), 3f, false),
                Snowman(t, new Vector2(27f, 0f), 2f, true),
                Snowman(t, new Vector2(60f, 3f), 2f, true),
                Snowman(t, new Vector2(80f, 0f), 0f, false, true),
                Snowman(t, new Vector2(90f, 0f), 2.5f, true),
                Snowman(t, new Vector2(107f, 0f), 2f, true),
            };
            KillZone(t);

            BuildSky(t, 6f);
            AstanaBackground(t);
            return level;
        }

        // ---------- Фоны городов ----------

        static readonly Color SkyColor = new Color(0.03f, 0.05f, 0.14f);
        static readonly Color Warm = new Color(1f, 0.75f, 0.35f);

        // Звёзды и луна — у каждого города своё небо, почти неподвижное.
        static void BuildSky(Transform level, float moonX)
        {
            var rnd = new System.Random(2026);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var stars = Layer(level, "Stars", 0.95f, 0.95f);
            for (int i = 0; i < 160; i++)
            {
                float s = R(0.04f, 0.12f);
                var c = new Color(1f, 1f, R(0.8f, 1f), R(0.4f, 1f));
                SpriteObj(stars, "Star", circle, new Vector2(R(-20f, 26f), R(0.5f, 8.5f)), new Vector2(s, s), c, -50);
            }
            var moon = Layer(level, "Moon", 0.95f, 0.95f);
            SpriteObj(moon, "Glow", circle, new Vector2(moonX, 6.5f), new Vector2(3.2f, 3.2f), new Color(1f, 0.95f, 0.75f, 0.12f), -46);
            SpriteObj(moon, "Moon", circle, new Vector2(moonX, 6.5f), new Vector2(1.6f, 1.6f), new Color(1f, 0.96f, 0.82f), -45);
        }

        // Алматы: две гряды Алатау, Кок-Тобе с телебашней, огни города.
        static void AlmatyBackground(Transform level)
        {
            var farSprite = CreateMountainSprite(ArtDir + "/Mountains_Far.png", 11,
                new Color(0.13f, 0.17f, 0.33f), new Color(0.55f, 0.62f, 0.8f), 1f);
            var nearSprite = CreateMountainSprite(ArtDir + "/Mountains_Near.png", 47,
                new Color(0.08f, 0.1f, 0.22f), new Color(0.75f, 0.82f, 0.95f), 0.75f);
            var far = Layer(level, "Mountains_Far", 0.85f, 0.9f);
            for (float x = -24f; x <= 40f; x += 16f)
                SpriteObj(far, "Mountains", farSprite, new Vector2(x, 1.6f), Vector2.one, Color.white, -40);
            var near = Layer(level, "Mountains_Near", 0.6f, 0.8f);
            for (float x = -24f; x <= 72f; x += 16f)
                SpriteObj(near, "Mountains", nearSprite, new Vector2(x, 1f), Vector2.one, Color.white, -35);

            // Кок-Тобе: холм и телебашня с красными огнями.
            var tower = Layer(level, "KokTobe", 0.55f, 0.8f);
            KokTobe(tower, 8f);
            KokTobe(tower, 40f);

            var city = Layer(level, "City", 0.3f, 0.5f);
            City(city, -12f, 70f, 1.2f, 3f, 101);
        }

        static void KokTobe(Transform layer, float x)
        {
            Color hill = new Color(0.06f, 0.08f, 0.19f);
            Color steel = new Color(0.16f, 0.19f, 0.32f);
            SpriteObj(layer, "Hill", circle, new Vector2(x, 0.3f), new Vector2(9f, 4f), hill, -34);
            SpriteObj(layer, "Tower", triangle, new Vector2(x, 2.1f), new Vector2(0.9f, 6f), steel, -33);
            SpriteObj(layer, "Mast", square, new Vector2(x, 8.4f), new Vector2(0.08f, 1.2f), steel, -33);
            for (int i = 0; i < 3; i++)
                SpriteObj(layer, "Red", circle, new Vector2(x, 3.5f + i * 2.4f), new Vector2(0.18f, 0.18f), new Color(1f, 0.25f, 0.25f), -32);
        }

        // Караганда: низкие холмы степи, терриконы в снегу, шахтные копры со звездой, пятиэтажки.
        static void KaragandaBackground(Transform level)
        {
            var rnd = new System.Random(1934);   // год основания Караганды
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

            var hillSprite = CreateMountainSprite(ArtDir + "/Hills_Steppe.png", 5,
                new Color(0.1f, 0.12f, 0.24f), new Color(0.6f, 0.66f, 0.82f), 0.4f);
            var far = Layer(level, "Steppe", 0.85f, 0.9f);
            for (float x = -24f; x <= 40f; x += 16f)
                SpriteObj(far, "Hills", hillSprite, new Vector2(x, 0.6f), Vector2.one, Color.white, -40);

            // Терриконы: тёмные конусы породы со снежной шапкой.
            var heaps = Layer(level, "Terrikons", 0.6f, 0.8f);
            Color rock = new Color(0.1f, 0.09f, 0.14f);
            Color cap = new Color(0.78f, 0.82f, 0.95f);
            for (float x = -16f; x <= 70f; x += R(8f, 12f))
            {
                float w = R(6f, 9f), h = R(3f, 5f);
                SpriteObj(heaps, "Terrikon", triangle, new Vector2(x, 0f), new Vector2(w, h), rock, -36);
                SpriteObj(heaps, "Snow", triangle, new Vector2(x, h * 0.72f), new Vector2(w * 0.28f, h * 0.28f), cap, -35);
            }

            // Копры — башни над шахтами, с колесом и красной звездой.
            var frames = Layer(level, "Headframes", 0.45f, 0.7f);
            for (float x = -2f; x <= 70f; x += 24f)
                Headframe(frames, x);

            var city = Layer(level, "City", 0.3f, 0.5f);
            City(city, -12f, 85f, 1.6f, 2.4f, 202);
        }

        static void Headframe(Transform layer, float x)
        {
            Color steel = new Color(0.13f, 0.12f, 0.2f);
            var l = SpriteObj(layer, "Leg", square, new Vector2(x - 0.55f, 3f), new Vector2(0.18f, 6.1f), steel, -33);
            l.localRotation = Quaternion.Euler(0f, 0f, -6f);
            var r = SpriteObj(layer, "Leg", square, new Vector2(x + 0.55f, 3f), new Vector2(0.18f, 6.1f), steel, -33);
            r.localRotation = Quaternion.Euler(0f, 0f, 6f);
            for (int i = 1; i <= 3; i++)
                SpriteObj(layer, "Bar", square, new Vector2(x, i * 1.5f), new Vector2(1.6f - i * 0.25f, 0.12f), steel, -33);
            SpriteObj(layer, "Top", square, new Vector2(x, 6f), new Vector2(1.6f, 0.25f), steel, -33);
            // Колесо: тёмный круг с «дыркой» цвета неба.
            SpriteObj(layer, "Wheel", circle, new Vector2(x, 6.7f), new Vector2(1.3f, 1.3f), steel, -33);
            SpriteObj(layer, "WheelHole", circle, new Vector2(x, 6.7f), new Vector2(0.95f, 0.95f), SkyColor, -32);
            SpriteObj(layer, "Hub", circle, new Vector2(x, 6.7f), new Vector2(0.2f, 0.2f), steel, -31);
            // Красная звезда: два повёрнутых квадрата.
            Color red = new Color(0.95f, 0.2f, 0.2f);
            SpriteObj(layer, "Star", square, new Vector2(x, 7.7f), new Vector2(0.4f, 0.4f), red, -31);
            var s2 = SpriteObj(layer, "Star", square, new Vector2(x, 7.7f), new Vector2(0.4f, 0.4f), red, -31);
            s2.localRotation = Quaternion.Euler(0f, 0f, 45f);
            // Надшахтное здание с окнами.
            Building(layer, x + 1.8f, 3f, 1.6f, steel, -32, new System.Random((int)(x * 10f) + 7));
        }

        // Астана: силуэты небоскрёбов, Хан Шатыр, Байтерек с золотым шаром.
        static void AstanaBackground(Transform level)
        {
            var rnd = new System.Random(1997);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

            var far = Layer(level, "Skyline", 0.8f, 0.9f);
            Color farColor = new Color(0.08f, 0.1f, 0.24f);
            for (float x = -20f; x <= 40f; x += R(1.2f, 2.2f))
                SpriteObj(far, "Tower", square, new Vector2(x, 0f), new Vector2(R(0.8f, 1.6f), R(4f, 9f)), farColor, -40);

            var landmarks = Layer(level, "Landmarks", 0.55f, 0.8f);
            KhanShatyr(landmarks, 18f);
            Baiterek(landmarks, 4f);
            Baiterek(landmarks, 46f);

            var city = Layer(level, "City", 0.3f, 0.5f);
            City(city, -12f, 85f, 2f, 4.5f, 303);
        }

        static void Baiterek(Transform layer, float x)
        {
            Color white = new Color(0.78f, 0.84f, 0.95f);
            Color gold = new Color(1f, 0.78f, 0.3f);
            // Ствол из трёх сходящихся опор.
            SpriteObj(layer, "Trunk", square, new Vector2(x, 2.8f), new Vector2(0.22f, 5.6f), white, -33);
            var a = SpriteObj(layer, "Rib", square, new Vector2(x - 0.3f, 2.8f), new Vector2(0.1f, 5.6f), white, -33);
            a.localRotation = Quaternion.Euler(0f, 0f, -4f);
            var b = SpriteObj(layer, "Rib", square, new Vector2(x + 0.3f, 2.8f), new Vector2(0.1f, 5.6f), white, -33);
            b.localRotation = Quaternion.Euler(0f, 0f, 4f);
            // Чаша: ветви раскрываются вверх.
            var c = SpriteObj(layer, "Branch", square, new Vector2(x - 0.55f, 6.1f), new Vector2(0.12f, 1.6f), white, -33);
            c.localRotation = Quaternion.Euler(0f, 0f, 30f);
            var d = SpriteObj(layer, "Branch", square, new Vector2(x + 0.55f, 6.1f), new Vector2(0.12f, 1.6f), white, -33);
            d.localRotation = Quaternion.Euler(0f, 0f, -30f);
            // Золотой шар со свечением.
            SpriteObj(layer, "Glow", circle, new Vector2(x, 7f), new Vector2(3f, 3f), new Color(1f, 0.8f, 0.35f, 0.18f), -34);
            SpriteObj(layer, "Sphere", circle, new Vector2(x, 7f), new Vector2(1.4f, 1.4f), gold, -32);
        }

        static void KhanShatyr(Transform layer, float x)
        {
            Color tent = new Color(0.22f, 0.27f, 0.45f);
            var t = SpriteObj(layer, "KhanShatyr", triangle, new Vector2(x, 0f), new Vector2(6f, 5.5f), tent, -34);
            t.localRotation = Quaternion.Euler(0f, 0f, -6f);
            for (int i = 1; i <= 4; i++)
                SpriteObj(layer, "Light", square, new Vector2(x - 0.15f * i, i * 1f), new Vector2(5.2f - i * 1.1f, 0.06f), Warm, -33);
        }

        // Ряд домов с горящими окнами от x = fromX до x = toX.
        static void City(Transform layer, float fromX, float toX, float minH, float maxH, int seed)
        {
            var rnd = new System.Random(seed);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            Color wall = new Color(0.05f, 0.06f, 0.15f);
            for (float x = fromX; x <= toX; x += R(1.8f, 3.2f))
                Building(layer, x, R(1.4f, 2.6f), R(minH, maxH), wall, -30, rnd);
        }

        // Дом: тёмный прямоугольник, часть окон горит тёплым светом.
        static void Building(Transform layer, float x, float w, float h, Color wall, int order, System.Random rnd)
        {
            SpriteObj(layer, "House", square, new Vector2(x, h / 2f - 0.5f), new Vector2(w, h + 1f), wall, order);
            for (float wy = 0.4f; wy < h - 0.3f; wy += 0.55f)
                for (float wx = -w / 2f + 0.35f; wx < w / 2f - 0.2f; wx += 0.5f)
                    if (rnd.NextDouble() < 0.3)
                        SpriteObj(layer, "Window", square, new Vector2(x + wx, wy), new Vector2(0.2f, 0.25f), Warm, order + 1);
        }

        // Равнобедренный треугольник 1x1 юнит, опорная точка — середина основания.
        static Sprite CreateTriangleSprite()
        {
            string path = ArtDir + "/Triangle.png";
            if (!File.Exists(path))
            {
                const int n = 64;
                var tex = new Texture2D(n, n);
                var pixels = new Color[n * n];
                for (int y = 0; y < n; y++)
                {
                    float half = (1f - (y + 0.5f) / n) * n / 2f;
                    for (int x = 0; x < n; x++)
                        pixels[y * n + x] = Mathf.Abs(x + 0.5f - n / 2f) <= half ? Color.white : Color.clear;
                }
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);

                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                var s = new TextureImporterSettings();
                importer.ReadTextureSettings(s);
                s.spritePixelsPerUnit = n;
                s.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                s.alphaIsTransparency = true;
                s.mipmapEnabled = false;
                importer.SetTextureSettings(s);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Transform Layer(Transform parent, string name, float factorX, float factorY)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<AyazParallax>();
            p.factorX = factorX;
            p.factorY = factorY;
            p.useAnchor = true;
            p.anchor = layerAnchor;
            return go.transform;
        }

        static Transform SpriteObj(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 scale, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
            sr.color = color;
            sr.sortingOrder = order;
            return go.transform;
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
