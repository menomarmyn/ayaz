using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace AyazAta.EditorTools
{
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

        static Vector2 layerAnchor;
        static Material spriteMaterial;
        static Material particleMaterial;
        static Material flashMaterial;
        static Material textMaterial;
        static TMP_FontAsset uiFont;
        static Sprite[] ratKing;
        static System.Collections.Generic.Dictionary<string, Sprite[]> houses = new System.Collections.Generic.Dictionary<string, Sprite[]>();
        static Sprite buttonSprite;
        static Sprite panelSprite;

        const string PacksDir = ArtDir + "/Packs";
        static Sprite tileTopLeft, tileTop, tileTopRight, tileLeft, tileMiddle, tileRight;
        static Sprite snowmanSprite, treeSprite, iceBoxSprite, crystalSprite, signSprite;
        static Sprite[] heroIdle, heroRun;
        static Sprite[] snowWalk, snowIdle, snowThrow;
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
            flashMaterial = CreateFlashMaterial();
            var noFriction = CreateNoFrictionMaterial();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            particleMaterial = CreateParticleMaterial();
            triangle = CreateTriangleSprite();
            var levels = new[]
            {
                BuildAlmaty(0f),
                BuildKaraganda(1000f),
                BuildAstana(2000f),
                BuildSquare(3000f),
            };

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
            if (flashMaterial != null) sr.sharedMaterial = flashMaterial;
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

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(levels[0].playerStart.position.x + 3f, 2.5f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.05f, 0.14f);
            camGo.AddComponent<AudioListener>();
            var follow = camGo.AddComponent<AyazCamera>();
            follow.target = playerGo.transform;

            BuildSnowfall(camGo.transform);
            var fireworks = BuildFireworks();
            BuildFX(cam);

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

        static readonly Color Navy = new Color(0.12f, 0.17f, 0.34f, 0.94f);
        static readonly Color Ice = new Color(0.8f, 0.93f, 1f);
        static readonly Color Gold = new Color(1f, 0.82f, 0.35f);
        static readonly Color ButtonBlue = new Color(0.22f, 0.45f, 0.85f);

        static void BuildUI(AyazGame game)
        {
            buttonSprite = PixelUISprite(ArtDir + "/UI_Button.png", false);
            panelSprite = PixelUISprite(ArtDir + "/UI_Panel.png", true);
            textMaterial = CreateTextMaterial();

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

            var start = Panel(canvasGo.transform, "StartPanel", new Color(0.02f, 0.04f, 0.12f, 0.66f));
            Band(start, "TopShade", new Vector2(0f, 1f), 420f, new Color(0.01f, 0.02f, 0.08f, 0.55f));
            Band(start, "BottomShade", new Vector2(0f, 0f), 260f, new Color(0.01f, 0.02f, 0.08f, 0.55f));
            var title = Text(start, "Title", "AYAZ ATA", 150, new Vector2(0f, 345f), Ice);
            title.fontStyle = FontStyles.Bold;
            title.characterSpacing = 10f;
            title.gameObject.AddComponent<AyazUIPulse>();
            Text(start, "Subtitle", "SAVE THE NEW YEAR", 46, new Vector2(0f, 245f), Gold).characterSpacing = 6f;
            var best = Text(start, "Best", "BEST 0", 34, new Vector2(0f, 180f), new Color(1f, 0.92f, 0.6f));
            best.rectTransform.sizeDelta = new Vector2(800f, 70f);

            var play = ButtonUI(start, "PlayButton", "PLAY", new Vector2(0f, 50f), new Vector2(560f, 130f), new Color(0.95f, 0.3f, 0.3f), Color.white, 60);
            UnityEventTools.AddPersistentListener(play.onClick, game.StartGame);
            play.gameObject.AddComponent<AyazUIPop>().delay = 0.1f;
            var howButton = ButtonUI(start, "HowButton", "HOW TO PLAY", new Vector2(0f, -85f), new Vector2(560f, 110f), ButtonBlue, Color.white, 40);
            var soundMenu = ButtonUI(start, "SoundButton", "SOUND: ON (M)", new Vector2(0f, -205f), new Vector2(560f, 100f), new Color(0.45f, 0.55f, 0.75f), Color.white, 34);
            UnityEventTools.AddPersistentListener(soundMenu.onClick, game.ToggleSound);
            howButton.gameObject.AddComponent<AyazUIPop>().delay = 0.16f;
            soundMenu.gameObject.AddComponent<AyazUIPop>().delay = 0.22f;
            string[] langs = { "EN", "RU", "KZ" };
            for (int i = 0; i < langs.Length; i++)
            {
                var lb = ButtonUI(start, "Lang_" + langs[i], langs[i], new Vector2(-190f + 190f * i, -320f), new Vector2(170f, 90f), new Color(0.3f, 0.4f, 0.62f), Color.white, 36);
                UnityEventTools.AddIntPersistentListener(lb.onClick, game.SetLanguage, i);
            }
            Text(start, "Tagline", "COLLECT THE GIFTS - BEAT MIDNIGHT", 32, new Vector2(0f, -450f), new Color(0.75f, 0.82f, 0.95f));

            var how = Panel(start, "HowToPlay", new Color(0.01f, 0.02f, 0.08f, 0.7f));
            var howCard = Card(how, "HowCard", new Vector2(0f, 0f), new Vector2(1320f, 720f), Navy);
            var howTitle = Text(howCard, "HowTitle", "HOW TO PLAY", 64, new Vector2(0f, 270f), Gold);
            howTitle.fontStyle = FontStyles.Bold;
            howTitle.rectTransform.sizeDelta = new Vector2(1200f, 100f);
            var hint = Text(howCard, "Hint", AyazLoc.StartHint, 34, new Vector2(0f, 10f), Color.white);
            hint.rectTransform.sizeDelta = new Vector2(1200f, 380f);
            hint.enableAutoSizing = true;
            hint.fontSizeMin = 20f;
            hint.fontSizeMax = 34f;
            hint.lineSpacing = 14f;
            var howBack = ButtonUI(howCard, "BackButton", "BACK", new Vector2(0f, -270f), new Vector2(420f, 110f), new Color(0.95f, 0.3f, 0.3f), Color.white, 44);
            UnityEventTools.AddBoolPersistentListener(howBack.onClick, how.gameObject.SetActive, false);
            UnityEventTools.AddBoolPersistentListener(howButton.onClick, how.gameObject.SetActive, true);
            howCard.gameObject.AddComponent<AyazUIPop>();
            how.gameObject.SetActive(false);

            var hud = new GameObject("HUD", typeof(RectTransform));
            hud.transform.SetParent(canvasGo.transform, false);
            Stretch(hud.GetComponent<RectTransform>());

            var clockPill = Card(hud.transform, "ClockPill", Vector2.zero, new Vector2(380f, 104f), Navy);
            Anchor(clockPill, new Vector2(0.5f, 1f), new Vector2(0f, -24f));
            var clock = Text(clockPill, "Clock", "23:58:00", 64, Vector2.zero, Color.white);
            clock.fontStyle = FontStyles.Bold;
            Stretch(clock.rectTransform);

            var giftPill = Card(hud.transform, "GiftPill", Vector2.zero, new Vector2(640f, 84f), Navy);
            Anchor(giftPill, new Vector2(0f, 1f), new Vector2(30f, -30f), new Vector2(0f, 1f));
            var icon = Img(giftPill, "GiftIcon", square, new Vector2(48f, 0f), new Vector2(46f, 46f), new Color(0.9f, 0.2f, 0.25f));
            Img(icon, "RibbonV", square, Vector2.zero, new Vector2(12f, 46f), new Color(1f, 0.85f, 0.3f));
            Img(icon, "RibbonH", square, Vector2.zero, new Vector2(46f, 12f), new Color(1f, 0.85f, 0.3f));
            var giftText = Text(giftPill, "Gifts", "GIFTS 0/0", 40, new Vector2(0f, 0f), Color.white);
            LeftText(giftText, 92f, 900f);

            var snowPill = Card(hud.transform, "SnowPill", Vector2.zero, new Vector2(640f, 84f), Navy);
            Anchor(snowPill, new Vector2(0f, 1f), new Vector2(30f, -128f), new Vector2(0f, 1f));
            var flake = Img(snowPill, "SnowIcon", circle, new Vector2(48f, 0f), new Vector2(42f, 42f), Ice);
            Img(flake, "Core", circle, Vector2.zero, new Vector2(18f, 18f), new Color(0.5f, 0.75f, 1f));
            var snowText = Text(snowPill, "Snow", "SNOW ", 36, Vector2.zero, Ice);
            LeftText(snowText, 92f, 200f);
            var cells = new Image[5];
            for (int i = 0; i < cells.Length; i++)
            {
                var back = Img(snowPill, "Cell" + i, panelSprite, new Vector2(270f + i * 72f, 0f), new Vector2(64f, 48f), new Color(0.08f, 0.12f, 0.25f, 0.85f));
                back.GetComponent<Image>().type = UnityEngine.UI.Image.Type.Sliced;
                back.GetComponent<Image>().pixelsPerUnitMultiplier = 0.4f;
                var fill = Img(back, "Fill", square, Vector2.zero, new Vector2(52f, 36f), Ice).GetComponent<Image>();
                fill.type = UnityEngine.UI.Image.Type.Filled;
                fill.fillMethod = UnityEngine.UI.Image.FillMethod.Vertical;
                fill.fillOrigin = 0;
                cells[i] = fill;
            }

            var cityPill = Card(hud.transform, "CityPill", Vector2.zero, new Vector2(380f, 84f), Navy);
            Anchor(cityPill, new Vector2(1f, 1f), new Vector2(-30f, -30f));
            var cityBadge = Text(cityPill, "CityBadge", "ALMATY", 40, Vector2.zero, Gold);
            cityBadge.fontStyle = FontStyles.Bold;
            Stretch(cityBadge.rectTransform);
            Object.DestroyImmediate(cityBadge.GetComponent<AyazLocText>());
            game.cityBadge = cityBadge;

            var warnText = Text(hud.transform, "Warn", "COLLECT ALL GIFTS FIRST!", 56, new Vector2(0f, 250f), new Color(1f, 0.45f, 0.45f));
            warnText.fontStyle = FontStyles.Bold;
            warnText.gameObject.SetActive(false);

            var result = Panel(canvasGo.transform, "ResultPanel", new Color(0.01f, 0.02f, 0.08f, 0.55f));
            var resultCard = Card(result, "ResultCard", new Vector2(0f, 20f), new Vector2(1440f, 740f), Navy);
            resultCard.gameObject.AddComponent<AyazUIPop>().from = 0.6f;
            var resultText = Text(resultCard, "ResultText", "RESULT", 58, new Vector2(0f, 100f), Color.white);
            resultText.rectTransform.sizeDelta = new Vector2(1320f, 480f);
            resultText.enableAutoSizing = true;
            resultText.fontSizeMin = 28f;
            resultText.fontSizeMax = 58f;
            var again = ButtonUI(resultCard, "AgainButton", "PLAY AGAIN", new Vector2(0f, -260f), new Vector2(520f, 120f), Gold, Navy, 50);
            UnityEventTools.AddPersistentListener(again.onClick, game.Restart);

            var cityText = Text(canvasGo.transform, "CityTitle", "1/3  ALMATY", 110, new Vector2(0f, 120f), Gold);
            cityText.fontStyle = FontStyles.Bold;
            cityText.rectTransform.sizeDelta = new Vector2(1800f, 360f);
            cityText.gameObject.AddComponent<AyazUIPop>().from = 0.5f;
            cityText.gameObject.SetActive(false);

            var pause = Panel(canvasGo.transform, "PausePanel", new Color(0.01f, 0.02f, 0.08f, 0.6f));
            var pauseCard = Card(pause, "PauseCard", Vector2.zero, new Vector2(640f, 800f), Navy);
            pauseCard.gameObject.AddComponent<AyazUIPop>();
            var pauseTitle = Text(pauseCard, "PauseTitle", "PAUSE", 96, new Vector2(0f, 290f), Ice);
            pauseTitle.fontStyle = FontStyles.Bold;
            pauseTitle.rectTransform.sizeDelta = new Vector2(600f, 140f);
            Text(pauseCard, "PauseHint", "ESC - CONTINUE", 30, new Vector2(0f, 205f), new Color(1f, 1f, 1f, 0.7f)).rectTransform.sizeDelta = new Vector2(600f, 60f);
            var resume = ButtonUI(pauseCard, "ResumeButton", "CONTINUE", new Vector2(0f, 80f), new Vector2(500f, 110f), Gold, Navy, 44);
            UnityEventTools.AddPersistentListener(resume.onClick, game.Resume);
            var restartCity = ButtonUI(pauseCard, "RestartCityButton", "RESTART CITY", new Vector2(0f, -50f), new Vector2(500f, 100f), ButtonBlue, Color.white, 40);
            UnityEventTools.AddPersistentListener(restartCity.onClick, game.RestartCity);
            var toMenu = ButtonUI(pauseCard, "MenuButton", "MAIN MENU", new Vector2(0f, -170f), new Vector2(500f, 100f), ButtonBlue, Color.white, 40);
            UnityEventTools.AddPersistentListener(toMenu.onClick, game.QuitToMenu);
            var soundPause = ButtonUI(pauseCard, "SoundButton", "SOUND: ON (M)", new Vector2(0f, -290f), new Vector2(500f, 84f), new Color(0.12f, 0.2f, 0.42f), Color.white, 32);
            UnityEventTools.AddPersistentListener(soundPause.onClick, game.ToggleSound);
            game.soundLabels = new[]
            {
                soundMenu.GetComponentInChildren<AyazLocText>(),
                soundPause.GetComponentInChildren<AyazLocText>(),
            };
            pause.gameObject.SetActive(false);
            game.pausePanel = pause.gameObject;

            game.intro = BuildIntro(canvasGo.transform);
            var introButton = ButtonUI(start, "IntroButton", "STORY", new Vector2(385f, -320f), new Vector2(170f, 90f), new Color(0.3f, 0.4f, 0.62f), Color.white, 30);
            UnityEventTools.AddPersistentListener(introButton.onClick, game.ShowIntro);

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

            foreach (var dynamicText in new[] { clock, giftText, warnText, resultText, again.GetComponentInChildren<TextMeshProUGUI>(), cityText, best })
                Object.DestroyImmediate(dynamicText.GetComponent<AyazLocText>());

            game.startPanel = start.gameObject;
            game.hudPanel = hud;
            game.resultPanel = result.gameObject;
            game.clockText = clock;
            game.giftText = giftText;
            game.snowText = snowText;
            game.snowCells = cells;
            game.menuBestText = best;
            game.warnText = warnText;
            game.resultText = resultText;
            game.resultButtonText = again.GetComponentInChildren<TextMeshProUGUI>();
            game.cityText = cityText;
        }

        static AyazIntro BuildIntro(Transform canvas)
        {
            var root = Panel(canvas, "Intro", new Color(0.01f, 0.02f, 0.07f, 1f));
            var intro = root.gameObject.AddComponent<AyazIntro>();
            intro.group = root.gameObject.AddComponent<CanvasGroup>();
            var frame = Card(root, "Frame", new Vector2(0f, 110f), new Vector2(1500f, 620f), new Color(0.1f, 0.14f, 0.3f, 1f));
            var arts = new RectTransform[4];
            for (int i = 0; i < 4; i++)
            {
                var art = new GameObject("Art" + i, typeof(RectTransform)).GetComponent<RectTransform>();
                art.SetParent(frame, false);
                art.sizeDelta = new Vector2(1420f, 540f);
                arts[i] = art;
            }
            Color night = new Color(0.05f, 0.08f, 0.2f);
            IntroSprite(arts[0], "Sky", square, Vector2.zero, new Vector2(1420f, 540f), night);
            for (int i = 0; i < 7; i++)
            {
                var house = IntroSprite(arts[0], "House", square, new Vector2(-600f + i * 200f, -150f), new Vector2(150f, 150f + (i % 3) * 60f), new Color(0.12f, 0.12f, 0.22f));
                IntroSprite(house, "Window", square, new Vector2(-30f, 20f), new Vector2(36f, 36f), new Color(1f, 0.8f, 0.35f));
                IntroSprite(house, "Window2", square, new Vector2(30f, -30f), new Vector2(36f, 36f), new Color(1f, 0.75f, 0.3f));
            }
            IntroSprite(arts[0], "Tree", treeSprite, new Vector2(0f, -60f), new Vector2(260f, 360f), Color.white);
            IntroSprite(arts[1], "Sky", square, Vector2.zero, new Vector2(1420f, 540f), new Color(0.12f, 0.05f, 0.18f));
            IntroSprite(arts[1], "Moon", circle, new Vector2(330f, 120f), new Vector2(260f, 260f), new Color(1f, 0.95f, 0.75f));
            IntroSprite(arts[1], "RatKing", ratKing != null && ratKing[0] != null ? ratKing[0] : snowmanSprite, new Vector2(-150f, -10f), new Vector2(380f, 460f), Color.white);
            for (int i = 0; i < 3; i++)
                IntroSprite(arts[1], "Gift", square, new Vector2(140f + i * 80f, -200f + (i % 2) * 40f), new Vector2(70f, 70f), i == 1 ? new Color(1f, 0.8f, 0.2f) : new Color(0.9f, 0.2f, 0.25f));
            IntroSprite(arts[2], "Sky", square, Vector2.zero, new Vector2(1420f, 540f), new Color(0.06f, 0.12f, 0.28f));
            IntroSprite(arts[2], "Hero", heroIdle.Length > 0 ? heroIdle[0] : square, new Vector2(-250f, -20f), new Vector2(330f, 480f), Color.white);
            var clock = IntroSprite(arts[2], "ClockFace", circle, new Vector2(320f, 20f), new Vector2(320f, 320f), new Color(0.95f, 0.95f, 1f));
            IntroSprite(clock, "HandH", square, new Vector2(0f, 60f), new Vector2(18f, 120f), new Color(0.1f, 0.1f, 0.2f));
            IntroSprite(clock, "HandM", square, new Vector2(-30f, 50f), new Vector2(12f, 130f), new Color(0.8f, 0.1f, 0.1f)).localRotation = Quaternion.Euler(0f, 0f, 12f);
            IntroSprite(arts[3], "Sky", square, Vector2.zero, new Vector2(1420f, 540f), night);
            IntroSprite(arts[3], "Ground", square, new Vector2(0f, -230f), new Vector2(1420f, 80f), new Color(0.9f, 0.95f, 1f));
            IntroSprite(arts[3], "Hero", heroRun.Length > 0 ? heroRun[0] : square, new Vector2(-300f, -50f), new Vector2(260f, 380f), Color.white);
            var shan = IntroSprite(arts[3], "Shanyrak", circle, new Vector2(380f, 0f), new Vector2(340f, 340f), new Color(1f, 0.8f, 0.3f));
            IntroSprite(shan, "Hole", circle, Vector2.zero, new Vector2(240f, 240f), night);
            IntroSprite(shan, "Cross1", square, Vector2.zero, new Vector2(240f, 18f), new Color(1f, 0.8f, 0.3f));
            IntroSprite(shan, "Cross2", square, Vector2.zero, new Vector2(18f, 240f), new Color(1f, 0.8f, 0.3f));

            var body = Text(root, "Body", "", 40, new Vector2(0f, -330f), Color.white);
            body.rectTransform.sizeDelta = new Vector2(1500f, 180f);
            Object.DestroyImmediate(body.GetComponent<AyazLocText>());
            var hint = Text(root, "Next", "CLICK / SPACE - NEXT", 28, new Vector2(0f, -470f), new Color(1f, 0.85f, 0.4f));
            var skip = ButtonUI(root, "SkipButton", "SKIP", Vector2.zero, new Vector2(320f, 80f), new Color(0.3f, 0.4f, 0.62f), Color.white, 32);
            Anchor(skip.transform, new Vector2(1f, 1f), new Vector2(-40f, -40f));
            UnityEventTools.AddPersistentListener(skip.onClick, intro.Skip);

            intro.body = body;
            intro.hint = hint;
            intro.slides = new[]
            {
                new AyazIntro.Slide { text = "DECEMBER 31. ALL OF KAZAKHSTAN IS WAITING FOR NEW YEAR. CHILDREN IN ALMATY, KARAGANDA AND ASTANA ARE WAITING FOR AYAZ ATA.", art = arts[0] },
                new AyazIntro.Slide { text = "BUT EVIL ZHALMAUYZ KEMPIR HATES THE HOLIDAY! SHE STOLE THE GIFTS AND SENT A BURAN TO THE CITIES.", art = arts[1] },
                new AyazIntro.Slide { text = "TWO MINUTES TO MIDNIGHT. AYAZ ATA, ONLY YOU CAN SAVE NEW YEAR!", art = arts[2] },
                new AyazIntro.Slide { text = "COLLECT THE GIFTS, BUILD SNOW BRIDGES AND REACH THE SHANYRAK BEFORE 00:00. ALGA!", art = arts[3] },
            };
            root.gameObject.SetActive(false);
            return intro;
        }

        static RectTransform IntroSprite(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.preserveAspect = sprite != square;
            img.raycastTarget = false;
            return rt;
        }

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

        static void Band(Transform parent, string name, Vector2 anchor, float height, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, anchor.y);
            rt.anchorMax = new Vector2(1f, anchor.y);
            rt.pivot = new Vector2(0.5f, anchor.y);
            rt.sizeDelta = new Vector2(0f, height);
            rt.anchoredPosition = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }

        static Transform Card(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            var img = go.GetComponent<Image>();
            img.sprite = panelSprite;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 0.2f;
            img.color = color;
            img.raycastTarget = false;
            var edge = new GameObject("Edge", typeof(RectTransform), typeof(Image));
            edge.transform.SetParent(go.transform, false);
            var ert = edge.GetComponent<RectTransform>();
            ert.anchorMin = new Vector2(0f, 1f);
            ert.anchorMax = new Vector2(1f, 1f);
            ert.pivot = new Vector2(0.5f, 1f);
            ert.sizeDelta = new Vector2(-48f, 4f);
            ert.anchoredPosition = new Vector2(0f, -6f);
            var eimg = edge.GetComponent<Image>();
            eimg.color = new Color(0.6f, 0.8f, 1f, 0f);
            eimg.raycastTarget = false;
            return go.transform;
        }

        static void Anchor(Transform t, Vector2 anchor, Vector2 pos, Vector2? pivot = null)
        {
            var rt = (RectTransform)t;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? anchor;
            rt.anchoredPosition = pos;
        }

        static Transform Img(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            if (parent is RectTransform prt && prt.pivot.x == 0f && name != "Fill" && !name.StartsWith("Ribbon") && name != "Core")
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            }
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return go.transform;
        }

        static void LeftText(TextMeshProUGUI t, float x, float width)
        {
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(width, 80f);
            rt.anchoredPosition = new Vector2(x, 0f);
            t.alignment = TextAlignmentOptions.Left;
        }

        static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Vector2 pos, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            if (textMaterial != null) { t.font = UIFont(); t.fontSharedMaterial = textMaterial; }
            t.text = text;
            go.AddComponent<AyazLocText>().source = text;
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
            return ButtonUI(parent, name, label, pos, new Vector2(420f, 110f), ButtonBlue, Color.white, 48);
        }

        static Button ButtonUI(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color color, Color textColor, float fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            var img = go.GetComponent<Image>();
            img.sprite = buttonSprite;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 0.2f;
            img.color = color;
            var btn = go.GetComponent<Button>();
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.9f, 0.95f, 1f);
            cb.selectedColor = Color.white;
            cb.pressedColor = new Color(0.75f, 0.75f, 0.8f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            var t = Text(go.transform, "Label", label, fontSize, new Vector2(0f, 4f), textColor);
            t.fontStyle = FontStyles.Bold;
            Stretch(t.rectTransform);
            go.AddComponent<AyazUIButton>();
            return btn;
        }

        static Sprite PixelUISprite(string path, bool panel)
        {
            if (!File.Exists(path))
            {
                const int n = 16;
                var tex = new Texture2D(n, n);
                var px = new Color[n * n];
                Color outline = new Color(0.08f, 0.09f, 0.16f, 1f);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        bool corner = (x == 0 || x == n - 1) && (y == 0 || y == n - 1);
                        bool edge = x == 0 || y == 0 || x == n - 1 || y == n - 1;
                        Color c;
                        if (corner) c = Color.clear;
                        else if (edge) c = outline;
                        else if (panel)
                        {
                            bool inner = x == 1 || x == n - 2 || y == 1 || y == n - 2;
                            bool frost = y == n - 2 || x == 1;
                            c = inner ? (frost ? new Color(0.85f, 0.95f, 1f) : new Color(0.55f, 0.6f, 0.75f)) : new Color(0.82f, 0.82f, 0.82f);
                        }
                        else
                        {
                            if (y <= 2) c = new Color(0.55f, 0.55f, 0.6f);
                            else if (y >= n - 3) c = Color.white;
                            else if (x == 1 || x == n - 2) c = new Color(0.9f, 0.9f, 0.92f);
                            else c = new Color(0.8f, 0.8f, 0.82f);
                            if ((x == 1 || x == n - 2) && (y == 1 || y == n - 2)) c = outline;
                        }
                        px[y * n + x] = c;
                    }
                tex.SetPixels(px);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.spriteBorder = new Vector4(5f, 5f, 5f, 5f);
                var ts = new TextureImporterSettings();
                importer.ReadTextureSettings(ts);
                ts.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(ts);
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static TMP_FontAsset UIFont()
        {
            if (uiFont != null) return uiFont;
            const string path = Root + "/Fonts/PixelifyKZ SDF.asset";
            uiFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (uiFont != null) return uiFont;
            var ttf = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/PixelifyKZ.ttf");
            Font kz = null;
            if (ttf == null) return TMP_Settings.defaultFontAsset;
            uiFont = TMP_FontAsset.CreateFontAsset(ttf, 48, 8, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, false);
            uiFont.name = "PixelifyKZ SDF";
            AssetDatabase.CreateAsset(uiFont, path);
            uiFont.material.name = "PixelifyKZ SDF Material";
            AssetDatabase.AddObjectToAsset(uiFont.material, uiFont);
            foreach (var tex in uiFont.atlasTextures) { tex.name = "PixelifyKZ Atlas"; AssetDatabase.AddObjectToAsset(tex, uiFont); }
            if (kz != null)
            {
                var fallback = TMP_FontAsset.CreateFontAsset(kz, 48, 8, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, false);
                fallback.name = "Handjet SDF";
                string fpath = Root + "/Fonts/Handjet SDF.asset";
                AssetDatabase.CreateAsset(fallback, fpath);
                fallback.material.name = "Handjet SDF Material";
                AssetDatabase.AddObjectToAsset(fallback.material, fallback);
                foreach (var tex in fallback.atlasTextures) { tex.name = "Handjet Atlas"; AssetDatabase.AddObjectToAsset(tex, fallback); }
                uiFont.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { fallback };
            }
            EditorUtility.SetDirty(uiFont);
            AssetDatabase.SaveAssets();
            return uiFont;
        }

        static Material CreateTextMaterial()
        {
            const string path = Root + "/Fonts/PixelText.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null)
                return mat;
            var font = UIFont();
            if (font == null || font.material == null)
                return null;
            mat = new Material(font.material);
            mat.EnableKeyword(ShaderUtilities.Keyword_Outline);
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.2f);
            mat.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.03f, 0.05f, 0.14f, 1f));
            mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0.05f, 0.7f));
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.6f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.6f);
            mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static Material CreateFlashMaterial()
        {
            const string path = ArtDir + "/HitFlash.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null)
                return mat;
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "/Shaders/HitFlash.shadergraph");
            if (shader == null)
                return spriteMaterial;
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static AyazFX BuildFX(Camera cam)
        {
            var fx = new GameObject("FX").AddComponent<AyazFX>();
            fx.particleMaterial = particleMaterial;
            if (textMaterial == null) textMaterial = CreateTextMaterial();
            fx.popupMaterial = textMaterial;
            fx.popupFont = UIFont();

            const string path = Root + "/Settings/AyazPost.asset";
            EnsureFolder(Root + "/Settings");
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
                var bloom = profile.Add<Bloom>(true);
                bloom.threshold.Override(0.95f);
                bloom.intensity.Override(0.45f);
                bloom.scatter.Override(0.6f);
                bloom.highQualityFiltering.Override(false);
                var vignette = profile.Add<Vignette>(true);
                vignette.color.Override(new Color(0.01f, 0.02f, 0.08f));
                vignette.intensity.Override(0.3f);
                vignette.smoothness.Override(0.45f);
                foreach (var c in profile.components)
                {
                    c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                    AssetDatabase.AddObjectToAsset(c, profile);
                }
                EditorUtility.SetDirty(profile);
            }
            var volume = new GameObject("PostFX").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            fx.postVolume = volume;
            fx.postCamera = cam;
            return fx;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static Color CityBulb(int i)
        {
            var c = CityBulbs(currentCity);
            return c[((i % c.Length) + c.Length) % c.Length];
        }

        static Color BulbColor(int i)
        {
            switch (((i % 4) + 4) % 4)
            {
                case 0: return new Color(1f, 0.25f, 0.3f);
                case 1: return new Color(1f, 0.85f, 0.3f);
                case 2: return new Color(0.3f, 1f, 0.45f);
                default: return new Color(0.35f, 0.7f, 1f);
            }
        }

        static void Ground(Transform parent, float fromX, float toX, float topY = 0f, bool icy = false)
        {
            float width = toX - fromX;
            float height = topY + 4f;
            var go = new GameObject("Ground");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector2(fromX + width / 2f, (topY - 4f) / 2f);
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(width, height);
            go.AddComponent<AyazSurface>().icy = icy;

            float left = -width / 2f, right = width / 2f;
            float middle = width - 2f;
            float top = height / 2f - 0.5f;
            Color topColor = icy ? new Color(0.45f, 0.8f, 1f) : Color.white;
            Tiled(go.transform, tileTopLeft, new Vector2(left + 0.5f, top), new Vector2(1f, 1f)).color = topColor;
            Tiled(go.transform, tileTop, new Vector2(0f, top), new Vector2(middle, 1f)).color = topColor;
            Tiled(go.transform, tileTopRight, new Vector2(right - 0.5f, top), new Vector2(1f, 1f)).color = topColor;
            if (icy)
            {
                var sheet = SpriteObjLocal(go.transform, "IceSheet", square, new Vector2(0f, height / 2f - 0.08f), new Vector2(width, 0.16f), new Color(0.75f, 0.95f, 1f, 0.9f), 2);
                sheet.name = "IceSheet";
            }
            Tiled(go.transform, tileLeft, new Vector2(left + 0.5f, -0.5f), new Vector2(1f, height - 1f));
            Tiled(go.transform, tileMiddle, new Vector2(0f, -0.5f), new Vector2(middle, height - 1f));
            Tiled(go.transform, tileRight, new Vector2(right - 0.5f, -0.5f), new Vector2(1f, height - 1f));
        }

        static SpriteRenderer Tiled(Transform parent, Sprite sprite, Vector2 localPos, Vector2 size)
        {
            var go = new GameObject("Tile");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            return sr;
        }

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

        static AyazLevel BuildSquare(float ox)
        {
            var level = LevelRoot("Level4_Square", ox, "NEW YEAR SQUARE", "ZHALMAUYZ KEMPIR STOLE THE HOLIDAY!", 140f);
            var t = level.transform;
            Color ice = new Color(0.6f, 0.8f, 0.95f);

            Ground(t, -14f, -10f, 8f);
            Ground(t, -10f, 2f);
            Ground(t, 2f, 14f, 0f, true);
            Ground(t, 14f, 19f);
            Ground(t, 19f, 29f, 0f, true);
            Ground(t, 29f, 34f);
            Ground(t, 34f, 38f, 8f);
            IcePlatform(t, new Vector2(8f, 3f), new Vector2(3f, 0.5f), ice);
            IcePlatform(t, new Vector2(21f, 3f), new Vector2(3f, 0.5f), ice);

            Decor(t, "BigTree", treeSprite, new Vector2(14f, 0f), 9f);
            var rnd = new System.Random(7);
            Color[] lights = { new Color(1f, 0.3f, 0.3f), new Color(1f, 0.85f, 0.3f), new Color(0.4f, 0.8f, 1f), new Color(0.5f, 1f, 0.5f) };
            for (int i = 0; i < 18; i++)
            {
                float h = 1.2f + (float)rnd.NextDouble() * 6.5f;
                float w = (9f - h) * 0.32f;
                float x = 14f + ((float)rnd.NextDouble() * 2f - 1f) * w;
                SpriteObjLocal(t, "Light", circle, new Vector2(x, h), new Vector2(0.25f, 0.25f), lights[i % lights.Length], 2);
            }

            WorldText(t, new Vector2(-4f, 6f), "NEW YEAR SQUARE: ZHALMAUYZ KEMPIR STOLE THE HOLIDAY!");
            WorldText(t, new Vector2(-4f, 4.5f), "X - SNOWBALL HURTS HER.  JUMP ON HER HEAD.  HIDE BEHIND SNOW BLOCKS!");

            level.goal = Yurt(t, new Vector2(30f, 0f));
            level.gifts = new AyazGift[0];
            level.checkpoints = new AyazCheckpoint[0];
            level.snowmen = new AyazSnowman[0];
            level.boss = Boss(t, new Vector2(18f, 0f));
            level.gameObject.AddComponent<AyazBuran>();
            KillZone(t);

            BuildSky(t, 4f);
            AstanaBackground(t);
            return level;
        }

        static AyazBoss Boss(Transform parent, Vector2 feet)
        {
            var go = new GameObject("Boss_MouseKing");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = feet;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2f, 3.6f);
            col.offset = new Vector2(0f, 1.8f);

            var body = new GameObject("Body");
            body.transform.SetParent(go.transform, false);
            var kingSprite = ratKing != null && ratKing[0] != null ? ratKing[0] : snowmanSprite;
            float k = 4.2f / kingSprite.bounds.size.y;
            body.transform.localScale = new Vector3(k, k, 1f);
            var bodySr = body.AddComponent<SpriteRenderer>();
            bodySr.sprite = kingSprite;
            if (flashMaterial != null) bodySr.sharedMaterial = flashMaterial;
            bodySr.color = Color.white;
            bodySr.sortingOrder = 7;

            var boss = go.AddComponent<AyazBoss>();
            boss.minX = 4f;
            boss.maxX = 26f;
            boss.bodies = new[] { bodySr };
            boss.ballSprite = circle;
            boss.ballMaterial = spriteMaterial;
            return boss;
        }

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
            if (sprite == treeSprite)
            {
                var deco = new GameObject("Ornaments");
                deco.transform.SetParent(parent, false);
                deco.transform.localPosition = feet;
                deco.AddComponent<AyazGarland>().stepTime = 0.4f;
                float hh = height;
                for (int i = 0; i < 9; i++)
                {
                    float ty = hh * (0.22f + 0.07f * i);
                    float spread = hh * 0.28f * (1f - (float)i / 10f);
                    float tx = (i % 2 == 0 ? -1f : 1f) * spread * (0.3f + 0.6f * ((i * 37) % 10) / 10f);
                    SpriteObj(deco.transform, "Bulb", circle, new Vector2(tx, ty), new Vector2(currentCity == "ALMATY" ? 0.24f : 0.16f, currentCity == "ALMATY" ? 0.24f : 0.16f), CityBulb(i), 2);
                }
                SpriteObj(deco.transform, "Star", triangle, new Vector2(0f, hh * 0.98f), new Vector2(0.4f, 0.4f), new Color(1f, 0.85f, 0.3f), 2);
            }
        }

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

        static void WorldText(Transform parent, Vector2 pos, string text)
        {
            if (panelSprite == null) panelSprite = PixelUISprite(ArtDir + "/UI_Panel.png", true);
            if (textMaterial == null) textMaterial = CreateTextMaterial();
            var go = new GameObject("Sign");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var label = new GameObject("Label");
            label.transform.SetParent(go.transform, false);
            var t = label.AddComponent<TextMeshPro>();
            if (textMaterial != null) { t.font = UIFont(); t.fontSharedMaterial = textMaterial; }
            t.text = text;
            label.AddComponent<AyazLocText>().source = text;
            t.fontSize = 3.4f;
            t.fontStyle = FontStyles.Bold;
            t.color = Color.white;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.rectTransform.sizeDelta = new Vector2(9f, 3f);
            t.sortingOrder = 3;
            var plate = new GameObject("Plate");
            plate.transform.SetParent(go.transform, false);
            var sr = plate.AddComponent<SpriteRenderer>();
            sr.sprite = panelSprite;
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = new Vector2(7.6f, 2.4f);
            sr.color = new Color(0.12f, 0.17f, 0.34f, 0.85f);
            if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
            sr.sortingOrder = 2;
            plate.transform.localScale = Vector3.one;
            var sign = go.AddComponent<AyazSign>();
            sign.plate = sr;
            sign.label = t;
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

        static AyazCheckpoint Checkpoint(Transform parent, Vector2 feet)
        {
            var go = new GameObject("Checkpoint_Tree");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = feet;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.6f, 3f);
            col.offset = new Vector2(0f, 1.5f);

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

        static AyazSnowman Snowman(Transform parent, Vector2 feet, float patrol, bool spiky, bool thrower = false)
        {
            var go = new GameObject("Snowman");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = feet;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1f, 1.7f);
            col.offset = new Vector2(0f, 0.85f);

            var visual = new GameObject("Visual").transform;
            visual.SetParent(go.transform, false);

            var body = new GameObject("Body");
            body.transform.SetParent(visual, false);
            float k = 1.8f / snowIdle[0].bounds.size.y;
            body.transform.localScale = new Vector3(k, k, 1f);
            var bodySr = body.AddComponent<SpriteRenderer>();
            bodySr.sprite = snowIdle[0];
            if (flashMaterial != null) bodySr.sharedMaterial = flashMaterial;
            bodySr.color = spiky ? new Color(0.75f, 0.9f, 1.2f) : Color.white;
            bodySr.sortingOrder = 7;


            if (spiky)
            {
                var crown = new GameObject("IceCrown");
                crown.transform.SetParent(visual, false);
                crown.transform.localPosition = new Vector2(0.15f, 1.75f);
                float c = 0.8f / crystalSprite.bounds.size.x;
                crown.transform.localScale = new Vector3(c, c, 1f);
                var crownSr = crown.AddComponent<SpriteRenderer>();
                crownSr.sprite = crystalSprite;
                if (flashMaterial != null) crownSr.sharedMaterial = flashMaterial;
                crownSr.sortingOrder = 8;
            }

            Transform heldBall = null;
            if (thrower)
            {
                heldBall = null;
            }

            foreach (var r in visual.GetComponentsInChildren<SpriteRenderer>())
                if (flashMaterial != null) r.sharedMaterial = flashMaterial;

            var s = go.AddComponent<AyazSnowman>();
            s.visual = visual;
            s.heldBall = heldBall;
            s.patrolDistance = patrol;
            s.spiky = spiky;
            if (spiky) s.speed = 1.2f;
            s.thrower = thrower;
            s.body = bodySr;
            s.walkFrames = snowWalk;
            s.idleFrames = snowIdle;
            s.throwFrames = snowThrow;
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

        static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        static readonly Vector2 Bottom = new Vector2(0.5f, 0f);

        static void LoadArt()
        {
            string w = PacksDir + "/Winter/";

            tileTopLeft = PixelSprite(w + "Tile_TopLeft.png", "Tile_TopLeft", 128f, Center, true);
            tileTop = PixelSprite(w + "Tile_Top.png", "Tile_Top", 128f, Center, true);
            tileTopRight = PixelSprite(w + "Tile_TopRight.png", "Tile_TopRight", 128f, Center, true);
            tileLeft = PixelSprite(w + "Tile_Left.png", "Tile_Left", 128f, Center, true);
            tileMiddle = PixelSprite(w + "Tile_Middle.png", "Tile_Middle", 128f, Center, true);
            tileRight = PixelSprite(w + "Tile_Right.png", "Tile_Right", 128f, Center, true);
            iceBoxSprite = PixelSprite(w + "IceBox.png", "IceBox", 101f, Center);

            snowmanSprite = PixelSprite(w + "SnowMan.png", "SnowMan", 100f, Bottom);
            snowWalk = new[]
            {
                GenSprite("Rat_Walk_0"), GenSprite("Rat_Walk_1"), GenSprite("Rat_Walk_2"), GenSprite("Rat_Walk_3"),
            };
            snowIdle = new[] { GenSprite("Rat_Idle_0"), GenSprite("Rat_Idle_1") };
            snowThrow = new[] { GenSprite("Rat_Throw_0"), GenSprite("Rat_Throw_1"), GenSprite("Rat_Throw_2") };
            ratKing = new[] { GenSprite("RatKing_0"), GenSprite("RatKing_1") };
            foreach (var city in new[] { "Almaty", "Karaganda", "Astana", "Square" })
                houses[city] = new[] { GenSprite("House_" + city + "_0"), GenSprite("House_" + city + "_1"), GenSprite("House_" + city + "_2") };
            if (snowWalk[0] == null) snowWalk = new[]
            {
                SnowFrame("Snowman_Walk_0", 0, 1, 30f, -30f),
                SnowFrame("Snowman_Walk_1", -1, 0, 10f, -10f),
                SnowFrame("Snowman_Walk_2", 0, -1, -30f, 30f),
                SnowFrame("Snowman_Walk_3", -1, 0, -10f, 10f),
            };
            if (snowIdle[0] == null) snowIdle = new[]
            {
                SnowFrame("Snowman_Idle_0", 0, 0, 20f, -20f),
                SnowFrame("Snowman_Idle_1", -1, 0, 15f, -15f),
            };
            if (snowThrow[0] == null) snowThrow = new[]
            {
                SnowFrame("Snowman_Throw_0", 0, -2, 140f, -40f),
                SnowFrame("Snowman_Throw_1", -1, 2, -15f, -50f),
                SnowFrame("Snowman_Throw_2", 0, 1, 15f, -25f),
            };
            treeSprite = PixelSprite(w + "Tree_2.png", "Tree", 100f, Bottom);
            crystalSprite = PixelSprite(w + "Crystal.png", "Crystal", 100f, Bottom);
            signSprite = PixelSprite(w + "Sign_2.png", "Sign", 100f, Bottom);

            string h = PacksDir + "/Nutcracker/";
            var heroPivot = new Vector2(0.5f, 1f / 34f);
            heroIdle = new Sprite[8];
            for (int i = 0; i < heroIdle.Length; i++)
                heroIdle[i] = PixelSprite(h + "idle_" + (i + 1).ToString("00") + ".png", "Hero_idle_" + i, PixelPPU, heroPivot);
            heroRun = new Sprite[11];
            for (int i = 0; i < heroRun.Length; i++)
                heroRun[i] = PixelSprite(h + "run_" + (i + 1).ToString("00") + ".png", "Hero_run_" + i, PixelPPU, heroPivot);
            heroJumpUp = PixelSprite(h + "jump_01.png", "Hero_jump_0", PixelPPU, heroPivot);
            heroJumpFall = PixelSprite(h + "jump_02.png", "Hero_jump_1", PixelPPU, heroPivot);
        }

        const string PixelDir = ArtDir + "/Pixel";

        const float PixelPPU = 18f;
        static readonly Color32 OutlineColor = new Color32(22, 26, 48, 255);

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

                dst[y * w + x] = new Color32(Quant(r / a), Quant(g / a), Quant(b / a), 255);
            }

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

        static Sprite SnowFrame(string name, int bob, int lean, float armBack, float armFront)
        {
            string path = PixelDir + "/" + name + ".png";
            const int W = 40, H = 48;
            var px = new Color32[W * H];
            Color32 snow = new Color32(240, 246, 255, 255);
            Color32 light = new Color32(255, 255, 255, 255);
            Color32 shade = new Color32(176, 200, 236, 255);
            Color32 coal = new Color32(30, 32, 48, 255);
            Color32 carrot = new Color32(255, 138, 40, 255);
            Color32 scarf = new Color32(220, 45, 60, 255);
            Color32 scarfDark = new Color32(150, 25, 40, 255);
            Color32 stick = new Color32(110, 70, 40, 255);

            void Set(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < W && y < H) px[y * W + x] = c; }
            void Ball(float cx, float cy, float r)
            {
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                        if (dx * dx + dy * dy > r * r) continue;
                        float d = (dx - dy) / r;
                        Set(x, y, d < -0.75f ? light : d > 0.45f || dy < -r * 0.7f ? shade : snow);
                    }
            }
            void Line(float x0, float y0, float ang, float len, Color32 c)
            {
                float rad = ang * Mathf.Deg2Rad;
                for (float t = 0f; t <= len; t += 0.5f)
                    Set(Mathf.RoundToInt(x0 + Mathf.Cos(rad) * t), Mathf.RoundToInt(y0 + Mathf.Sin(rad) * t), c);
                float ex = x0 + Mathf.Cos(rad) * len, ey = y0 + Mathf.Sin(rad) * len;
                for (float t = 0f; t <= 2.5f; t += 0.5f)
                {
                    Set(Mathf.RoundToInt(ex + Mathf.Cos(rad + 0.7f) * t), Mathf.RoundToInt(ey + Mathf.Sin(rad + 0.7f) * t), c);
                    Set(Mathf.RoundToInt(ex + Mathf.Cos(rad - 0.7f) * t), Mathf.RoundToInt(ey + Mathf.Sin(rad - 0.7f) * t), c);
                }
            }

            float midX = 20f + lean * 0.5f, midY = 25f + bob;
            float headX = 20f + lean, headY = 36f + bob;
            Line(midX - 5f, midY + 2f, 180f - armBack * 0.5f + 20f, 9f, stick);
            Ball(20f, 10.5f, 10f);
            Ball(midX, midY, 7.5f);
            Ball(headX, headY, 6f);
            Line(midX + 5f, midY + 2f, armFront + 20f, 9f, stick);
            if (armBack > 90f) Line(midX - 3f, midY + 4f, armBack, 10f, stick);
            for (int x = -6; x <= 6; x++)
            {
                Set(Mathf.RoundToInt(headX) + x, Mathf.RoundToInt(headY - 5.5f), scarf);
                Set(Mathf.RoundToInt(headX) + x, Mathf.RoundToInt(headY - 6.5f), scarfDark);
            }
            for (int y = 0; y < 5; y++) Set(Mathf.RoundToInt(headX) - 4 + (y % 2), Mathf.RoundToInt(headY - 7.5f) - y, y % 2 == 0 ? scarf : scarfDark);
            int hx = Mathf.RoundToInt(headX), hy = Mathf.RoundToInt(headY);
            Set(hx + 1, hy + 1, coal); Set(hx + 4, hy + 1, coal);
            Set(hx, hy + 3, coal); Set(hx + 1, hy + 2, coal);
            Set(hx + 5, hy + 3, coal); Set(hx + 4, hy + 2, coal);
            for (int i = 0; i < 4; i++) Set(hx + 3 + i, hy - 1, carrot);
            Set(hx + 3, hy, carrot);
            Set(hx + 1, hy - 3, coal); Set(hx + 2, hy - 4, coal); Set(hx + 3, hy - 4, coal); Set(hx + 4, hy - 3, coal);
            int mx = Mathf.RoundToInt(midX), my = Mathf.RoundToInt(midY);
            Set(mx + 1, my + 3, coal); Set(mx + 1, my, coal); Set(mx + 1, my - 3, coal);

            var outline = (Color32)OutlineColor;
            var copy = (Color32[])px.Clone();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (copy[y * W + x].a > 0) continue;
                    bool edge = false;
                    for (int oy = -1; oy <= 1 && !edge; oy++)
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int nx = x + ox, ny = y + oy;
                            if ((ox == 0 || oy == 0) && nx >= 0 && ny >= 0 && nx < W && ny < H && copy[ny * W + nx].a > 0) { edge = true; break; }
                        }
                    if (edge) px[y * W + x] = outline;
                }

            EnsureFolder(PixelDir);
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 24f;
            importer.spritePivot = Bottom;
            var ts = new TextureImporterSettings();
            importer.ReadTextureSettings(ts);
            ts.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            importer.SetTextureSettings(ts);
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Sprite GenSprite(string name)
        {
            string path = PixelDir + "/Gen/" + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return null;
            if (importer.textureType != TextureImporterType.Sprite || importer.filterMode != FilterMode.Point)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 24f;
                var ts = new TextureImporterSettings();
                importer.ReadTextureSettings(ts);
                ts.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                importer.SetTextureSettings(ts);
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static byte Quant(float v)
        {
            const int levels = 8;
            int q = Mathf.RoundToInt(Mathf.Clamp(v, 0f, 255f) / 255f * (levels - 1));
            return (byte)(q * 255 / (levels - 1));
        }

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
            a.windUp = a.tick;
            a.win = Clip("Win.wav", true);
            a.lose = Clip("Lose.ogg");
        }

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

        static AyazLevel LevelRoot(string name, float ox, string title, string subtitle, float time)
        {
            var go = new GameObject(name);
            go.transform.position = new Vector3(ox, 0f, 0f);
            var level = go.AddComponent<AyazLevel>();
            level.title = title;
            level.subtitle = subtitle;
            level.timeLimit = time;
            currentCity = title;
            level.sky = CityTop(title);
            var start = new GameObject("PlayerStart");
            start.transform.SetParent(go.transform, false);
            start.transform.localPosition = new Vector3(-6f, 1f, 0f);
            level.playerStart = start.transform;

            layerAnchor = new Vector2(ox - 3f, 2.5f);
            CityGate(go.transform, -9.5f, title);
            return level;
        }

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

        static void Hint(Transform parent, Vector2 textPos, string text, float signX, float signY = 0f)
        {
            WorldText(parent, textPos, text);
            Decor(parent, "Sign", signSprite, new Vector2(signX, signY), 1f);
        }

        static AyazLevel BuildAlmaty(float ox)
        {
            var level = LevelRoot("Level1_Almaty", ox, "ALMATY", "LEARN THE SNOW UNDER ALATAU", 120f);
            var t = level.transform;
            Color ice = new Color(0.6f, 0.8f, 0.95f);

            Ground(t, -10f, 14f);
            Ground(t, 17f, 31f);
            Ground(t, 31f, 38f, 0f, true);
            Ground(t, 38f, 44f, 5.5f);
            Ground(t, 44f, 58f);
            Ground(t, 66f, 86f);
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
                Gift(t, new Vector2(24f, 3.5f), false),
                Gift(t, new Vector2(41f, 6.3f), false),
                Gift(t, new Vector2(72f, 3.5f), false),
                Gift(t, new Vector2(15.5f, 2.5f), true),
                Gift(t, new Vector2(62f, 2.5f), true),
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

        static AyazLevel BuildKaraganda(float ox)
        {
            var level = LevelRoot("Level2_Karaganda", ox, "KARAGANDA", "CITY OF MINERS", 150f);
            var t = level.transform;
            Color ice = new Color(0.6f, 0.8f, 0.95f);

            Ground(t, -10f, 10f);
            Ground(t, 14f, 20f);
            Ground(t, 20f, 26f, 0f, true);
            Ground(t, 34f, 44f);
            Ground(t, 44f, 48f, 5f);
            Ground(t, 48f, 52f, 2f);
            Ground(t, 52f, 60f, 2f, true);
            Ground(t, 64f, 71f, 0f, true);
            Ground(t, 71f, 80f);
            Ground(t, 88f, 96f);
            Ground(t, 96f, 99f, 4.5f);
            Ground(t, 99f, 105f, 0f, true);
            Ground(t, 105f, 114f);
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
                Gift(t, new Vector2(54f, 3f), false),
                Gift(t, new Vector2(92f, 0.8f), false),
                Gift(t, new Vector2(104f, 0.8f), false),
                Gift(t, new Vector2(30f, 3.5f), true),
                Gift(t, new Vector2(72f, 5.5f), true),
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

        static AyazLevel BuildAstana(float ox)
        {
            var level = LevelRoot("Level3_Astana", ox, "ASTANA", "THE CAPITAL. MINUS 40 AND ONE LAST SHANYRAK", 170f);
            var t = level.transform;
            Color ice = new Color(0.6f, 0.8f, 0.95f);

            Ground(t, -10f, 12f);
            Ground(t, 16f, 22f);
            Ground(t, 22f, 30f, 0f, true);
            Ground(t, 42f, 50f);
            Ground(t, 50f, 53f, 5.5f);
            Ground(t, 53f, 57f, 3f);
            Ground(t, 57f, 64f, 3f, true);
            Ground(t, 72f, 80f);
            Ground(t, 80f, 90f, 0f, true);
            Ground(t, 90f, 96f);
            Ground(t, 100f, 109f, 0f, true);
            Ground(t, 109f, 118f);
            IcePlatform(t, new Vector2(19f, 2.5f), new Vector2(3f, 0.5f), ice);
            IcePlatform(t, new Vector2(24f, 4f), new Vector2(3f, 0.5f), ice);
            IcePlatform(t, new Vector2(36f, -0.25f), new Vector2(4f, 0.5f), ice);
            IcePlatform(t, new Vector2(84f, 2.5f), new Vector2(4f, 0.5f), ice);

            WorldText(t, new Vector2(-5f, 4.5f), "ASTANA - THE CAPITAL. MINUS 40 TONIGHT!");
            WorldText(t, new Vector2(36f, 4f), "FROZEN ISHIM - DON'T SLIDE OFF THE ICE");
            WorldText(t, new Vector2(68f, 6.5f), "LAST BRIDGE BEFORE THE SQUARE");
            WorldText(t, new Vector2(109f, 5.5f), "BAITEREK IS WATCHING - THE LAST SHANYRAK!");

            level.goal = Yurt(t, new Vector2(115f, 0f));
            level.gifts = new[]
            {
                Gift(t, new Vector2(2f, 0.8f), false),
                Gift(t, new Vector2(24f, 5f), false),
                Gift(t, new Vector2(58f, 4f), false),
                Gift(t, new Vector2(84f, 3.5f), false),
                Gift(t, new Vector2(36f, 2.5f), true),
                Gift(t, new Vector2(92f, 5.5f), true),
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

        static readonly Color SkyColor = new Color(0.03f, 0.05f, 0.14f);
        static string currentCity = "";

        static Color CityTop(string city)
        {
            switch (city)
            {
                case "ALMATY": return new Color(0.09f, 0.07f, 0.24f);
                case "KARAGANDA": return new Color(0.07f, 0.07f, 0.11f);
                case "ASTANA": return new Color(0.02f, 0.05f, 0.16f);
                default: return new Color(0.09f, 0.03f, 0.17f);
            }
        }

        static Color CityBottom(string city)
        {
            switch (city)
            {
                case "ALMATY": return new Color(0.55f, 0.28f, 0.5f);
                case "KARAGANDA": return new Color(0.55f, 0.32f, 0.16f);
                case "ASTANA": return new Color(0.06f, 0.32f, 0.42f);
                default: return new Color(0.45f, 0.14f, 0.35f);
            }
        }

        static Color[] CityBulbs(string city)
        {
            switch (city)
            {
                case "ALMATY": return new[] { new Color(1f, 0.2f, 0.25f), new Color(0.95f, 0.15f, 0.2f), new Color(1f, 0.85f, 0.3f) };
                case "KARAGANDA": return new[] { new Color(1f, 0.6f, 0.2f), new Color(1f, 0.85f, 0.35f), new Color(1f, 0.3f, 0.2f) };
                case "ASTANA": return new[] { new Color(0.4f, 0.8f, 1f), new Color(1f, 1f, 1f), new Color(0.5f, 0.6f, 1f) };
                default: return new[] { new Color(1f, 0.25f, 0.3f), new Color(1f, 0.85f, 0.3f), new Color(0.3f, 1f, 0.45f), new Color(0.35f, 0.7f, 1f) };
            }
        }

        static Sprite GradientSprite(string city)
        {
            string path = ArtDir + "/Sky_" + city + ".png";
            if (!File.Exists(path))
            {
                var tex = new Texture2D(1, 64);
                for (int y = 0; y < 64; y++)
                    tex.SetPixel(0, y, Color.Lerp(CityBottom(city), CityTop(city), Mathf.Pow(y / 63f, 0.7f)));
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = 64f;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static void CityGate(Transform parent, float x, string title)
        {
            if (textMaterial == null) textMaterial = CreateTextMaterial();
            var gate = new GameObject("CityGate").transform;
            gate.SetParent(parent, false);
            gate.localPosition = new Vector3(x, 0f, 0f);
            Color post = new Color(0.35f, 0.22f, 0.15f);
            SpriteObj(gate, "PostL", square, new Vector2(-2.6f, 2.2f), new Vector2(0.3f, 4.4f), post, 1);
            SpriteObj(gate, "PostR", square, new Vector2(2.6f, 2.2f), new Vector2(0.3f, 4.4f), post, 1);
            SpriteObj(gate, "Board", square, new Vector2(0f, 4.5f), new Vector2(5.8f, 1.3f), new Color(0.6f, 0.12f, 0.16f), 1);
            SpriteObj(gate, "BoardEdge", square, new Vector2(0f, 4.5f), new Vector2(5.5f, 1.05f), new Color(0.75f, 0.18f, 0.2f), 1);
            SpriteObj(gate, "Snow", square, new Vector2(0f, 5.2f), new Vector2(6f, 0.2f), Color.white, 2);
            gate.gameObject.AddComponent<AyazGarland>();
            var cols = CityBulbs(title);
            for (int i = 0; i < 13; i++)
                SpriteObj(gate, "Bulb", circle, new Vector2(-2.7f + i * 0.45f, 3.75f - Mathf.Sin(i / 12f * Mathf.PI) * 0.15f), new Vector2(0.16f, 0.16f), cols[i % cols.Length], 3);
            var label = new GameObject("Name");
            label.transform.SetParent(gate, false);
            label.transform.localPosition = new Vector3(0f, 4.5f, 0f);
            var t = label.AddComponent<TextMeshPro>();
            if (textMaterial != null) { t.font = UIFont(); t.fontSharedMaterial = textMaterial; }
            t.text = title;
            label.AddComponent<AyazLocText>().source = title;
            t.fontSize = 5f;
            t.fontStyle = FontStyles.Bold;
            t.color = new Color(1f, 0.9f, 0.55f);
            t.alignment = TextAlignmentOptions.Center;
            t.rectTransform.sizeDelta = new Vector2(5.4f, 1.2f);
            t.enableAutoSizing = true;
            t.fontSizeMin = 2f;
            t.fontSizeMax = 5f;
            t.sortingOrder = 4;
        }
        static readonly Color Warm = new Color(1f, 0.75f, 0.35f);

        static void BuildSky(Transform level, float moonX)
        {
            var rnd = new System.Random(2026);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var gradient = Layer(level, "SkyGradient", 1f, 1f);
            SpriteObj(gradient, "Sky", GradientSprite(currentCity), new Vector2(3f, 1f), new Vector2(80f * 64f, 18f), Color.white, -60);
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

            var tower = Layer(level, "KokTobe", 0.55f, 0.8f);
            tower.localScale = new Vector3(1.4f, 1.4f, 1f);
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

        static void KaragandaBackground(Transform level)
        {
            var rnd = new System.Random(1934);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

            var hillSprite = CreateMountainSprite(ArtDir + "/Hills_Steppe.png", 5,
                new Color(0.1f, 0.12f, 0.24f), new Color(0.6f, 0.66f, 0.82f), 0.4f);
            var far = Layer(level, "Steppe", 0.85f, 0.9f);
            for (float x = -24f; x <= 40f; x += 16f)
                SpriteObj(far, "Hills", hillSprite, new Vector2(x, 0.6f), Vector2.one, Color.white, -40);

            var heaps = Layer(level, "Terrikons", 0.6f, 0.8f);
            Color rock = new Color(0.1f, 0.09f, 0.14f);
            Color cap = new Color(0.78f, 0.82f, 0.95f);
            for (float x = -16f; x <= 70f; x += R(8f, 12f))
            {
                float w = R(6f, 9f), h = R(3f, 5f);
                SpriteObj(heaps, "Terrikon", triangle, new Vector2(x, 0f), new Vector2(w, h), rock, -36);
                SpriteObj(heaps, "Snow", triangle, new Vector2(x, h * 0.72f), new Vector2(w * 0.28f, h * 0.28f), cap, -35);
            }

            var frames = Layer(level, "Headframes", 0.45f, 0.7f);
            frames.localScale = new Vector3(1.3f, 1.3f, 1f);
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

            SpriteObj(layer, "Wheel", circle, new Vector2(x, 6.7f), new Vector2(1.3f, 1.3f), steel, -33);
            SpriteObj(layer, "WheelHole", circle, new Vector2(x, 6.7f), new Vector2(0.95f, 0.95f), SkyColor, -32);
            SpriteObj(layer, "Hub", circle, new Vector2(x, 6.7f), new Vector2(0.2f, 0.2f), steel, -31);

            Color red = new Color(0.95f, 0.2f, 0.2f);
            SpriteObj(layer, "Star", square, new Vector2(x, 7.7f), new Vector2(0.4f, 0.4f), red, -31);
            var s2 = SpriteObj(layer, "Star", square, new Vector2(x, 7.7f), new Vector2(0.4f, 0.4f), red, -31);
            s2.localRotation = Quaternion.Euler(0f, 0f, 45f);

            Building(layer, x + 1.8f, 3f, 1.6f, steel, -32, new System.Random((int)(x * 10f) + 7));
        }

        static void AstanaBackground(Transform level)
        {
            var rnd = new System.Random(1997);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

            var far = Layer(level, "Skyline", 0.8f, 0.9f);
            Color farColor = new Color(0.08f, 0.1f, 0.24f);
            for (float x = -20f; x <= 40f; x += R(1.2f, 2.2f))
                SpriteObj(far, "Tower", square, new Vector2(x, 0f), new Vector2(R(0.8f, 1.6f), R(4f, 9f)), farColor, -40);

            var aurora = Layer(level, "Aurora", 0.9f, 0.95f);
            aurora.gameObject.AddComponent<AyazGarland>().aurora = true;
            for (int i = 0; i < 5; i++)
            {
                Color ac = i % 2 == 0 ? new Color(0.3f, 1f, 0.6f, 0.13f) : new Color(0.6f, 0.4f, 1f, 0.1f);
                var w = SpriteObj(aurora, "Aurora", circle, new Vector2(-12f + i * 10f, 6.5f + (i % 3) * 0.6f), new Vector2(16f, 2.2f), ac, -44);
                w.localRotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? 6f : -5f);
            }

            var landmarks = Layer(level, "Landmarks", 0.55f, 0.8f);
            landmarks.localScale = new Vector3(1.4f, 1.4f, 1f);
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

            SpriteObj(layer, "Trunk", square, new Vector2(x, 2.8f), new Vector2(0.22f, 5.6f), white, -33);
            var a = SpriteObj(layer, "Rib", square, new Vector2(x - 0.3f, 2.8f), new Vector2(0.1f, 5.6f), white, -33);
            a.localRotation = Quaternion.Euler(0f, 0f, -4f);
            var b = SpriteObj(layer, "Rib", square, new Vector2(x + 0.3f, 2.8f), new Vector2(0.1f, 5.6f), white, -33);
            b.localRotation = Quaternion.Euler(0f, 0f, 4f);

            var c = SpriteObj(layer, "Branch", square, new Vector2(x - 0.55f, 6.1f), new Vector2(0.12f, 1.6f), white, -33);
            c.localRotation = Quaternion.Euler(0f, 0f, 30f);
            var d = SpriteObj(layer, "Branch", square, new Vector2(x + 0.55f, 6.1f), new Vector2(0.12f, 1.6f), white, -33);
            d.localRotation = Quaternion.Euler(0f, 0f, -30f);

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

        static void City(Transform layer, float fromX, float toX, float minH, float maxH, int seed)
        {
            if (layer.GetComponent<AyazGarland>() == null) layer.gameObject.AddComponent<AyazGarland>();
            var rnd = new System.Random(seed);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            Color wall = new Color(0.05f, 0.06f, 0.15f);
            for (float x = fromX; x <= toX; x += R(1.8f, 3.2f))
                Building(layer, x, R(1.4f, 2.6f), R(minH, maxH), wall, -30, rnd);
        }

        static string CityKey()
        {
            switch (currentCity)
            {
                case "ALMATY": return "Almaty";
                case "KARAGANDA": return "Karaganda";
                case "ASTANA": return "Astana";
                default: return "Square";
            }
        }

        static void Building(Transform layer, float x, float w, float h, Color wall, int order, System.Random rnd)
        {
            if (houses.TryGetValue(CityKey(), out var set) && set[0] != null)
            {
                var spr = set[rnd.Next(set.Length)];
                float sc = w / spr.bounds.size.x;
                var tr = SpriteObj(layer, "House", spr, new Vector2(x, -0.6f), new Vector2(sc, sc), new Color(0.78f, 0.8f, 0.9f), order);
                float top = spr.bounds.size.y * sc - 0.6f;
                if (rnd.NextDouble() < 0.5)
                    for (float bx = -w / 2f + 0.15f; bx < w / 2f; bx += 0.32f)
                        SpriteObj(layer, "Bulb", circle, new Vector2(x + bx, top - 0.15f - Mathf.Sin((bx + w / 2f) / w * Mathf.PI) * 0.18f), new Vector2(0.13f, 0.13f), CityBulb(Mathf.RoundToInt(bx * 3f + x)), order + 1);
                return;
            }
            SpriteObj(layer, "House", square, new Vector2(x, h / 2f - 0.5f), new Vector2(w, h + 1f), wall, order);
            if (rnd.NextDouble() < 0.45)
                for (float bx = -w / 2f + 0.15f; bx < w / 2f; bx += 0.32f)
                    SpriteObj(layer, "Bulb", circle, new Vector2(x + bx, h + 0.05f - Mathf.Sin((bx + w / 2f) / w * Mathf.PI) * 0.18f), new Vector2(0.13f, 0.13f), CityBulb(Mathf.RoundToInt(bx * 3f + x)), order + 1);
            for (float wy = 0.4f; wy < h - 0.3f; wy += 0.55f)
                for (float wx = -w / 2f + 0.35f; wx < w / 2f - 0.2f; wx += 0.5f)
                    if (rnd.NextDouble() < 0.3)
                        SpriteObj(layer, "Window", square, new Vector2(x + wx, wy), new Vector2(0.2f, 0.25f), Warm, order + 1);
        }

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

        static void BuildSnowfall(Transform cam)
        {
            var go = new GameObject("Snowfall");
            go.transform.SetParent(cam, false);
            go.transform.localPosition = new Vector3(2f, 7.5f, 10f);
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
                    bool snowy = top > h * 0.6f;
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

        static Material FindUnlitSpriteMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
            if (mat != null)
                return mat;

            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null)
                return null;

            const string path = ArtDir + "/SpriteUnlit.mat";
            mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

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
