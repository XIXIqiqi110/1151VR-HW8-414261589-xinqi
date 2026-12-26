#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Unity 6000.2.14f1 自動建置與開啟場景腳本：
/// - 首次開啟專案時自動設定全部 16 張 2D Sprite 匯入格式
/// - 以 Unity 原生 API 產生 Walk.anim、cat.controller、GameScene.unity 與 ClearScene.unity
/// - 自動註冊 Build Settings 並立即開啟 GameScene.unity（避免停留在空白藍色 Untitled 場景）
/// </summary>
[InitializeOnLoad]
public static class ClimbCloudAutoSetup
{
    private const string MarkerPath = "Library/ClimbCloudSetupDone_v3.txt";
    private const string GameScenePath = "Assets/Scenes/GameScene.unity";
    private const string ClearScenePath = "Assets/Scenes/ClearScene.unity";

    static ClimbCloudAutoSetup()
    {
        EditorApplication.delayCall += RunAutoSetupIfNeeded;
    }

    private static void RunAutoSetupIfNeeded()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        if (!File.Exists(MarkerPath))
        {
            RebuildAndOpenGameScene();
            return;
        }

        // 若開啟專案時停留在空白的 Untitled 場景，自動切換開啟 GameScene
        Scene active = SceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(active.path) && File.Exists(GameScenePath))
        {
            EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        }
    }

    [MenuItem("Tools/ClimbCloud/Rebuild & Open GameScene")]
    public static void RebuildAndOpenGameScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        EnsureFolder("Assets", "Animations");
        EnsureFolder("Assets", "Scenes");
        EnsureSpritesImported();

        Sprite cat1 = LoadSprite("cat_walk1");
        Sprite cat2 = LoadSprite("cat_walk2");
        Sprite cat3 = LoadSprite("cat_walk3");
        Sprite cloudSprite = LoadSprite("cloud");
        Sprite meteorSprite = LoadSprite("meteor");
        Sprite hailSprite = LoadSprite("hail");
        Sprite moonSurfaceSprite = LoadSprite("moon_surface");
        Sprite bossSprite = LoadSprite("boss_moon");
        Sprite bossOrbSprite = LoadSprite("boss_orb");
        Sprite alienSprite = LoadSprite("alien_ufo");
        Sprite alienBeamSprite = LoadSprite("alien_beam");
        Sprite groundHillsSprite = LoadSprite("ground_hills");
        Sprite fogSpotlightSprite = LoadSprite("fog_spotlight");
        Sprite clearBgSprite = LoadSprite("clear_bg");

        if (cat1 == null || cloudSprite == null)
        {
            // 素材尚未完全匯入完成，下一個 Editor frame 重試
            EditorApplication.delayCall += RunAutoSetupIfNeeded;
            return;
        }

        // 1. 原生建置 cat_walk1 ~ cat_walk3 走路動畫與 Animator Controller
        AnimatorController catController = BuildCatAnimator(cat1, cat2, cat3);

        // 2. 原生建置 ClearScene.unity
        Scene clearScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.position = new Vector3(0f, 0f, -10f);
            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.08f, 0.20f, 1f);
            camObj.AddComponent<AudioListener>();
            camObj.AddComponent<ProceduralAudio>();

            GameObject bgObj = new GameObject("ClearScreenVisual");
            bgObj.transform.position = Vector3.zero;
            bgObj.transform.localScale = new Vector3(1.4f, 1.4f, 1f);
            SpriteRenderer bsr = bgObj.AddComponent<SpriteRenderer>();
            bsr.sprite = clearBgSprite;
            bsr.sortingOrder = 0;

            GameObject dirObj = new GameObject("ClearDirector");
            dirObj.AddComponent<ClearDirector>();
        }
        EditorSceneManager.SaveScene(clearScene, ClearScenePath);

        // 3. 原生建置 GameScene.unity（與網頁版 1:1 對應）
        Scene gameScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        {
            // Main Camera
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.position = new Vector3(0f, -2f, -10f);
            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.36f, 0.71f, 0.93f, 1f);
            camObj.AddComponent<AudioListener>();
            CameraController camCtrl = camObj.AddComponent<CameraController>();
            camCtrl.surfaceColor = new Color(0.36f, 0.71f, 0.93f, 1f);
            camCtrl.twilightColor = new Color(0.10f, 0.18f, 0.40f, 1f);
            camCtrl.spaceColor = new Color(0.02f, 0.03f, 0.08f, 1f);
            camObj.AddComponent<ProceduralAudio>();

            // GameDirector (InfiniteClimbManager)
            GameObject dirObj = new GameObject("GameDirector");
            InfiniteClimbManager mgr = dirObj.AddComponent<InfiniteClimbManager>();
            mgr.endlessMode = false;
            mgr.bossAltitude = 65f;
            mgr.bossMaxHp = 5;
            mgr.enableDisappearingClouds = true;
            mgr.enableWeatherEvents = true;
            mgr.cloudSprite = cloudSprite;
            mgr.meteorSprite = meteorSprite;
            mgr.hailSprite = hailSprite;
            mgr.moonSurfaceSprite = moonSurfaceSprite;
            mgr.bossSprite = bossSprite;
            mgr.bossOrbSprite = bossOrbSprite;
            mgr.alienSprite = alienSprite;
            mgr.alienBeamSprite = alienBeamSprite;
            mgr.groundHillsSprite = groundHillsSprite;
            mgr.fogSpotlightSprite = fogSpotlightSprite;

            // GroundHills 地表陽光山丘背景
            GameObject hillsObj = new GameObject("GroundHills");
            hillsObj.transform.position = new Vector3(0f, -4.25f, 1.5f);
            hillsObj.transform.localScale = new Vector3(1.1f, 1.1f, 1f);
            SpriteRenderer hsr = hillsObj.AddComponent<SpriteRenderer>();
            hsr.sprite = groundHillsSprite;
            hsr.sortingOrder = -5;

            // Player Cat
            GameObject catObj = new GameObject("cat");
            catObj.tag = "Player";
            catObj.transform.position = new Vector3(0f, -2f, 0f);
            SpriteRenderer csr = catObj.AddComponent<SpriteRenderer>();
            csr.sprite = cat1;
            csr.sortingOrder = 5;

            Rigidbody2D rb = catObj.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.mass = 1f;
            rb.gravityScale = 3f;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            CircleCollider2D col = catObj.AddComponent<CircleCollider2D>();
            col.offset = new Vector2(0f, -0.06f);
            col.radius = 0.46f;

            Animator anim = catObj.AddComponent<Animator>();
            anim.runtimeAnimatorController = catController;

            PlayerController pc = catObj.AddComponent<PlayerController>();
            pc.jumpForce = 13.8f;
            pc.walkForce = 40f;
            pc.maxWalkSpeed = 4.8f;

            // 起始雲朵平台
        CreateStarterCloud("cloud_0", 0f, -3.2f, 1.5f, cloudSprite);
        CreateStarterCloud("cloud_1", 2f, -1.35f, 1.05f, cloudSprite);
        CreateStarterCloud("cloud_2", -0.5f, 0.55f, 1.05f, cloudSprite);
        CreateStarterCloud("cloud_3", -2.4f, 2.4f, 1f, cloudSprite);
        CreateStarterCloud("cloud_4", -0.1f, 4.3f, 1f, cloudSprite);
        CreateStarterCloud("cloud_5", 2.2f, 6.15f, 1f, cloudSprite);
        }
        EditorSceneManager.SaveScene(gameScene, GameScenePath);

        // 4. 註冊 Build Settings 並開啟 GameScene
        EnsureScenesInBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Directory.CreateDirectory("Library");
        File.WriteAllText(MarkerPath, "OK");

        EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        Debug.Log("[ClimbCloud] 已針對 Unity 6000.2.14f1 完成場景、動畫與素材自動建置，並開啟 GameScene.unity！直接按下 Play 即可遊玩。");
    }

    private static void CreateStarterCloud(string name, float x, float y, float scaleX, Sprite cloudSprite)
    {
        GameObject cloud = new GameObject(name);
        cloud.transform.position = new Vector3(x, y, 0f);
        cloud.transform.localScale = new Vector3(scaleX, 1f, 1f);

        SpriteRenderer sr = cloud.AddComponent<SpriteRenderer>();
        sr.sprite = cloudSprite;
        sr.sortingOrder = 0;

        Rigidbody2D rb = cloud.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Static;

        BoxCollider2D col = cloud.AddComponent<BoxCollider2D>();
        col.offset = new Vector2(0f, -0.02f);
        col.size = new Vector2(2.15f, 0.46f);
        col.usedByEffector = true;

        PlatformEffector2D eff = cloud.AddComponent<PlatformEffector2D>();
        eff.useOneWay = true;
        eff.surfaceArc = 180f;
    }

    private static AnimatorController BuildCatAnimator(Sprite cat1, Sprite cat2, Sprite cat3)
    {
        string animPath = "Assets/Animations/Walk.anim";
        string ctrlPath = "Assets/Animations/cat.controller";

        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(animPath) != null)
            AssetDatabase.DeleteAsset(animPath);
        if (AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ctrlPath) != null)
            AssetDatabase.DeleteAsset(ctrlPath);

        AnimationClip walkClip = new AnimationClip();
        walkClip.frameRate = 60f;
        EditorCurveBinding binding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = "",
            propertyName = "m_Sprite"
        };
        ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[]
        {
            new ObjectReferenceKeyframe { time = 0.00f, value = cat1 },
            new ObjectReferenceKeyframe { time = 0.12f, value = cat2 ?? cat1 },
            new ObjectReferenceKeyframe { time = 0.24f, value = cat3 ?? cat1 },
            new ObjectReferenceKeyframe { time = 0.36f, value = cat2 ?? cat1 },
            new ObjectReferenceKeyframe { time = 0.48f, value = cat1 }
        };
        AnimationUtility.SetObjectReferenceCurve(walkClip, binding, keys);

        AnimationClipSettings clipSettings = AnimationUtility.GetAnimationClipSettings(walkClip);
        clipSettings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(walkClip, clipSettings);

        AssetDatabase.CreateAsset(walkClip, animPath);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        AnimatorState walkState = controller.layers[0].stateMachine.AddState("Walk");
        walkState.motion = walkClip;
        controller.layers[0].stateMachine.defaultState = walkState;

        return controller;
    }

    private static Sprite LoadSprite(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Sprites/{name}.png");
    }

    private static void EnsureFolder(string parent, string child)
    {
        if (!AssetDatabase.IsValidFolder($"{parent}/{child}"))
        {
            AssetDatabase.CreateFolder(parent, child);
        }
    }

    public static void EnsureScenesInBuildSettings()
    {
        var updated = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(GameScenePath, true),
            new EditorBuildSettingsScene(ClearScenePath, true)
        };
        EditorBuildSettings.scenes = updated.ToArray();
    }

    private static void EnsureSpritesImported()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Sprites" });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;

            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                dirty = true;
            }
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                dirty = true;
            }
            if (!Mathf.Approximately(importer.spritePixelsPerUnit, 100f))
            {
                importer.spritePixelsPerUnit = 100f;
                dirty = true;
            }
            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                dirty = true;
            }
            if (dirty)
            {
                importer.SaveAndReimport();
            }
        }
    }
}
#endif
