using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace Adventurer2D.Editor
{
    public static class ProjectBuilder
    {
        private const string ForestRoot = "Assets/2D Pixel Art Platformer Biome - American Forest/";
        private const string SpumRoot = "Assets/SPUM/Resources/Addons/BasicPack/2_Prefab/";

        private static void LoadAndRegisterFonts()
        {
            CartoonTextStyle.BodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/BoldPixels/Assets/font/BoldPixels SDF.asset");

            string thaleahAssetPath = "Assets/Art/Fonts/ThaleahFat SDF.asset";
            var thaleahSdf = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(thaleahAssetPath);
            if (thaleahSdf == null || thaleahSdf.atlasTexture == null || thaleahSdf.material == null)
            {
                if (thaleahSdf != null) AssetDatabase.DeleteAsset(thaleahAssetPath);
                var ttf = AssetDatabase.LoadAssetAtPath<Font>("Assets/Thaleah_PixelFont/Materials/ThaleahFat_TTF.ttf");
                if (ttf != null)
                {
                    Directory.CreateDirectory("Assets/Art/Fonts");
                    thaleahSdf = TMP_FontAsset.CreateFontAsset(ttf);
                    thaleahSdf.name = "ThaleahFat SDF";
                    AssetDatabase.CreateAsset(thaleahSdf, thaleahAssetPath);
                    if (thaleahSdf.atlasTexture != null)
                    {
                        thaleahSdf.atlasTexture.name = "ThaleahFat Atlas";
                        AssetDatabase.AddObjectToAsset(thaleahSdf.atlasTexture, thaleahSdf);
                    }
                    if (thaleahSdf.material != null)
                    {
                        thaleahSdf.material.name = "ThaleahFat Material";
                        AssetDatabase.AddObjectToAsset(thaleahSdf.material, thaleahSdf);
                    }
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();
                }
            }
            CartoonTextStyle.HeadingFont = thaleahSdf != null ? thaleahSdf : CartoonTextStyle.BodyFont;
        }

        [MenuItem("2d-Adventurer/Build All")]
        public static void BuildAll()
        {
            AssetGenerator.GenerateAllAssets();
            LoadAndRegisterFonts();
            EnsureTagsAndLayers();

            var prefabs = CreatePrefabs();
            BuildMainMenuScene();
            BuildGameScene(prefabs);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Game.unity", true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            PlantScatter.ScatterPlants();
            Debug.Log("[2d-Adventurer] BuildAll completed with SPUM + American Forest.");
        }

        [MenuItem("2d-Adventurer/Build Windows")]
        public static void BuildWindows()
        {
            Directory.CreateDirectory("Builds/Final");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Game.unity" },
                locationPathName = "Builds/Final/2d-Adventurer.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[2d-Adventurer] Windows Build Result: {report.summary.result}, Errors: {report.summary.totalErrors}");
        }

        private static void EnsureTagsAndLayers()
        {
            SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty tagsProp = tagManager.FindProperty("tags");
            bool hasEnemy = false;
            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                if (tagsProp.GetArrayElementAtIndex(i).stringValue == "Enemy") { hasEnemy = true; break; }
            }
            if (!hasEnemy)
            {
                tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
                tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = "Enemy";
            }

            SerializedProperty layersProp = tagManager.FindProperty("layers");
            if (string.IsNullOrEmpty(layersProp.GetArrayElementAtIndex(6).stringValue))
            {
                layersProp.GetArrayElementAtIndex(6).stringValue = "Ground";
            }
            tagManager.ApplyModifiedProperties();
        }

        private class PrefabSet
        {
            public GameObject player, projectile, coin, heart, flag, walker, jumper, flyer, dummy, boss, movingPlat, fallingPlat, spike, pinkTurret;
        }

        private static AudioClip LoadClip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path);

        private static GameObject FindFirstSpumPrefab(string folder)
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { SpumRoot + folder });
            if (guids.Length > 0)
            {
                return AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }
            return null;
        }

        private static Sprite LoadTileSprite(string tileAssetName)
        {
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(ForestRoot + "Tilemap/" + tileAssetName + ".asset");
            return tile != null ? tile.sprite : null;
        }

        private static TileBase LoadTile(string tileAssetName)
        {
            return AssetDatabase.LoadAssetAtPath<TileBase>(ForestRoot + "Tilemap/" + tileAssetName + ".asset");
        }

        private static PrefabSet CreatePrefabs()
        {
            Directory.CreateDirectory("Assets/Prefabs");
            var p = new PrefabSet();

            Sprite orbSprite = LoadTileSprite("TilePlant1") ?? LoadTileSprite("TileGround1");
            Sprite platformSprite = LoadTileSprite("TileGround2") ?? LoadTileSprite("TileGround1");
            Sprite spikeSprite = LoadTileSprite("TileSpikes") ?? LoadTileSprite("TileGround1");
            Sprite fenceSprite = LoadTileSprite("TileFence1") ?? LoadTileSprite("TileGround1");

            // Projectile
            var projGo = new GameObject("Projectile");
            var projSr = projGo.AddComponent<SpriteRenderer>();
            projSr.sprite = orbSprite;
            projSr.sortingOrder = 10;
            projGo.transform.localScale = Vector3.one * 0.45f;
            projGo.AddComponent<Rigidbody2D>().gravityScale = 0f;
            var pCol = projGo.AddComponent<CircleCollider2D>();
            pCol.isTrigger = true;
            pCol.radius = 0.2f;
            projGo.AddComponent<Projectile>();
            var projLight = projGo.AddComponent<Light2D>();
            projLight.lightType = Light2D.LightType.Point;
            projLight.intensity = 0.85f;
            projLight.pointLightOuterRadius = 2.8f;
            projLight.color = new Color(1f, 0.65f, 0.25f);
            p.projectile = PrefabUtility.SaveAsPrefabAsset(projGo, "Assets/Prefabs/Projectile.prefab");
            Object.DestroyImmediate(projGo);

            // Player (SPUM Human)
            var playerGo = new GameObject("Player");
            playerGo.tag = "Player";
            AttachSpumVisual(playerGo, "Human", 1.25f, new Vector3(0f, -0.58f, 0f));
            var prb = playerGo.AddComponent<Rigidbody2D>();
            prb.freezeRotation = true;
            prb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var pbox = playerGo.AddComponent<BoxCollider2D>();
            pbox.size = new Vector2(0.75f, 1.15f);
            var pc = playerGo.AddComponent<PlayerController>();
            pc.projectilePrefab = p.projectile;
            pc.groundLayer = 1 << 6;
            p.player = PrefabUtility.SaveAsPrefabAsset(playerGo, "Assets/Prefabs/Player.prefab");
            Object.DestroyImmediate(playerGo);

            // Coin (saved PNG gold coin sprite)
            var coinGo = new GameObject("Coin");
            var coinSr = coinGo.AddComponent<SpriteRenderer>();
            coinSr.sprite = SaveAndLoadGeneratedSprite("Assets/Art/Generated/gold_coin.png", CreateGoldCoinTexture());
            coinSr.sortingOrder = 10;
            coinGo.transform.localScale = Vector3.one * 0.8f;
            var cCol = coinGo.AddComponent<CircleCollider2D>();
            cCol.isTrigger = true;
            cCol.radius = 0.45f;
            coinGo.AddComponent<Coin>();
            p.coin = PrefabUtility.SaveAsPrefabAsset(coinGo, "Assets/Prefabs/Coin.prefab");
            Object.DestroyImmediate(coinGo);

            // HealthPickup (saved PNG heart sprite)
            var heartGo = new GameObject("HealthPickup");
            var heartSr = heartGo.AddComponent<SpriteRenderer>();
            heartSr.sprite = SaveAndLoadGeneratedSprite("Assets/Art/Generated/heart_pickup.png", CreateHeartTexture());
            heartSr.sortingOrder = 10;
            heartGo.transform.localScale = Vector3.one * 0.8f;
            var hCol = heartGo.AddComponent<CircleCollider2D>();
            hCol.isTrigger = true;
            hCol.radius = 0.45f;
            heartGo.AddComponent<HealthPickup>();
            p.heart = PrefabUtility.SaveAsPrefabAsset(heartGo, "Assets/Prefabs/HealthPickup.prefab");
            Object.DestroyImmediate(heartGo);

            // CheckpointFlag
            var flagGo = new GameObject("CheckpointFlag");
            var flagSr = flagGo.AddComponent<SpriteRenderer>();
            flagSr.sprite = fenceSprite;
            flagSr.sortingOrder = 4;
            flagGo.AddComponent<BoxCollider2D>().isTrigger = true;
            flagGo.AddComponent<CheckpointFlag>();
            p.flag = PrefabUtility.SaveAsPrefabAsset(flagGo, "Assets/Prefabs/CheckpointFlag.prefab");
            Object.DestroyImmediate(flagGo);

            // Enemies (SPUM Devil, Skelton, Elf)
            p.walker = CreateSpumEnemyPrefab<EnemyWalker>("EnemyWalker", "Devil", 1.2f, 3, true);
            p.walker.GetComponent<EnemyBase>().projectilePrefab = p.projectile;
            PrefabUtility.SavePrefabAsset(p.walker);

            p.jumper = CreateSpumEnemyPrefab<EnemyJumper>("EnemyJumper", "Skelton", 1.2f, 3, true);
            p.jumper.GetComponent<EnemyBase>().projectilePrefab = p.projectile;
            PrefabUtility.SavePrefabAsset(p.jumper);

            p.flyer = CreateSpumEnemyPrefab<EnemyFlyer>("EnemyFlyer", "Elf", 1.2f, 3, false);
            p.flyer.GetComponent<EnemyFlyer>().projectilePrefab = p.projectile;
            PrefabUtility.SavePrefabAsset(p.flyer);

            p.dummy = CreateSpumEnemyPrefab<TargetDummy>("TargetDummy", "Skelton", 1.15f, 3, false);
            p.dummy.GetComponent<EnemyBase>().canShoot = false;
            PrefabUtility.SavePrefabAsset(p.dummy);

            // Boss (SPUM Devil at ~2.5x player size)
            var bossGo = new GameObject("Boss");
            bossGo.tag = "Enemy";
            AttachSpumVisual(bossGo, "Devil", 3.1f, new Vector3(0f, -1.4f, 0f));
            var brb = bossGo.AddComponent<Rigidbody2D>();
            brb.freezeRotation = true;
            bossGo.AddComponent<BoxCollider2D>().size = new Vector2(1.9f, 2.8f);
            var bc = bossGo.AddComponent<BossController>();
            bc.projectilePrefab = p.projectile;
            bc.minionPrefab = p.walker;
            p.boss = PrefabUtility.SaveAsPrefabAsset(bossGo, "Assets/Prefabs/Boss.prefab");
            Object.DestroyImmediate(bossGo);

            // MovingPlatform
            var mpGo = new GameObject("MovingPlatform");
            mpGo.layer = 6;
            mpGo.AddComponent<SpriteRenderer>().sprite = platformSprite;
            mpGo.transform.localScale = new Vector3(2f, 0.7f, 1f);
            mpGo.AddComponent<BoxCollider2D>().size = new Vector2(1f, 0.7f);
            mpGo.AddComponent<MovingPlatform>();
            p.movingPlat = PrefabUtility.SaveAsPrefabAsset(mpGo, "Assets/Prefabs/MovingPlatform.prefab");
            Object.DestroyImmediate(mpGo);

            // FallingPlatform
            var fpGo = new GameObject("FallingPlatform");
            fpGo.layer = 6;
            var fpSr = fpGo.AddComponent<SpriteRenderer>();
            fpSr.sprite = platformSprite;
            fpSr.color = new Color(1f, 0.8f, 0.7f);
            fpGo.transform.localScale = new Vector3(2f, 0.7f, 1f);
            fpGo.AddComponent<BoxCollider2D>().size = new Vector2(1f, 0.7f);
            fpGo.AddComponent<FallingPlatform>();
            p.fallingPlat = PrefabUtility.SaveAsPrefabAsset(fpGo, "Assets/Prefabs/FallingPlatform.prefab");
            Object.DestroyImmediate(fpGo);

            // Spike (bigger, bright red, clearly visible)
            var spGo = new GameObject("Spike");
            var spSr = spGo.AddComponent<SpriteRenderer>();
            spSr.sprite = spikeSprite;
            spSr.color = new Color(1f, 0.15f, 0.15f, 1f);
            spSr.sortingOrder = 11;
            spGo.transform.localScale = new Vector3(1.6f, 1.6f, 1f);
            spGo.AddComponent<BoxCollider2D>().isTrigger = true;
            spGo.AddComponent<SpikeHazard>();
            p.spike = PrefabUtility.SaveAsPrefabAsset(spGo, "Assets/Prefabs/Spike.prefab");
            Object.DestroyImmediate(spGo);

            // PinkTurret
            var ptGo = new GameObject("PinkTurret");
            var ptSr = ptGo.AddComponent<SpriteRenderer>();
            ptSr.sprite = fenceSprite;
            ptSr.color = new Color(1f, 0.4f, 0.85f);
            var pt = ptGo.AddComponent<PinkTurret>();
            pt.projectilePrefab = p.projectile;
            p.pinkTurret = PrefabUtility.SaveAsPrefabAsset(ptGo, "Assets/Prefabs/PinkTurret.prefab");
            Object.DestroyImmediate(ptGo);

            return p;
        }

        private static void AttachSpumVisual(GameObject root, string spumFolder, float scale, Vector3 localOffset)
        {
            root.AddComponent<SpumAnimatorDriver>();
            var spumPrefab = FindFirstSpumPrefab(spumFolder);
            if (spumPrefab != null)
            {
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(spumPrefab, root.transform);
                visual.name = "SPUM_Visual";
                visual.transform.localPosition = localOffset;
                visual.transform.localScale = Vector3.one * scale;
            }
        }

        private static GameObject CreateSpumEnemyPrefab<T>(string name, string spumFolder, float scale, int hp, bool useGravity) where T : EnemyBase
        {
            var go = new GameObject(name);
            go.tag = "Enemy";
            AttachSpumVisual(go, spumFolder, scale, new Vector3(0f, -0.55f, 0f));
            var rb = go.AddComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            rb.gravityScale = useGravity ? 2.5f : 0f;
            go.AddComponent<BoxCollider2D>().size = new Vector2(0.85f, 1.0f);
            var eb = go.AddComponent<T>();
            eb.maxHealth = hp;
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"Assets/Prefabs/{name}.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void BuildMainMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var cam = Camera.main;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(110f / 255f, 198f / 255f, 255f / 255f, 1f); // #6EC6FF
            cam.orthographic = true;
            cam.orthographicSize = 5.5f;
            cam.gameObject.AddComponent<CloudSky>();

            var gmGo = new GameObject("GameManager");
            gmGo.AddComponent<GameManager>();
            var amGo = new GameObject("AudioManager");
            var am = amGo.AddComponent<AudioManager>();
            am.adventureBgm = LoadClip("Assets/Audio/Music/adventure_bgm.wav");
            am.bossBgm = LoadClip("Assets/Audio/Music/boss_theme.wav");
            am.sadRetryBgm = LoadClip("Assets/Audio/Music/sad_retry.wav");
            am.victoryJingle = LoadClip("Assets/Audio/Music/victory_jingle.wav");
            am.coinSfx = LoadClip("Assets/Audio/SFX/coin.wav");
            am.jumpSfx = LoadClip("Assets/Audio/SFX/jump.wav");
            am.dashSfx = LoadClip("Assets/Audio/SFX/dash.wav");
            am.shootSfx = LoadClip("Assets/Audio/SFX/shoot.wav");
            am.whooshSfx = LoadClip("Assets/Audio/SFX/whoosh.wav");
            am.impactSfx = LoadClip("Assets/Audio/SFX/impact.wav");
            am.hitSfx = LoadClip("Assets/Audio/SFX/hit.wav");
            am.hurtSfx = LoadClip("Assets/Audio/SFX/hurt.wav");
            am.checkpointSfx = LoadClip("Assets/Audio/SFX/checkpoint.wav");
            am.parrySfx = LoadClip("Assets/Audio/SFX/parry.wav");
            am.buttonSfx = LoadClip("Assets/Audio/SFX/button.wav");

            CreateEventSystem();

            var canvas = CreateCanvas("MenuCanvas", 500);
            var menuUI = canvas.gameObject.AddComponent<MainMenuUI>();

            var titleContainer = new GameObject("TitleContainer").AddComponent<RectTransform>();
            titleContainer.SetParent(canvas.transform, false);
            titleContainer.anchoredPosition = new Vector2(0f, 220f);
            titleContainer.sizeDelta = new Vector2(900f, 140f);
            menuUI.titleContainer = titleContainer;

            string title = "2d-Adventurer";
            float spacing = 92f;
            float startX = -((title.Length - 1) * spacing) * 0.5f;
            for (int i = 0; i < title.Length; i++)
            {
                var lObj = new GameObject($"L_{i}");
                lObj.transform.SetParent(titleContainer, false);
                var tmp = lObj.AddComponent<TextMeshProUGUI>();
                tmp.text = title[i].ToString();
                tmp.font = CartoonTextStyle.HeadingFont != null ? CartoonTextStyle.HeadingFont : CartoonTextStyle.BodyFont;
                tmp.fontSize = 150;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(0.24f, 0.89f, 0.42f, 1f); // bold green
                tmp.rectTransform.anchoredPosition = new Vector2(startX + i * spacing, 0f);
                tmp.rectTransform.sizeDelta = new Vector2(110f, 180f);
            }

            menuUI.playButton = CreateButton(canvas.transform, "PlayButton", "PLAY", new Vector2(0f, -10f), new Vector2(320f, 88f));
            menuUI.playButton.GetComponent<Image>().color = new Color(1f, 0.85f, 0.24f, 1f); // bold yellow
            var playTxt = menuUI.playButton.GetComponentInChildren<TextMeshProUGUI>();
            if (playTxt != null) { playTxt.color = new Color(0.24f, 0.13f, 0.02f, 1f); playTxt.fontSize = 48; }
            menuUI.controlsButton = CreateButton(canvas.transform, "ControlsButton", "CONTROLS", new Vector2(0f, -120f), new Vector2(280f, 68f));
            menuUI.quitButton = CreateButton(canvas.transform, "QuitButton", "QUIT", new Vector2(0f, -205f), new Vector2(280f, 68f));

            var ctrlPanel = CreatePanel(canvas.transform, "ControlsPanel", new Vector2(700f, 460f));
            CreateText(ctrlPanel.transform, "CtrlText",
                "CONTROLS\n\nA / D or Arrows: Move\nSpace: Jump / Double Jump\nJ or Left Click: Cast Fireball\nRight Click: Power Attack\nShift: Dash\nQ: Shield (hold)\nEsc: Pause",
                30, new Vector2(0f, 30f), new Vector2(620f, 300f));
            menuUI.closeControlsButton = CreateButton(ctrlPanel.transform, "CloseCtrl", "CLOSE", new Vector2(0f, -165f), new Vector2(200f, 55f));
            menuUI.controlsPanel = ctrlPanel;

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/MainMenu.unity");
        }

        private static void BuildGameScene(PrefabSet p)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var cam = Camera.main;
            cam.backgroundColor = new Color(0.35f, 0.65f, 0.95f);
            var cf = cam.gameObject.AddComponent<CameraFollow2D>();
            cf.maxBounds = new Vector2(452f, 18f);
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();

            // Crisp pixels (no AA) + Post-Processing on URP 2D Camera
            var uac = cam.GetComponent<UniversalAdditionalCameraData>();
            if (uac == null) uac = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            uac.renderPostProcessing = true;
            uac.antialiasing = AntialiasingMode.None;

            // Warm Global Light 2D
            var gLightGo = new GameObject("GlobalLight2D");
            var gLight = gLightGo.AddComponent<Light2D>();
            gLight.lightType = Light2D.LightType.Global;
            gLight.color = new Color(1f, 0.96f, 0.9f, 1f);
            gLight.intensity = 0.95f;

            // Mild Bloom, gentle Vignette, and warm ColorAdjustments
            var volGo = new GameObject("PostProcessVolume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.value = 0.92f;
            bloom.intensity.value = 0.4f;
            var vig = profile.Add<Vignette>(true);
            vig.intensity.value = 0.16f;
            var colAdj = profile.Add<ColorAdjustments>(true);
            colAdj.postExposure.value = 0.08f;
            colAdj.saturation.value = 10f;
            vol.profile = profile;

            // Ensure AudioManager exists when playing Game.unity directly
            if (Object.FindFirstObjectByType<AudioManager>() == null)
            {
                var amGo = new GameObject("AudioManager");
                var am = amGo.AddComponent<AudioManager>();
                am.adventureBgm = LoadClip("Assets/Audio/Music/adventure_bgm.wav");
                am.bossBgm = LoadClip("Assets/Audio/Music/boss_theme.wav");
                am.sadRetryBgm = LoadClip("Assets/Audio/Music/sad_retry.wav");
                am.victoryJingle = LoadClip("Assets/Audio/Music/victory_jingle.wav");
                am.coinSfx = LoadClip("Assets/Audio/SFX/coin.wav");
                am.jumpSfx = LoadClip("Assets/Audio/SFX/jump.wav");
                am.dashSfx = LoadClip("Assets/Audio/SFX/dash.wav");
                am.shootSfx = LoadClip("Assets/Audio/SFX/shoot.wav");
            am.whooshSfx = LoadClip("Assets/Audio/SFX/whoosh.wav");
            am.impactSfx = LoadClip("Assets/Audio/SFX/impact.wav");
                am.hitSfx = LoadClip("Assets/Audio/SFX/hit.wav");
                am.hurtSfx = LoadClip("Assets/Audio/SFX/hurt.wav");
                am.checkpointSfx = LoadClip("Assets/Audio/SFX/checkpoint.wav");
                am.parrySfx = LoadClip("Assets/Audio/SFX/parry.wav");
                am.buttonSfx = LoadClip("Assets/Audio/SFX/button.wav");
            }

            CreateEventSystem();

            // Solid bright blue sky (#6EC6FF) with procedural drifting clouds
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(110f / 255f, 198f / 255f, 255f / 255f, 1f);
            cam.gameObject.AddComponent<CloudSky>();

            // Tilemap Grid with CompositeCollider2D
            var gridGo = new GameObject("LevelGrid");
            gridGo.AddComponent<Grid>();

            var groundTmGo = new GameObject("GroundTilemap");
            groundTmGo.layer = 6;
            groundTmGo.transform.SetParent(gridGo.transform, false);
            var groundTm = groundTmGo.AddComponent<Tilemap>();
            var groundTr = groundTmGo.AddComponent<TilemapRenderer>();
            groundTr.sortingOrder = 0;
            var tmRb = groundTmGo.AddComponent<Rigidbody2D>();
            tmRb.bodyType = RigidbodyType2D.Static;
            var tmCol = groundTmGo.AddComponent<TilemapCollider2D>();
            tmCol.compositeOperation = Collider2D.CompositeOperation.Merge;
            groundTmGo.AddComponent<CompositeCollider2D>();
            groundTmGo.AddComponent<GroundColliders>();

            var decorTmGo = new GameObject("DecorTilemap");
            decorTmGo.transform.SetParent(gridGo.transform, false);
            var decorTm = decorTmGo.AddComponent<Tilemap>();
            decorTmGo.AddComponent<TilemapRenderer>().sortingOrder = -2;

            TileBase topTile = LoadTile("TileGround2") ?? LoadTile("TileGround1");
            TileBase innerTile = LoadTile("TileGround6") ?? LoadTile("TileGround5") ?? topTile;
            TileBase plant1 = LoadTile("TilePlant1");
            TileBase plant2 = LoadTile("TilePlant2");

            // Two distant layers: pale hills, then darker pines (between sky -1000 and trees -5)
            string[] distantNames = { "Background2", "Background3" };
            int[] distantOrders = { -200, -100 };
            float[] distantY = { 2.5f, 2.0f };
            Color[] distantTints = { new Color(0.85f, 0.92f, 0.95f, 0.85f), new Color(0.65f, 0.78f, 0.75f, 0.95f) };
            var allPackSprites = AssetDatabase.LoadAllAssetsAtPath(ForestRoot + "Sprites.png");
            for (int l = 0; l < distantNames.Length; l++)
            {
                Sprite bgSp = null;
                foreach (var obj in allPackSprites)
                {
                    if (obj is Sprite sp && sp.name == distantNames[l]) { bgSp = sp; break; }
                }
                if (bgSp == null) continue;
                float w = bgSp.bounds.size.x;
                if (w <= 0.1f) w = 16f;
                var layerGo = new GameObject($"DistantLayer_{distantNames[l]}");
                for (float x = -16f; x < 470f; x += w)
                {
                    var seg = new GameObject($"Seg_{x:F0}");
                    seg.transform.SetParent(layerGo.transform, false);
                    seg.transform.position = new Vector3(x, distantY[l], 12f);
                    var sr = seg.AddComponent<SpriteRenderer>();
                    sr.sprite = bgSp;
                    sr.color = distantTints[l];
                    sr.sortingOrder = distantOrders[l];
                }
            }

            // Paint Ground Segments from LevelLayout (dark soil down to y = -8)
            foreach (var g in LevelLayout.Grounds)
            {
                PaintRect(groundTm, g.minX, g.maxX, -8, g.maxY, topTile, innerTile);
            }

            // Paint Boss Arena floating platforms (thin, NOT filled down to -8)
            foreach (var fp in LevelLayout.BossFloatingPlatforms)
            {
                PaintRect(groundTm, fp.minX, fp.maxX, fp.minY, fp.maxY, topTile, innerTile);
            }

            // Paint Foliage & Fence Decorations (no colliders, on ground)
            TileBase[] plants = { plant1, plant2, LoadTile("TilePlant3"), LoadTile("TilePlant4"), LoadTile("TileFence1") };
            for (int x = 3; x < 368; x += 4)
            {
                for (int y = 0; y <= 3; y++)
                {
                    if (groundTm.GetTile(new Vector3Int(x, y, 0)) != null && groundTm.GetTile(new Vector3Int(x, y + 1, 0)) == null)
                    {
                        var dec = plants[(x / 4) % plants.Length];
                        if (dec != null) decorTm.SetTile(new Vector3Int(x, y + 1, 0), dec);
                        break;
                    }
                }
            }

            // Player
            var player = (GameObject)PrefabUtility.InstantiatePrefab(p.player);
            player.transform.position = new Vector3(2f, 1.6f, 0f);
            cf.target = player.transform;

            // Tutorial Dummy & Gate
            var dummy = (GameObject)PrefabUtility.InstantiatePrefab(p.dummy);
            dummy.transform.position = new Vector3(14f, 1.6f, 0f);
            var gate = new GameObject("TutorialGate");
            gate.transform.position = new Vector3(38.5f, 3f, 0f);
            gate.AddComponent<SpriteRenderer>().sprite = LoadTileSprite("TileFence1");
            gate.transform.localScale = new Vector3(1f, 5f, 1f);
            gate.AddComponent<BoxCollider2D>();

            // Checkpoints, Enemies, Platforms, Spikes, Coins from LevelLayout
            foreach (var cp in LevelLayout.Checkpoints) SpawnCheckpoint(p.flag, cp.pos, cp.area);
            foreach (var w in LevelLayout.Walkers) SpawnEnemy(p.walker, w.pos, w.area);
            foreach (var j in LevelLayout.Jumpers) SpawnEnemy(p.jumper, j.pos, j.area);
            foreach (var mp in LevelLayout.MovingPlatforms) InstantiatePrefabAt(p.movingPlat, mp);
            foreach (var sp in LevelLayout.Spikes) InstantiatePrefabAt(p.spike, sp);
            foreach (var cPos in LevelLayout.GetCoins()) InstantiatePrefabAt(p.coin, cPos);
            foreach (var hPos in LevelLayout.HealthDrops) InstantiatePrefabAt(p.heart, hPos);

            // Boss Arena: The Burnt Grove (boss at local x=24 -> world 444)
            var boss = (GameObject)PrefabUtility.InstantiatePrefab(p.boss);
            boss.transform.position = new Vector3(444f, 2.5f, 0f);
            var bossCtrl = boss.GetComponent<BossController>();
            bossCtrl.arenaMinX = 421f;
            bossCtrl.arenaMaxX = 449f;
            var bTrig = new GameObject("BossTrigger");
            bTrig.transform.position = new Vector3(424f, 3f, 0f);
            bTrig.AddComponent<BoxCollider2D>().isTrigger = true;
            bTrig.GetComponent<BoxCollider2D>().size = new Vector2(1f, 8f);
            bTrig.AddComponent<BossTrigger>().boss = bossCtrl;

            // HUD Canvas (Single Screen Space - Overlay, sortingOrder 100, scale (1,1,1))
            var canvas = CreateCanvas("HUDCanvas", 100);
            var hud = canvas.gameObject.AddComponent<GameHUD>();

            var tutMgr = new GameObject("TutorialManager").AddComponent<TutorialManager>();
            tutMgr.tutorialGate = gate;
            var tutBox = CreatePanel(canvas.transform, "TutorialBox", new Vector2(1060f, 115f));
            tutBox.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.78f);
            tutBox.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 345f);
            tutMgr.promptText = CreateText(tutBox.transform, "TutorialPrompt", "", 36, Vector2.zero, new Vector2(1020f, 100f));

            // Health Bar Top-Left: dark wooden frame + red heart icon + glossy fill
            var healthBg = new GameObject("HealthBarBG");
            healthBg.transform.SetParent(canvas.transform, false);
            var hbgImg = healthBg.AddComponent<Image>();
            hbgImg.color = new Color(0.28f, 0.16f, 0.08f, 1f); // dark wooden frame
            var hbgRt = hbgImg.rectTransform;
            hbgRt.anchorMin = new Vector2(0f, 1f);
            hbgRt.anchorMax = new Vector2(0f, 1f);
            hbgRt.pivot = new Vector2(0f, 1f);
            hbgRt.anchoredPosition = new Vector2(96f, -60f);
            hbgRt.sizeDelta = new Vector2(400f, 40f);

            var heartIconGo = new GameObject("HeartIcon");
            heartIconGo.transform.SetParent(healthBg.transform, false);
            var hiImg = heartIconGo.AddComponent<Image>();
            hiImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Generated/heart_pickup.png");
            var hiRt = hiImg.rectTransform;
            hiRt.anchorMin = new Vector2(0f, 0.5f);
            hiRt.anchorMax = new Vector2(0f, 0.5f);
            hiRt.pivot = new Vector2(0.5f, 0.5f);
            hiRt.anchoredPosition = new Vector2(-14f, 0f);
            hiRt.sizeDelta = new Vector2(54f, 54f);

            var healthFill = new GameObject("HealthBarFill");
            healthFill.transform.SetParent(healthBg.transform, false);
            var hfImg = healthFill.AddComponent<Image>();
            hfImg.color = new Color(0.2f, 0.85f, 0.3f, 1f);
            var hfRt = hfImg.rectTransform;
            hfRt.anchorMin = Vector2.zero;
            hfRt.anchorMax = Vector2.one;
            hfRt.offsetMin = new Vector2(6f, 6f);
            hfRt.offsetMax = new Vector2(-6f, -6f);
            hud.healthFillRect = hfRt;

            // 3 Power Attack Charge Circles just below the health bar
            Sprite circleSp = LoadTileSprite("TilePlant1");
            for (int i = 0; i < 3; i++)
            {
                var bgC = new GameObject($"PowerChargeBG_{i}");
                bgC.transform.SetParent(canvas.transform, false);
                var bgImg = bgC.AddComponent<Image>();
                bgImg.color = new Color(0.25f, 0.05f, 0.05f, 0.85f);
                var bgRt = bgImg.rectTransform;
                bgRt.anchorMin = new Vector2(0f, 1f);
                bgRt.anchorMax = new Vector2(0f, 1f);
                bgRt.pivot = new Vector2(0f, 1f);
                bgRt.anchoredPosition = new Vector2(96f + i * 44f, -112f);
                bgRt.sizeDelta = new Vector2(34f, 34f);

                var fillC = new GameObject($"PowerChargeFill_{i}");
                fillC.transform.SetParent(bgC.transform, false);
                var fImg = fillC.AddComponent<Image>();
                fImg.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
                fImg.color = new Color(1f, 0.22f, 0.22f, 1f);
                fImg.type = Image.Type.Filled;
                fImg.fillMethod = Image.FillMethod.Vertical;
                fImg.rectTransform.anchorMin = Vector2.zero;
                fImg.rectTransform.anchorMax = Vector2.one;
                fImg.rectTransform.offsetMin = new Vector2(3f, 3f);
                fImg.rectTransform.offsetMax = new Vector2(-3f, -3f);
                hud.powerChargeFills.Add(fImg);
            }

            // Coins Top-Right: anchor & pivot (1,1), pos (-80,-80), font size 56, gold
            var coinsTxt = CreateText(canvas.transform, "CoinsText", "Coins: 0", 56, new Vector2(-80f, -80f), new Vector2(360f, 70f));
            coinsTxt.color = new Color(1f, 0.85f, 0.24f, 1f);
            coinsTxt.alignment = TextAlignmentOptions.Right;
            coinsTxt.rectTransform.anchorMin = new Vector2(1f, 1f);
            coinsTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            coinsTxt.rectTransform.pivot = new Vector2(1f, 1f);
            hud.coinsText = coinsTxt;

            // Boss Bar Bottom
            var bossRoot = CreatePanel(canvas.transform, "BossBarRoot", new Vector2(800f, 50f));
            bossRoot.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -450f);
            var fillObj = new GameObject("BossFill");
            fillObj.transform.SetParent(bossRoot.transform, false);
            var bFill = fillObj.AddComponent<Image>();
            bFill.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            bFill.color = new Color(0.9f, 0.15f, 0.25f);
            bFill.type = Image.Type.Filled;
            bFill.fillMethod = Image.FillMethod.Horizontal;
            bFill.rectTransform.anchorMin = Vector2.zero;
            bFill.rectTransform.anchorMax = Vector2.one;
            bFill.rectTransform.offsetMin = new Vector2(6f, 6f);
            bFill.rectTransform.offsetMax = new Vector2(-6f, -6f);
            hud.bossBarRoot = bossRoot;
            hud.bossFill = bFill;
            hud.bossPhaseText = CreateText(bossRoot.transform, "BossPhase", "OVERLORD - THE HUNTER", 36, Vector2.zero, new Vector2(600f, 48f));
            hud.bossPhaseText.color = new Color(0.82f, 0.45f, 1f, 1f);
            hud.bossPhaseText.font = CartoonTextStyle.HeadingFont != null ? CartoonTextStyle.HeadingFont : CartoonTextStyle.BodyFont;

            // Pause Panel
            var pauseP = CreatePanel(canvas.transform, "PausePanel", new Vector2(560f, 460f));
            CreateText(pauseP.transform, "PauseTitle", "PAUSED", 80, new Vector2(0f, 170f), new Vector2(460f, 80f));
            hud.masterSlider = CreateSlider(pauseP.transform, "Master", new Vector2(0f, 80f));
            hud.musicSlider = CreateSlider(pauseP.transform, "Music", new Vector2(0f, 20f));
            hud.sfxSlider = CreateSlider(pauseP.transform, "SFX", new Vector2(0f, -40f));
            hud.resumeButton = CreateButton(pauseP.transform, "Resume", "RESUME", new Vector2(0f, -115f), new Vector2(240f, 55f));
            hud.pauseMenuButton = CreateButton(pauseP.transform, "PauseMenu", "MAIN MENU", new Vector2(0f, -180f), new Vector2(240f, 55f));
            hud.pausePanel = pauseP;

            // Retry Panel (800x560, deep red with gold border + full-screen dark red overlay)
            var retryOverlay = new GameObject("RetryPanel");
            retryOverlay.transform.SetParent(canvas.transform, false);
            var roImg = retryOverlay.AddComponent<Image>();
            roImg.color = new Color(0.22f, 0.02f, 0.04f, 0.72f);
            roImg.rectTransform.anchorMin = Vector2.zero;
            roImg.rectTransform.anchorMax = Vector2.one;
            roImg.rectTransform.sizeDelta = Vector2.zero;

            var retryBorder = CreatePanel(retryOverlay.transform, "RetryBorder", new Vector2(816f, 576f));
            retryBorder.GetComponent<Image>().color = new Color(1f, 0.82f, 0.2f, 1f); // gold border

            var retryP = CreatePanel(retryBorder.transform, "RetryBox", new Vector2(800f, 560f));
            retryP.GetComponent<Image>().color = new Color(0.42f, 0.06f, 0.08f, 0.98f); // deep red

            var rTitle = CreateText(retryP.transform, "RetryTitle", "YOU FELL!", 120, new Vector2(0f, 155f), new Vector2(720f, 140f));
            rTitle.font = CartoonTextStyle.HeadingFont != null ? CartoonTextStyle.HeadingFont : CartoonTextStyle.BodyFont;
            rTitle.color = Color.white;
            rTitle.outlineColor = new Color32(70, 5, 10, 255);

            hud.retryButton = CreateButton(retryP.transform, "RetryBtn", "RETRY", new Vector2(0f, -25f), new Vector2(460f, 110f));
            hud.retryButton.GetComponent<Image>().color = new Color(1f, 0.85f, 0.2f, 1f);
            var rBtnTxt = hud.retryButton.GetComponentInChildren<TextMeshProUGUI>();
            if (rBtnTxt != null) { rBtnTxt.color = new Color(0.18f, 0.1f, 0.02f, 1f); rBtnTxt.fontSize = 48; }

            hud.retryMenuButton = CreateButton(retryP.transform, "RetryMenuBtn", "MAIN MENU", new Vector2(0f, -165f), new Vector2(460f, 110f));
            hud.retryMenuButton.GetComponent<Image>().color = Color.white;
            var rmBtnTxt = hud.retryMenuButton.GetComponentInChildren<TextMeshProUGUI>();
            if (rmBtnTxt != null) { rmBtnTxt.color = new Color(0.45f, 0.06f, 0.08f, 1f); rmBtnTxt.fontSize = 48; }

            hud.retryPanel = retryOverlay;

            // Victory Panel (clean, colorful, no overlapping blue box)
            var vicP = CreatePanel(canvas.transform, "VictoryPanel", new Vector2(680f, 520f));
            var vicBg = vicP.GetComponent<Image>();
            vicBg.color = new Color(0.08f, 0.14f, 0.28f, 0.96f);

            var vicTitle = CreateText(vicP.transform, "VicTitle", "<color=#FFD93D>VICTORY!</color>", 80, new Vector2(0f, 185f), new Vector2(560f, 90f));
            var vicStars = CreateText(vicP.transform, "VicStars", "<color=#FFE066>CHAMPION!</color>", 42, new Vector2(0f, 110f), new Vector2(400f, 55f));
            hud.cheeringHeroRect = vicStars.rectTransform;

            hud.victoryStatsText = CreateText(vicP.transform, "VicStats", "", 34, new Vector2(0f, -10f), new Vector2(520f, 160f));
            hud.victoryStatsText.lineSpacing = 18f;

            hud.playAgainButton = CreateButton(vicP.transform, "PlayAgain", "PLAY AGAIN", new Vector2(-145f, -170f), new Vector2(240f, 68f));
            hud.playAgainButton.GetComponent<Image>().color = new Color(0.18f, 0.75f, 0.35f, 1f);
            hud.victoryMenuButton = CreateButton(vicP.transform, "VicMenu", "MAIN MENU", new Vector2(145f, -170f), new Vector2(240f, 68f));
            hud.victoryMenuButton.GetComponent<Image>().color = new Color(0.95f, 0.55f, 0.15f, 1f);
            hud.victoryPanel = vicP;

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Game.unity");
        }

        private static Sprite SaveAndLoadGeneratedSprite(string path, Texture2D tex)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(path) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spritePixelsPerUnit = 16f;
                ti.filterMode = FilterMode.Point;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Texture2D CreateGoldCoinTexture()
        {
            int s = 16;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c);
                    if (d > 7f) tex.SetPixel(x, y, Color.clear);
                    else if (d > 5.8f) tex.SetPixel(x, y, new Color(0.85f, 0.45f, 0.05f)); // darker orange rim
                    else if (x >= 5 && x <= 7 && y >= 9 && y <= 11) tex.SetPixel(x, y, Color.white); // white shine
                    else tex.SetPixel(x, y, new Color(1f, 0.85f, 0.1f)); // yellow fill
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateHeartTexture()
        {
            int s = 16;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float nx = (x / (float)s) * 2.4f - 1.2f;
                    float ny = (y / (float)s) * 2.4f - 1.0f;
                    float eq = Mathf.Pow(nx * nx + ny * ny - 1f, 3f) - nx * nx * ny * ny * ny;
                    tex.SetPixel(x, y, eq <= 0f ? new Color(1f, 0.2f, 0.3f) : Color.clear);
                }
            }
            tex.Apply();
            return tex;
        }

        private static void PaintRect(Tilemap tm, int minX, int maxX, int minY, int maxY, TileBase topTile, TileBase innerTile)
        {
            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    tm.SetTile(new Vector3Int(x, y, 0), y == maxY ? topTile : innerTile);
                }
            }
        }

        private static void SpawnCoins(GameObject prefab, Vector3 start, int count, float spacing)
        {
            for (int i = 0; i < count; i++)
            {
                var c = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                c.transform.position = start + new Vector3(i * spacing, 0f, 0f);
            }
        }

        private static void SpawnCheckpoint(GameObject prefab, Vector3 pos, int area)
        {
            var f = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            f.transform.position = pos;
            f.GetComponent<CheckpointFlag>().areaIndex = area;
        }

        private static void SpawnEnemy(GameObject prefab, Vector3 pos, int area)
        {
            var e = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            e.transform.position = pos;
            e.GetComponent<EnemyBase>().AreaIndex = area;
        }

        private static void InstantiatePrefabAt(GameObject prefab, Vector3 pos)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            g.transform.position = pos;
        }

        private static void CreateEventSystem()
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        private static Canvas CreateCanvas(string name, int sortOrder)
        {
            var go = new GameObject(name);
            go.transform.localScale = Vector3.one;
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = sortOrder;
            var cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.1f, 0.12f, 0.2f, 0.92f);
            img.rectTransform.sizeDelta = size;
            return go;
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name, string text, float size, Vector2 pos, Vector2 box)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (CartoonTextStyle.BodyFont != null) tmp.font = CartoonTextStyle.BodyFont;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.rectTransform.anchoredPosition = pos;
            tmp.rectTransform.sizeDelta = box;
            return tmp;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.22f, 0.48f, 0.85f);
            img.rectTransform.anchoredPosition = pos;
            img.rectTransform.sizeDelta = size;
            var btn = go.AddComponent<Button>();
            CreateText(go.transform, "Label", label, 28, Vector2.zero, size);
            return btn;
        }

        private static Slider CreateSlider(Transform parent, string name, Vector2 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(300f, 30f);
            var bg = go.AddComponent<Image>();
            bg.color = new Color(0.25f, 0.25f, 0.3f);

            var fill = new GameObject("Fill");
            fill.transform.SetParent(go.transform, false);
            var fImg = fill.AddComponent<Image>();
            fImg.color = new Color(0.3f, 0.8f, 0.4f);
            fImg.rectTransform.anchorMin = Vector2.zero;
            fImg.rectTransform.anchorMax = Vector2.one;
            fImg.rectTransform.sizeDelta = Vector2.zero;

            var sl = go.AddComponent<Slider>();
            sl.fillRect = fImg.rectTransform;
            sl.minValue = 0f;
            sl.maxValue = 1f;
            return sl;
        }
    }
}
