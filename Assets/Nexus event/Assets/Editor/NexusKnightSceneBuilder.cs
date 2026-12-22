#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using NexusKnight.Core;
using NexusKnight.Enemies;
using NexusKnight.Environment;
using NexusKnight.Player;
using NexusKnight.UI;
using NexusKnight.Weapons;

namespace NexusKnight.Editor
{
    /// <summary>
    /// One-click Unity Editor builder that creates Prefabs and all 3 playable Scenes
    /// (IntroScene, EarthBattleScene, SpaceFinalBossScene) with full HUD, Shop, and EventSystem.
    /// </summary>
    public static class NexusKnightSceneBuilder
    {
        private const string PrefabDir = "Assets/Prefabs";
        private const string SceneDir = "Assets/Scenes";

        [MenuItem("Nexus Knight/Build Game Scenes & Prefabs")]
        public static void BuildAll()
        {
            EnsureFolder(PrefabDir);
            EnsureFolder(SceneDir);

            Sprite sideAlienSprite = LoadSprite("Assets/Sprites/Arcade/ArcadeSideAlien.png");
            Sprite ufoSprite = LoadSprite("Assets/Sprites/Arcade/ArcadeUFO.png");
            Sprite bossAlienSprite = LoadSprite("Assets/Sprites/Arcade/ArcadeBossAlien.png");
            Sprite thrusterSprite = LoadSprite("Assets/Sprites/Arcade/ThrusterFlame.png");
            Sprite heroSprite = LoadSprite("Assets/Sprites/Arcade/ArcadeHero.png");
            Sprite heroArmSprite = LoadSprite("Assets/Sprites/Arcade/HeroArm.png");
            Sprite heroLegSprite = LoadSprite("Assets/Sprites/Arcade/HeroLeg.png");
            Sprite heroThrusterSprite = LoadSprite("Assets/Sprites/Arcade/HeroThrusterSuit.png");
            Sprite gearIconSprite = LoadSprite("Assets/Sprites/Arcade/GearIcon.png");
            Sprite spacecraftSprite = LoadSprite("Assets/Sprites/Arcade/ArcadeSpacecraft.png");
            Sprite gunSprite = LoadSprite("Assets/Sprites/Arcade/RealisticGun.png");
            Sprite[] gunSkins = new Sprite[5];
            for (int i = 0; i < 5; i++)
                gunSkins[i] = LoadSprite($"Assets/Sprites/Arcade/GunSkin_{i}.png");
            Sprite satelliteSprite = LoadSprite("Assets/Sprites/Arcade/BrokenSatellite.png");
            Sprite earthToSpaceBg = LoadSprite("Assets/Sprites/Arcade/Environments/Env_City_Day.png");
            Sprite spaceFinalBg = LoadSprite("Assets/Sprites/Arcade/SpaceFinalBG.png");

            GameObject projPrefab = CreateProjectilePrefab();
            GameObject alienPrefab = CreateAlienPrefab(sideAlienSprite, thrusterSprite, projPrefab.GetComponent<Projectile>());
            GameObject ufoPrefab = CreateUfoPrefab(ufoSprite, projPrefab.GetComponent<Projectile>());
            GameObject bossPrefab = CreateBossPrefab(bossAlienSprite, thrusterSprite, projPrefab.GetComponent<Projectile>());
            GameObject obstaclePrefab = CreateObstaclePrefab(satelliteSprite);

            CreateIntroScene(sideAlienSprite, gunSprite, earthToSpaceBg);
            CreateBattleScene("EarthBattleScene", isSpace: false, heroSprite, heroArmSprite, heroLegSprite, heroThrusterSprite, gearIconSprite, gunSkins, earthToSpaceBg, projPrefab, alienPrefab, ufoPrefab, bossPrefab, obstaclePrefab);
            CreateBattleScene("SpaceFinalBossScene", isSpace: true, spacecraftSprite, null, null, null, gearIconSprite, gunSkins, spaceFinalBg, projPrefab, alienPrefab, ufoPrefab, bossPrefab, obstaclePrefab);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene($"{SceneDir}/IntroScene.unity", true),
                new EditorBuildSettingsScene($"{SceneDir}/EarthBattleScene.unity", true),
                new EditorBuildSettingsScene($"{SceneDir}/SpaceFinalBossScene.unity", true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[NexusKnight] Built Prefabs and fully playable Scenes (IntroScene, EarthBattleScene, SpaceFinalBossScene).");
        }

        private static Sprite LoadSprite(string path)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                string parent = Path.GetDirectoryName(path)?.Replace("\\", "/");
                string folderName = Path.GetFileName(path);
                if (!string.IsNullOrEmpty(parent))
                    AssetDatabase.CreateFolder(parent, folderName);
            }
        }

        private static void NormalizeSpriteScale(GameObject go, Sprite sprite, float targetHeightUnits)
        {
            if (sprite == null || sprite.bounds.size.y <= 0.001f) return;
            float scale = targetHeightUnits / sprite.bounds.size.y;
            go.transform.localScale = new Vector3(scale, scale, 1f);
        }

        private static Font GetUIFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return font;
        }

        private static GameObject CreateProjectilePrefab()
        {
            GameObject go = new GameObject("Projectile");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            sr.sortingOrder = 5;
            go.transform.localScale = new Vector3(0.35f, 0.7f, 1f);
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            go.AddComponent<Projectile>();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/Projectile.prefab");
            Object.DestroyImmediate(go);
            return saved;
        }

        private static GameObject CreateAlienPrefab(Sprite alienSprite, Sprite thrusterSprite, Projectile projPrefab)
        {
            GameObject go = new GameObject("SideAlien");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = alienSprite;
            sr.sortingOrder = 3;
            NormalizeSpriteScale(go, alienSprite, 1.15f);
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            AlienEnemy enemy = go.AddComponent<AlienEnemy>();

            GameObject thruster = CreateThrusterChild(go.transform, thrusterSprite, new Vector3(0f, -0.58f, 0f), 0.55f);

            SerializedObject so = new SerializedObject(enemy);
            so.FindProperty("thrusterFlame").objectReferenceValue = thruster;
            so.FindProperty("enemyProjectilePrefab").objectReferenceValue = projPrefab;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/SideAlien.prefab");
            Object.DestroyImmediate(go);
            return saved;
        }

        private static GameObject CreateUfoPrefab(Sprite ufoSprite, Projectile projPrefab)
        {
            GameObject go = new GameObject("AlienUFO");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ufoSprite;
            sr.sortingOrder = 4;
            NormalizeSpriteScale(go, ufoSprite, 0.95f);
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            UfoEnemy ufo = go.AddComponent<UfoEnemy>();

            SerializedObject so = new SerializedObject(ufo);
            so.FindProperty("enemyProjectilePrefab").objectReferenceValue = projPrefab;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/AlienUFO.prefab");
            Object.DestroyImmediate(go);
            return saved;
        }

        private static GameObject CreateBossPrefab(Sprite bossSprite, Sprite thrusterSprite, Projectile projPrefab)
        {
            GameObject go = new GameObject("BossAlien");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = bossSprite;
            sr.sortingOrder = 4;
            NormalizeSpriteScale(go, bossSprite, 2.2f);
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            BossController boss = go.AddComponent<BossController>();

            GameObject thruster = CreateThrusterChild(go.transform, thrusterSprite, new Vector3(0f, -1.05f, 0f), 0.95f);

            GameObject shieldGo = new GameObject("StartingShield");
            shieldGo.transform.SetParent(go.transform, false);
            SpriteRenderer shieldSr = shieldGo.AddComponent<SpriteRenderer>();
            shieldSr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            shieldSr.color = new Color(0.2f, 0.85f, 1f, 0.5f);
            shieldSr.sortingOrder = 6;
            if (bossSprite != null && shieldSr.sprite != null)
            {
                float s = (bossSprite.bounds.size.y * 1.25f) / Mathf.Max(0.01f, shieldSr.sprite.bounds.size.y);
                shieldGo.transform.localScale = new Vector3(s, s, 1f);
            }
            CircleCollider2D shieldCol = shieldGo.AddComponent<CircleCollider2D>();
            shieldCol.isTrigger = true;
            BossShield shield = shieldGo.AddComponent<BossShield>();

            SerializedObject so = new SerializedObject(boss);
            so.FindProperty("startingShield").objectReferenceValue = shield;
            so.FindProperty("thrusterFlame").objectReferenceValue = thruster;
            so.FindProperty("bossProjectilePrefab").objectReferenceValue = projPrefab;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/BossAlien.prefab");
            Object.DestroyImmediate(go);
            return saved;
        }

        private static GameObject CreateThrusterChild(Transform parent, Sprite thrusterSprite, Vector3 localPos, float heightUnits)
        {
            GameObject flame = new GameObject("ThrusterFlame");
            flame.transform.SetParent(parent, false);
            flame.transform.localPosition = localPos;
            SpriteRenderer sr = flame.AddComponent<SpriteRenderer>();
            sr.sprite = thrusterSprite;
            sr.sortingOrder = 2;
            NormalizeSpriteScale(flame, thrusterSprite, heightUnits);
            return flame;
        }

        private static GameObject CreateObstaclePrefab(Sprite satelliteSprite)
        {
            GameObject go = new GameObject("BrokenSatelliteObstacle");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = satelliteSprite;
            sr.sortingOrder = 2;
            NormalizeSpriteScale(go, satelliteSprite, 1.25f);
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            go.AddComponent<Obstacle>();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/Obstacle.prefab");
            Object.DestroyImmediate(go);
            return saved;
        }

        private static void CreateIntroScene(Sprite alienSprite, Sprite gunSprite, Sprite bgSprite)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            if (Camera.main != null)
                Camera.main.backgroundColor = Color.black;

            EnsureEventSystem();

            GameObject gmGo = new GameObject("GameManager");
            gmGo.AddComponent<GameManager>();
            CreateSoundManager();

            GameObject canvasGo = CreateCanvas();
            IntroSequenceController intro = canvasGo.AddComponent<IntroSequenceController>();

            // Earth-to-Space background behind title screen
            RectTransform bgRect = CreateUIImage(canvasGo.transform, "Background", bgSprite, Vector2.zero, new Vector2(1280f, 720f));
            bgRect.GetComponent<Image>().color = new Color(0.75f, 0.75f, 0.85f, 1f);

            RectTransform centerFace = CreateUIImage(canvasGo.transform, "CenterAlienFace", alienSprite, new Vector2(0f, 15f), new Vector2(280f, 280f));
            centerFace.GetComponent<Image>().preserveAspect = true;

            RectTransform leftGun = CreateUIImage(canvasGo.transform, "LeftGun", gunSprite, new Vector2(-280f, 15f), new Vector2(260f, 98f));
            leftGun.GetComponent<Image>().preserveAspect = true;
            RectTransform leftFlash = CreateUIImage(leftGun, "LeftMuzzleFlash", null, new Vector2(132f, 4f), new Vector2(36f, 24f));
            leftFlash.GetComponent<Image>().color = new Color(1f, 0.85f, 0.2f, 0.95f);

            RectTransform rightGun = CreateUIImage(canvasGo.transform, "RightGun", gunSprite, new Vector2(280f, 15f), new Vector2(260f, 98f));
            rightGun.GetComponent<Image>().preserveAspect = true;
            rightGun.localScale = new Vector3(-1f, 1f, 1f); // Mirror so barrel points left at center alien
            RectTransform rightFlash = CreateUIImage(rightGun, "RightMuzzleFlash", null, new Vector2(132f, 4f), new Vector2(36f, 24f));
            rightFlash.GetComponent<Image>().color = new Color(1f, 0.85f, 0.2f, 0.95f);

            // Title banner framed with realistic 2D gun emblems
            Text titleText = CreateUIText(canvasGo.transform, "TitleBannerText", "NEXUS KNIGHT: ALIEN INVASION", new Vector2(0f, 245f), new Vector2(760f, 60f), 34, TextAnchor.MiddleCenter);
            RectTransform titleLeftGun = CreateUIImage(canvasGo.transform, "TitleGunLeft", gunSprite, new Vector2(-420f, 245f), new Vector2(130f, 48f));
            titleLeftGun.GetComponent<Image>().preserveAspect = true;
            RectTransform titleRightGun = CreateUIImage(canvasGo.transform, "TitleGunRight", gunSprite, new Vector2(420f, 245f), new Vector2(130f, 48f));
            titleRightGun.GetComponent<Image>().preserveAspect = true;
            titleRightGun.localScale = new Vector3(-1f, 1f, 1f);

            Button playBtn = CreateUIButton(canvasGo.transform, "StartPlayButton", "START DEFENSE", new Vector2(0f, -225f), new Vector2(270f, 58f), new Color(0.15f, 0.65f, 0.35f));

            SerializedObject so = new SerializedObject(intro);
            so.FindProperty("leftGunTransform").objectReferenceValue = leftGun;
            so.FindProperty("rightGunTransform").objectReferenceValue = rightGun;
            so.FindProperty("centerAlienFaceTransform").objectReferenceValue = centerFace;
            so.FindProperty("leftMuzzleFlash").objectReferenceValue = leftFlash.GetComponent<Image>();
            so.FindProperty("rightMuzzleFlash").objectReferenceValue = rightFlash.GetComponent<Image>();
            so.FindProperty("titleBannerText").objectReferenceValue = titleText;
            so.FindProperty("startPlayButton").objectReferenceValue = playBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, $"{SceneDir}/IntroScene.unity");
        }

        private static void CreateBattleScene(string sceneName, bool isSpace, Sprite playerSprite, Sprite heroArmSprite, Sprite heroLegSprite, Sprite heroThrusterSprite, Sprite gearIconSprite, Sprite[] gunSkins, Sprite bgSprite,
            GameObject projPrefab, GameObject alienPrefab, GameObject ufoPrefab, GameObject bossPrefab, GameObject obstaclePrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            if (Camera.main != null)
            {
                Camera.main.orthographic = true;
                Camera.main.orthographicSize = 5f;
                Camera.main.backgroundColor = isSpace ? new Color(0.02f, 0.02f, 0.08f) : new Color(0.04f, 0.08f, 0.14f);
            }

            EnsureEventSystem();

            // Background: Earth surface below -> sky -> outer space above (or Deep Space for Level 100)
            SpriteRenderer bgSr = null;
            if (bgSprite != null)
            {
                GameObject bgGo = new GameObject("EnvironmentBackground");
                bgSr = bgGo.AddComponent<SpriteRenderer>();
                bgSr.sprite = bgSprite;
                bgSr.sortingOrder = -10;
                float camHeight = 10.2f;
                float camWidth = 18.2f;
                Vector2 sz = bgSprite.bounds.size;
                if (sz.x > 0.01f && sz.y > 0.01f)
                    bgGo.transform.localScale = new Vector3(camWidth / sz.x, camHeight / sz.y, 1f);

                if (!isSpace)
                {
                    EnvironmentAreaManager areaMgr = bgGo.AddComponent<EnvironmentAreaManager>();
                    areaMgr.ConfigureAreas(bgSr, new[]
                    {
                        new EarthAreaDefinition { areaName = "Metro City", isNight = false, backgroundSprite = LoadSprite("Assets/Sprites/Arcade/Environments/Env_City_Day.png") },
                        new EarthAreaDefinition { areaName = "Metro City", isNight = true, backgroundSprite = LoadSprite("Assets/Sprites/Arcade/Environments/Env_City_Night.png") },
                        new EarthAreaDefinition { areaName = "Red Canyon Desert", isNight = false, backgroundSprite = LoadSprite("Assets/Sprites/Arcade/Environments/Env_Desert_Day.png") },
                        new EarthAreaDefinition { areaName = "Red Canyon Desert", isNight = true, backgroundSprite = LoadSprite("Assets/Sprites/Arcade/Environments/Env_Desert_Night.png") },
                        new EarthAreaDefinition { areaName = "Arctic Ice Base", isNight = false, backgroundSprite = LoadSprite("Assets/Sprites/Arcade/Environments/Env_Arctic_Day.png") },
                        new EarthAreaDefinition { areaName = "Arctic Ice Base", isNight = true, backgroundSprite = LoadSprite("Assets/Sprites/Arcade/Environments/Env_Arctic_Night.png") },
                        new EarthAreaDefinition { areaName = "Coastal Harbor", isNight = false, backgroundSprite = LoadSprite("Assets/Sprites/Arcade/Environments/Env_Harbor_Day.png") },
                        new EarthAreaDefinition { areaName = "Coastal Harbor", isNight = true, backgroundSprite = LoadSprite("Assets/Sprites/Arcade/Environments/Env_Harbor_Night.png") }
                    });
                }
            }

            GameObject gmGo = new GameObject("GameManager");
            gmGo.AddComponent<GameManager>();
            CreateSoundManager();

            GameObject spawnerGo = new GameObject("WaveSpawner");
            WaveSpawner spawner = spawnerGo.AddComponent<WaveSpawner>();
            SerializedObject spawnerSo = new SerializedObject(spawner);
            spawnerSo.FindProperty("alienPrefab").objectReferenceValue = alienPrefab.GetComponent<AlienEnemy>();
            spawnerSo.FindProperty("ufoPrefab").objectReferenceValue = ufoPrefab.GetComponent<UfoEnemy>();
            spawnerSo.FindProperty("bossPrefab").objectReferenceValue = bossPrefab.GetComponent<BossController>();
            spawnerSo.FindProperty("obstaclePrefab").objectReferenceValue = obstaclePrefab.GetComponent<Obstacle>();
            spawnerSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject playerGo = new GameObject(isSpace ? "HeroSpacecraft" : "Hero");
            playerGo.transform.position = new Vector3(0f, -3.4f, 0f);
            SpriteRenderer sr = playerGo.AddComponent<SpriteRenderer>();
            sr.sprite = playerSprite;
            sr.sortingOrder = 3;
            NormalizeSpriteScale(playerGo, playerSprite, isSpace ? 1.4f : 1.25f);

            // Attach shoulder pivot with Hero's arm/hand + realistic 2D rifle (both rotate together toward aim direction)
            Transform heroGunPivot = null;
            SpriteRenderer heroGunSr = null;
            if (!isSpace && gunSkins != null && gunSkins.Length > 0 && gunSkins[0] != null)
            {
                GameObject pivotGo = new GameObject("HeroGunPivot");
                pivotGo.transform.SetParent(playerGo.transform, false);
                pivotGo.transform.localPosition = new Vector3(0.16f, 0.06f, 0f);
                pivotGo.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                heroGunPivot = pivotGo.transform;

                if (heroArmSprite != null)
                {
                    GameObject armGo = new GameObject("HeroArm");
                    armGo.transform.SetParent(pivotGo.transform, false);
                    armGo.transform.localPosition = new Vector3(0.16f, -0.02f, 0f);
                    armGo.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
                    SpriteRenderer armSr = armGo.AddComponent<SpriteRenderer>();
                    armSr.sprite = heroArmSprite;
                    armSr.sortingOrder = 4;
                }

                GameObject gunGo = new GameObject("HeroGun");
                gunGo.transform.SetParent(pivotGo.transform, false);
                gunGo.transform.localPosition = new Vector3(0.36f, 0.02f, 0f);
                gunGo.transform.localScale = new Vector3(0.42f, 0.42f, 1f);
                heroGunSr = gunGo.AddComponent<SpriteRenderer>();
                heroGunSr.sprite = gunSkins[0];
                heroGunSr.sortingOrder = 5;
            }
            BoxCollider2D col = playerGo.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            Rigidbody2D rb = playerGo.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;

            WeaponSystem ws = playerGo.AddComponent<WeaponSystem>();
            SerializedObject wsSo = new SerializedObject(ws);
            wsSo.FindProperty("projectilePrefab").objectReferenceValue = projPrefab.GetComponent<Projectile>();
            if (heroGunSr != null)
                wsSo.FindProperty("heroGunRenderer").objectReferenceValue = heroGunSr;
            if (gunSkins != null && gunSkins.Length > 0)
            {
                SerializedProperty skinsProp = wsSo.FindProperty("weaponSkins");
                skinsProp.arraySize = gunSkins.Length;
                for (int i = 0; i < gunSkins.Length; i++)
                    skinsProp.GetArrayElementAtIndex(i).objectReferenceValue = gunSkins[i];
            }
            wsSo.ApplyModifiedPropertiesWithoutUndo();

            // Attach Hero Legs (walk with A/D) and Thruster Suit (appears when flying with W, disappears on Earth)
            Transform leftLegTr = null;
            Transform rightLegTr = null;
            GameObject thrusterSuitGo = null;
            if (!isSpace)
            {
                if (heroLegSprite != null)
                {
                    leftLegTr = CreateHeroLeg(playerGo.transform, "LeftLeg", heroLegSprite, new Vector3(-0.11f, -0.24f, 0f));
                    rightLegTr = CreateHeroLeg(playerGo.transform, "RightLeg", heroLegSprite, new Vector3(0.11f, -0.24f, 0f));
                }

                if (heroThrusterSprite != null)
                {
                    thrusterSuitGo = new GameObject("HeroThrusterSuit");
                    thrusterSuitGo.transform.SetParent(playerGo.transform, false);
                    thrusterSuitGo.transform.localPosition = Vector3.zero;
                    SpriteRenderer tsSr = thrusterSuitGo.AddComponent<SpriteRenderer>();
                    tsSr.sprite = heroThrusterSprite;
                    tsSr.sortingOrder = 2;
                    thrusterSuitGo.SetActive(false);
                }
            }

            if (isSpace)
            {
                playerGo.AddComponent<SpacecraftController>();
            }
            else
            {
                HeroController hc = playerGo.AddComponent<HeroController>();
                SerializedObject hcSo = new SerializedObject(hc);
                if (heroGunPivot != null)
                    hcSo.FindProperty("heroGunTransform").objectReferenceValue = heroGunPivot;
                if (leftLegTr != null)
                    hcSo.FindProperty("leftLegTransform").objectReferenceValue = leftLegTr;
                if (rightLegTr != null)
                    hcSo.FindProperty("rightLegTransform").objectReferenceValue = rightLegTr;
                if (thrusterSuitGo != null)
                    hcSo.FindProperty("thrusterSuitObject").objectReferenceValue = thrusterSuitGo;
                hcSo.ApplyModifiedPropertiesWithoutUndo();
            }

            BuildBattleHUD(sceneName, isSpace, gearIconSprite);
            EditorSceneManager.SaveScene(scene, $"{SceneDir}/{sceneName}.unity");
        }

        private static Transform CreateHeroLeg(Transform parent, string name, Sprite legSprite, Vector3 hipPos)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = hipPos;

            GameObject spriteGo = new GameObject("LegSprite");
            spriteGo.transform.SetParent(pivot.transform, false);
            spriteGo.transform.localPosition = new Vector3(0f, -0.18f, 0f);
            SpriteRenderer sr = spriteGo.AddComponent<SpriteRenderer>();
            sr.sprite = legSprite;
            sr.sortingOrder = 2;
            return pivot.transform;
        }

        private static void BuildBattleHUD(string sceneName, bool isSpace, Sprite gearIconSprite)
        {
            GameObject canvasGo = CreateCanvas();
            GameHUD hud = canvasGo.AddComponent<GameHUD>();

            // Compact Top-Left Corner: Level, Area, Hero Health Bar
            Text levelText = CreateUIText(canvasGo.transform, "LevelText", isSpace ? "FINAL SPACE - LVL 100" : "LVL 1/100", Vector2.zero, new Vector2(210f, 24f), 15, TextAnchor.MiddleLeft);
            SetCornerAnchor(levelText.rectTransform, new Vector2(0f, 1f), new Vector2(14f, -12f));

            Text areaText = CreateUIText(canvasGo.transform, "AreaText", isSpace ? "DEEP SPACE ORBIT" : "AREA 1: METRO CITY (DAY)", Vector2.zero, new Vector2(240f, 20f), 12, TextAnchor.MiddleLeft);
            SetCornerAnchor(areaText.rectTransform, new Vector2(0f, 1f), new Vector2(14f, -34f));

            Slider heroBar = CreateUISlider(canvasGo.transform, "HeroHealthBar", Vector2.zero, new Vector2(145f, 11f), new Color(0.2f, 0.85f, 0.4f));
            SetCornerAnchor(heroBar.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(14f, -56f));

            // Compact Top-Right Corner: Gear Pause Button, Credits, Earth Integrity Bar
            Button pauseBtn = CreateUIButton(canvasGo.transform, "PauseGearButton", gearIconSprite == null ? "II" : "", Vector2.zero, new Vector2(34f, 34f), new Color(0.18f, 0.22f, 0.28f, 0.9f));
            if (gearIconSprite != null)
            {
                Image pImg = pauseBtn.GetComponent<Image>();
                pImg.sprite = gearIconSprite;
                pImg.color = Color.white;
                pImg.preserveAspect = true;
            }
            SetCornerAnchor(pauseBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-14f, -12f));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(pauseBtn.onClick, hud.OnPauseClicked);

            Text creditsText = CreateUIText(canvasGo.transform, "CreditsText", "CREDITS: $0.00", Vector2.zero, new Vector2(240f, 26f), 14, TextAnchor.MiddleRight);
            creditsText.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetCornerAnchor(creditsText.rectTransform, new Vector2(1f, 1f), new Vector2(-56f, -14f));

            Slider earthBar = CreateUISlider(canvasGo.transform, "EarthIntegrityBar", Vector2.zero, new Vector2(145f, 11f), new Color(0.25f, 0.7f, 1f));
            SetCornerAnchor(earthBar.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-56f, -40f));
            if (isSpace) earthBar.gameObject.SetActive(false);

            // Pause Menu & Audio Settings Panel (Resume, Restart, Main Menu, Music & SFX Sliders)
            GameObject pausePanel = CreatePanel(canvasGo.transform, "PauseMenuPanel", new Color(0.06f, 0.09f, 0.14f, 0.94f));
            CreateUIText(pausePanel.transform, "PauseTitle", "SETTINGS & PAUSE", new Vector2(0f, 175f), new Vector2(400f, 50f), 28, TextAnchor.MiddleCenter);

            CreateUIText(pausePanel.transform, "MusicLabel", "MUSIC VOLUME", new Vector2(-120f, 115f), new Vector2(180f, 30f), 16, TextAnchor.MiddleLeft);
            Slider musicSlider = CreateUISlider(pausePanel.transform, "MusicVolumeSlider", new Vector2(90f, 115f), new Vector2(210f, 18f), new Color(0.25f, 0.75f, 1f));
            musicSlider.interactable = true;
            musicSlider.value = 0.65f;
            UnityEditor.Events.UnityEventTools.AddPersistentListener(musicSlider.onValueChanged, hud.OnMusicVolumeChanged);

            CreateUIText(pausePanel.transform, "SfxLabel", "SOUNDS VOLUME", new Vector2(-120f, 70f), new Vector2(180f, 30f), 16, TextAnchor.MiddleLeft);
            Slider sfxSlider = CreateUISlider(pausePanel.transform, "SfxVolumeSlider", new Vector2(90f, 70f), new Vector2(210f, 18f), new Color(0.25f, 0.9f, 0.45f));
            sfxSlider.interactable = true;
            sfxSlider.value = 0.85f;
            UnityEditor.Events.UnityEventTools.AddPersistentListener(sfxSlider.onValueChanged, hud.OnSfxVolumeChanged);

            Button resumeBtn = CreateUIButton(pausePanel.transform, "ResumeBtn", "RESUME", new Vector2(0f, 10f), new Vector2(220f, 42f), new Color(0.15f, 0.65f, 0.35f));
            Button restartBtn = CreateUIButton(pausePanel.transform, "RestartBtn", "RESTART", new Vector2(0f, -40f), new Vector2(220f, 42f), new Color(0.2f, 0.55f, 0.85f));
            Button feedbackBtn = CreateUIButton(pausePanel.transform, "FeedbackBtn", "FEEDBACK", new Vector2(0f, -90f), new Vector2(220f, 42f), new Color(0.55f, 0.38f, 0.78f));
            Text feedbackStatus = CreateUIText(pausePanel.transform, "FeedbackStatusText", "nexusknightgamestudio@gmail.com", new Vector2(0f, -124f), new Vector2(420f, 24f), 13, TextAnchor.MiddleCenter);
            feedbackStatus.color = new Color(0.75f, 0.88f, 1f, 0.9f);
            Button pauseMenuBtn = CreateUIButton(pausePanel.transform, "PauseMainMenuBtn", "MAIN MENU", new Vector2(0f, -162f), new Vector2(220f, 42f), new Color(0.45f, 0.45f, 0.5f));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(resumeBtn.onClick, hud.OnResumeClicked);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(restartBtn.onClick, hud.OnRetryClicked);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(feedbackBtn.onClick, hud.OnFeedbackClicked);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(pauseMenuBtn.onClick, hud.OnMainMenuClicked);
            pausePanel.SetActive(false);

            // Upgrade Shop Panel
            GameObject shopPanel = CreatePanel(canvasGo.transform, "UpgradeShopPanel", new Color(0.05f, 0.08f, 0.14f, 0.94f));
            UpgradeShopUI shopUI = shopPanel.AddComponent<UpgradeShopUI>();
            Text shopCredits = CreateUIText(shopPanel.transform, "ShopCreditsText", "AVAILABLE CREDITS: $0", new Vector2(0f, 200f), new Vector2(500f, 40f), 24, TextAnchor.MiddleCenter);

            Text[] statusTexts = new Text[5];
            Button[] actionButtons = new Button[5];
            for (int i = 0; i < 5; i++)
            {
                float y = 145f - i * 48f;
                statusTexts[i] = CreateUIText(shopPanel.transform, $"WeaponText_{i}", $"Weapon {i + 1}", new Vector2(-110f, y), new Vector2(380f, 42f), 15, TextAnchor.MiddleLeft);
                actionButtons[i] = CreateUIButton(shopPanel.transform, $"WeaponBtn_{i}", "UPGRADE / EQUIP", new Vector2(180f, y), new Vector2(180f, 38f), new Color(0.2f, 0.5f, 0.85f));
            }
            Text armorTxt = CreateUIText(shopPanel.transform, "ArmorText", "Hero Armor Suit", new Vector2(-110f, -100f), new Vector2(380f, 40f), 15, TextAnchor.MiddleLeft);
            Button armorBtn = CreateUIButton(shopPanel.transform, "ArmorBtn", "UPGRADE ARMOR", new Vector2(180f, -100f), new Vector2(180f, 38f), new Color(0.55f, 0.35f, 0.8f));
            Text speedTxt = CreateUIText(shopPanel.transform, "SpeedText", "Thruster Mobility", new Vector2(-110f, -148f), new Vector2(380f, 40f), 15, TextAnchor.MiddleLeft);
            Button speedBtn = CreateUIButton(shopPanel.transform, "SpeedBtn", "UPGRADE SPEED", new Vector2(180f, -148f), new Vector2(180f, 38f), new Color(0.55f, 0.35f, 0.8f));

            Button nextLvlBtn = CreateUIButton(shopPanel.transform, "ContinueNextLevelBtn", "NEXT LEVEL >>", new Vector2(0f, -215f), new Vector2(260f, 46f), new Color(0.15f, 0.7f, 0.35f));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(nextLvlBtn.onClick, shopUI.OnContinueToNextLevel);

            SerializedObject shopSo = new SerializedObject(shopUI);
            shopSo.FindProperty("creditsHeaderText").objectReferenceValue = shopCredits;
            shopSo.FindProperty("armorStatusText").objectReferenceValue = armorTxt;
            shopSo.FindProperty("armorUpgradeButton").objectReferenceValue = armorBtn;
            shopSo.FindProperty("speedStatusText").objectReferenceValue = speedTxt;
            shopSo.FindProperty("speedUpgradeButton").objectReferenceValue = speedBtn;
            SerializedProperty textsProp = shopSo.FindProperty("weaponStatusTexts");
            SerializedProperty btnsProp = shopSo.FindProperty("weaponActionButtons");
            textsProp.arraySize = 5;
            btnsProp.arraySize = 5;
            for (int i = 0; i < 5; i++)
            {
                textsProp.GetArrayElementAtIndex(i).objectReferenceValue = statusTexts[i];
                btnsProp.GetArrayElementAtIndex(i).objectReferenceValue = actionButtons[i];
            }
            shopSo.ApplyModifiedPropertiesWithoutUndo();
            shopPanel.SetActive(false);

            // Game Over Panel
            GameObject gameOverPanel = CreatePanel(canvasGo.transform, "GameOverPanel", new Color(0.18f, 0.03f, 0.03f, 0.92f));
            CreateUIText(gameOverPanel.transform, "GameOverTitle", "EARTH FALLEN - GAME OVER", new Vector2(0f, 60f), new Vector2(560f, 60f), 32, TextAnchor.MiddleCenter);
            Button retryBtn = CreateUIButton(gameOverPanel.transform, "RetryBtn", "RETRY LEVEL", new Vector2(-120f, -40f), new Vector2(200f, 50f), new Color(0.2f, 0.6f, 0.85f));
            Button menuBtn = CreateUIButton(gameOverPanel.transform, "MenuBtn", "MAIN MENU", new Vector2(120f, -40f), new Vector2(200f, 50f), new Color(0.45f, 0.45f, 0.5f));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(retryBtn.onClick, hud.OnRetryClicked);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(menuBtn.onClick, hud.OnMainMenuClicked);
            gameOverPanel.SetActive(false);

            // Victory Panel (Level 100)
            GameObject victoryPanel = CreatePanel(canvasGo.transform, "VictoryPanel", new Color(0.03f, 0.16f, 0.12f, 0.94f));
            CreateUIText(victoryPanel.transform, "VictoryTitle", "LEVEL 100 COMPLETE - EARTH SAVED!", new Vector2(0f, 60f), new Vector2(640f, 60f), 30, TextAnchor.MiddleCenter);
            Button winMenuBtn = CreateUIButton(victoryPanel.transform, "WinMenuBtn", "RETURN TO MENU", new Vector2(0f, -40f), new Vector2(240f, 52f), new Color(0.15f, 0.7f, 0.35f));
            UnityEditor.Events.UnityEventTools.AddPersistentListener(winMenuBtn.onClick, hud.OnMainMenuClicked);
            victoryPanel.SetActive(false);

            SerializedObject hudSo = new SerializedObject(hud);
            hudSo.FindProperty("levelText").objectReferenceValue = levelText;
            hudSo.FindProperty("areaText").objectReferenceValue = areaText;
            hudSo.FindProperty("creditsText").objectReferenceValue = creditsText;
            hudSo.FindProperty("earthIntegrityBar").objectReferenceValue = earthBar;
            hudSo.FindProperty("heroHealthBar").objectReferenceValue = heroBar;
            hudSo.FindProperty("upgradeShopPanel").objectReferenceValue = shopPanel;
            hudSo.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;
            hudSo.FindProperty("victoryPanel").objectReferenceValue = victoryPanel;
            hudSo.FindProperty("pauseMenuPanel").objectReferenceValue = pausePanel;
            hudSo.FindProperty("musicVolumeSlider").objectReferenceValue = musicSlider;
            hudSo.FindProperty("sfxVolumeSlider").objectReferenceValue = sfxSlider;
            hudSo.FindProperty("feedbackStatusText").objectReferenceValue = feedbackStatus;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            BuildMobileTouchControls(canvasGo.transform, isSpace);
        }

        private static void BuildMobileTouchControls(Transform canvasTransform, bool isSpace)
        {
            GameObject touchRoot = new GameObject("MobileTouchControls");
            touchRoot.transform.SetParent(canvasTransform, false);
            RectTransform rootRt = touchRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            MobileTouchControls mtc = touchRoot.AddComponent<MobileTouchControls>();

            // Bottom-Left Virtual Joystick
            RectTransform joyBase = CreateUIImage(touchRoot.transform, "JoystickBase", AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"), Vector2.zero, new Vector2(130f, 130f));
            joyBase.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.22f);
            SetCornerAnchor(joyBase, new Vector2(0f, 0f), new Vector2(36f, 36f));

            RectTransform joyKnob = CreateUIImage(joyBase, "JoystickKnob", AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"), Vector2.zero, new Vector2(56f, 56f));
            joyKnob.GetComponent<Image>().color = new Color(0.3f, 0.85f, 1f, 0.65f);

            // Bottom-Right Fire Button
            RectTransform fireBtn = CreateUIImage(touchRoot.transform, "TouchFireButton", AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"), Vector2.zero, new Vector2(105f, 105f));
            fireBtn.GetComponent<Image>().color = new Color(1f, 0.3f, 0.25f, 0.55f);
            SetCornerAnchor(fireBtn, new Vector2(1f, 0f), new Vector2(-36f, 36f));
            CreateUIText(fireBtn, "FireLabel", "FIRE", Vector2.zero, new Vector2(90f, 40f), 18, TextAnchor.MiddleCenter);

            GameObject boostGo = null;
            if (isSpace)
            {
                RectTransform boostBtn = CreateUIImage(touchRoot.transform, "TouchBoostButton", AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"), Vector2.zero, new Vector2(78f, 78f));
                boostBtn.GetComponent<Image>().color = new Color(0.25f, 0.8f, 1f, 0.55f);
                SetCornerAnchor(boostBtn, new Vector2(1f, 0f), new Vector2(-155f, 44f));
                CreateUIText(boostBtn, "BoostLabel", "BOOST", Vector2.zero, new Vector2(74f, 30f), 13, TextAnchor.MiddleCenter);
                boostGo = boostBtn.gameObject;
            }

            SerializedObject mtcSo = new SerializedObject(mtc);
            mtcSo.FindProperty("joystickBase").objectReferenceValue = joyBase;
            mtcSo.FindProperty("joystickKnob").objectReferenceValue = joyKnob;
            mtcSo.FindProperty("fireButtonGo").objectReferenceValue = fireBtn.gameObject;
            if (boostGo != null)
                mtcSo.FindProperty("boostButtonGo").objectReferenceValue = boostGo;
            mtcSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateSoundManager()
        {
            GameObject smGo = new GameObject("SoundManager");
            SoundManager sm = smGo.AddComponent<SoundManager>();
            SerializedObject so = new SerializedObject(sm);
            so.FindProperty("gameplayActionMusic").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/gameplay-metal-music.mp3");
            so.FindProperty("machineGunClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/machine-gun-01.mp3");
            so.FindProperty("gunCockingClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/gun-cocking-03.mp3");
            so.FindProperty("triggerClickClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/gun-trigger-click-01.mp3");
            so.FindProperty("shellFallClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/empty-bullet-shell-fall-01.mp3");
            so.FindProperty("alienClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/alien.mp3");
            so.FindProperty("ufoClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/ufo-sound.mp3");
            so.FindProperty("bossClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/boss_sound.mp3");
            so.FindProperty("milestoneBossClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/lv50_lv100_boss_sound.mp3");
            so.FindProperty("bombBlastClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/bomb-blast.mp3");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetCornerAnchor(RectTransform rt, Vector2 corner, Vector2 anchoredPos)
        {
            rt.anchorMin = corner;
            rt.anchorMax = corner;
            rt.pivot = corner;
            rt.anchoredPosition = anchoredPos;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        private static GameObject CreateCanvas()
        {
            GameObject canvasGo = new GameObject("Canvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            return canvasGo;
        }

        private static GameObject CreatePanel(Transform parent, string name, Color bgColor)
        {
            GameObject panel = new GameObject(name);
            panel.transform.SetParent(parent, false);
            Image img = panel.AddComponent<Image>();
            img.color = bgColor;
            RectTransform rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(80f, 50f);
            rt.offsetMax = new Vector2(-80f, -50f);
            return panel;
        }

        private static RectTransform CreateUIImage(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private static Text CreateUIText(Transform parent, string name, string content, Vector2 pos, Vector2 size, int fontSize, TextAnchor anchor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text txt = go.AddComponent<Text>();
            txt.text = content;
            txt.font = GetUIFont();
            txt.fontSize = fontSize;
            txt.alignment = anchor;
            txt.color = Color.white;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return txt;
        }

        private static Button CreateUIButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgColor)
        {
            RectTransform rt = CreateUIImage(parent, name, null, pos, size);
            rt.GetComponent<Image>().color = bgColor;
            Button btn = rt.gameObject.AddComponent<Button>();
            CreateUIText(rt, "Label", label, Vector2.zero, size, 18, TextAnchor.MiddleCenter);
            return btn;
        }

        private static Slider CreateUISlider(Transform parent, string name, Vector2 pos, Vector2 size, Color fillColor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image bg = go.AddComponent<Image>();
            bg.color = new Color(0.15f, 0.15f, 0.15f, 0.85f);

            GameObject fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(go.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = Vector2.zero;
            faRt.anchorMax = Vector2.one;
            faRt.offsetMin = Vector2.zero;
            faRt.offsetMax = Vector2.zero;

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            Image fillImg = fill.AddComponent<Image>();
            fillImg.color = fillColor;
            RectTransform fRt = fill.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;

            Slider slider = go.AddComponent<Slider>();
            slider.fillRect = fRt;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            slider.interactable = false;
            return slider;
        }
    }
}
#endif
