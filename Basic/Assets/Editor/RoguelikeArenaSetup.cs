#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

public class RoguelikeArenaSetup : EditorWindow
{
    [MenuItem("Tools/2D Skill Effects/Setup Complete Roguelike Battle Scene")]
    public static void SetupBattleScene()
    {
        string folderPath = "Assets/SkillEffects2D";
        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            EditorUtility.DisplayDialog("경고", "먼저 'Generate All Prefabs'와 'Generate Line Effects'를 실행하여 이펙트 프리팹을 생성해 주세요!", "확인");
            return;
        }

        // 1. 공용 도형 스프라이트 생성
        Sprite squareSprite = CreateProceduralSprite(folderPath + "/SquareSprite.png", false);
        Sprite circleSprite = CreateProceduralSprite(folderPath + "/CircleSprite.png", true);

        // 2. 메인 카메라 세팅
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 7.5f;
        cam.backgroundColor = new Color(0.08f, 0.09f, 0.13f);
        cam.transform.position = new Vector3(0f, 0f, -10f);

        // 3. 아레나 배경
        CreateArenaBackground(squareSprite);

        // 4. 적 프리팹 생성 (확실히 움직이도록 Rigidbody2D 및 LinearDamping 최적화)
        GameObject enemyPrefab = CreateEnemyPrefab(folderPath, squareSprite);

        if (enemyPrefab == null || enemyPrefab.GetComponent<EnemyAI2D>() == null)
        {
            Debug.LogError("Enemy_Slime prefab has no EnemyAI2D. Check EnemyAI2D.cs and compile errors.");
            return;
        }

        // 5. 플레이어 생성 (마우스 에임 따라가는 검 & 조준 커서 포함)
        PlayerCombat2D player = CreatePlayerObject(folderPath, circleSprite, squareSprite);

        // 6. UI 캔버스(3택 카드 UI 포함) & EventSystem & 게임 매니저 생성
        EnsureEventSystem();
        RoguelikeGameManager gm = CreateGameManagerAndUI(player, enemyPrefab, folderPath);

        // 카메라 추적 컴포넌트 연결
        CameraFollow2D camFollow = cam.gameObject.GetComponent<CameraFollow2D>();
        if (camFollow == null) camFollow = cam.gameObject.AddComponent<CameraFollow2D>();
        camFollow.target = player.transform;

        Selection.activeGameObject = gm.gameObject;
        EditorUtility.DisplayDialog("세팅 완료!", "마우스 에임 근접 검 휘두르기 & 스킬 2D 로그라이크 씬이 완성되었습니다!", "확인");
    }

    private static void EnsureEventSystem()
    {
        EventSystem es = Object.FindAnyObjectByType<EventSystem>();
        if (es == null)
        {
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }
    }

    private static Sprite CreateProceduralSprite(string assetPath, bool isCircle)
    {
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (existing != null) return existing;

        int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float center = size * 0.5f;
        float radius = size * 0.48f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (!isCircle)
                {
                    tex.SetPixel(x, y, Color.white);
                }
                else
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    tex.SetPixel(x, y, dist <= radius ? Color.white : Color.clear);
                }
            }
        }
        tex.Apply();

        System.IO.File.WriteAllBytes(assetPath, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(assetPath);

        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 64;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static void CreateArenaBackground(Sprite squareSprite)
    {
        GameObject existing = GameObject.Find("ArenaEnvironment");
        if (existing != null) DestroyImmediate(existing);

        GameObject env = new GameObject("ArenaEnvironment");

        GameObject floor = new GameObject("Floor");
        floor.transform.SetParent(env.transform);
        floor.transform.localScale = new Vector3(26f, 18f, 1f);
        var srFloor = floor.AddComponent<SpriteRenderer>();
        srFloor.sprite = squareSprite;
        srFloor.color = new Color(0.12f, 0.14f, 0.19f);
        srFloor.sortingOrder = -10;

        for (int x = -12; x <= 12; x += 2)
        {
            GameObject vLine = new GameObject($"GridV_{x}");
            vLine.transform.SetParent(env.transform);
            vLine.transform.position = new Vector3(x, 0f, 0f);
            vLine.transform.localScale = new Vector3(0.04f, 18f, 1f);
            var sr = vLine.AddComponent<SpriteRenderer>();
            sr.sprite = squareSprite;
            sr.color = new Color(1f, 1f, 1f, 0.04f);
            sr.sortingOrder = -9;
        }
        for (int y = -8; y <= 8; y += 2)
        {
            GameObject hLine = new GameObject($"GridH_{y}");
            hLine.transform.SetParent(env.transform);
            hLine.transform.position = new Vector3(0f, y, 0f);
            hLine.transform.localScale = new Vector3(26f, 0.04f, 1f);
            var sr = hLine.AddComponent<SpriteRenderer>();
            sr.sprite = squareSprite;
            sr.color = new Color(1f, 1f, 1f, 0.04f);
            sr.sortingOrder = -9;
        }

        CreateWall(env.transform, squareSprite, "Wall_Top", new Vector3(0f, 9.25f, 0f), new Vector3(27f, 0.5f, 1f));
        CreateWall(env.transform, squareSprite, "Wall_Bottom", new Vector3(0f, -9.25f, 0f), new Vector3(27f, 0.5f, 1f));
        CreateWall(env.transform, squareSprite, "Wall_Left", new Vector3(-13.25f, 0f, 0f), new Vector3(0.5f, 19f, 1f));
        CreateWall(env.transform, squareSprite, "Wall_Right", new Vector3(13.25f, 0f, 0f), new Vector3(0.5f, 19f, 1f));
    }

    private static void CreateWall(Transform parent, Sprite sprite, string name, Vector3 pos, Vector3 scale)
    {
        GameObject wall = new GameObject(name);
        wall.transform.SetParent(parent);
        wall.transform.position = pos;
        wall.transform.localScale = scale;

        var sr = wall.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = new Color(0.25f, 0.3f, 0.4f);
        sr.sortingOrder = 0;

        wall.AddComponent<BoxCollider2D>();
    }

    private static GameObject CreateEnemyPrefab(string folderPath, Sprite squareSprite)
    {
        GameObject enemy = new GameObject("Enemy_Slime");
        var sr = enemy.AddComponent<SpriteRenderer>();
        sr.sprite = squareSprite;
        sr.color = new Color(0.9f, 0.25f, 0.3f);
        sr.sortingOrder = 4;

        var rb = enemy.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.linearDamping = 2f;

        var col = enemy.AddComponent<BoxCollider2D>();
        col.size = Vector2.one;

        // 적 머리 위 미니 체력바
        GameObject hpBg = new GameObject("HPBar_BG");
        hpBg.transform.SetParent(enemy.transform);
        hpBg.transform.localPosition = new Vector3(0f, 0.7f, 0f);
        hpBg.transform.localScale = new Vector3(0.9f, 0.12f, 1f);
        var srBg = hpBg.AddComponent<SpriteRenderer>();
        srBg.sprite = squareSprite;
        srBg.color = new Color(0.1f, 0.1f, 0.1f, 0.8f);
        srBg.sortingOrder = 6;

        GameObject hpFill = new GameObject("HPBar_Fill");
        hpFill.transform.SetParent(hpBg.transform);
        hpFill.transform.localPosition = Vector3.zero;
        hpFill.transform.localScale = Vector3.one;
        var srFill = hpFill.AddComponent<SpriteRenderer>();
        srFill.sprite = squareSprite;
        srFill.color = new Color(1f, 0.3f, 0.3f);
        srFill.sortingOrder = 7;

        EnemyAI2D ai = enemy.AddComponent<EnemyAI2D>();
        ai.hpBarFill = hpFill.transform;
        ai.hitEffectPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(folderPath + "/FX_EnemyHit.prefab");
        ai.destroyEffectPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(folderPath + "/FX_EnemyDestroy.prefab");
        ai.enemyAttackSlashPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(folderPath + "/FX_MeleeSlash.prefab");
        ai.enemyAimWarningPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(folderPath + "/FX_Line_AimWarning.prefab");

        string prefabPath = folderPath + "/Enemy_Slime.prefab";
        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(enemy, prefabPath);
        DestroyImmediate(enemy);
        return savedPrefab;
    }

    private static PlayerCombat2D CreatePlayerObject(string folderPath, Sprite circleSprite, Sprite squareSprite)
    {
        GameObject existing = GameObject.Find("Player");
        if (existing != null) DestroyImmediate(existing);

        GameObject player = new GameObject("Player");
        player.tag = "Player";
        player.transform.position = Vector3.zero;

        var sr = player.AddComponent<SpriteRenderer>();
        sr.sprite = circleSprite;
        sr.color = new Color(0.25f, 0.75f, 1f);
        sr.sortingOrder = 5;

        var rb = player.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.linearDamping = 5f;

        var col = player.AddComponent<CircleCollider2D>();
        col.radius = 0.45f;

        // 마우스 방향을 따라 회전하는 무기 피벗(Pivot) 및 시각적 검(Sword) 생성
        GameObject weaponPivot = new GameObject("WeaponPivot");
        weaponPivot.transform.SetParent(player.transform);
        weaponPivot.transform.localPosition = Vector3.zero;

        GameObject swordVisual = new GameObject("SwordBlade");
        swordVisual.transform.SetParent(weaponPivot.transform);
        swordVisual.transform.localPosition = new Vector3(0.85f, 0f, 0f);
        swordVisual.transform.localScale = new Vector3(1.1f, 0.18f, 1f);
        var srSword = swordVisual.AddComponent<SpriteRenderer>();
        srSword.sprite = squareSprite;
        srSword.color = new Color(0.9f, 0.95f, 1f);
        srSword.sortingOrder = 6;

        // 검 손잡이(코등이) 디테일
        GameObject hilt = new GameObject("SwordHilt");
        hilt.transform.SetParent(weaponPivot.transform);
        hilt.transform.localPosition = new Vector3(0.45f, 0f, 0f);
        hilt.transform.localScale = new Vector3(0.12f, 0.45f, 1f);
        var srHilt = hilt.AddComponent<SpriteRenderer>();
        srHilt.sprite = squareSprite;
        srHilt.color = new Color(1f, 0.75f, 0.2f);
        srHilt.sortingOrder = 7;

        // 마우스 조준점(Crosshair) 표시기
        GameObject existingAim = GameObject.Find("MouseAimIndicator");
        if (existingAim != null) DestroyImmediate(existingAim);

        GameObject aimIndicator = new GameObject("MouseAimIndicator");
        aimIndicator.transform.localScale = new Vector3(0.35f, 0.35f, 1f);
        var srAim = aimIndicator.AddComponent<SpriteRenderer>();
        srAim.sprite = circleSprite;
        srAim.color = new Color(1f, 0.9f, 0.2f, 0.75f);
        srAim.sortingOrder = 15;

        PlayerCombat2D combat = player.AddComponent<PlayerCombat2D>();
        combat.weaponPivot = weaponPivot.transform;
        combat.aimIndicator = aimIndicator.transform;
        combat.playerHitPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(folderPath + "/FX_PlayerHit.prefab");
        combat.meleeSlashPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(folderPath + "/FX_MeleeSlash.prefab");
        combat.magicProjectilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(folderPath + "/FX_MagicProjectile.prefab");
        combat.aoeExplosionPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(folderPath + "/FX_AoE_Explosion.prefab");
        combat.buffEffectPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(folderPath + "/FX_BuffEffect.prefab");
        combat.lightningPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(folderPath + "/FX_Line_Lightning.prefab");

        return combat;
    }

    private static RoguelikeGameManager CreateGameManagerAndUI(PlayerCombat2D player, GameObject enemyPrefab, string folderPath)
    {
        GameObject existingGM = GameObject.Find("RoguelikeGameManager");
        if (existingGM != null) DestroyImmediate(existingGM);

        GameObject gmGo = new GameObject("RoguelikeGameManager");
        RoguelikeGameManager gm = gmGo.AddComponent<RoguelikeGameManager>();
        gm.player = player;
        gm.enemyPrefab = enemyPrefab;
        gm.aimWarningPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(folderPath + "/FX_Line_AimWarning.prefab");

        GameObject existingCanvas = GameObject.Find("BattleHUD");
        if (existingCanvas != null) DestroyImmediate(existingCanvas);

        GameObject canvasGo = new GameObject("BattleHUD");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasGo.AddComponent<GraphicRaycaster>();

        Font defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (defaultFont == null) defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

        gm.statusText = CreateUIText(canvasGo.transform, "StatusText", defaultFont, new Vector2(20, -20), new Vector2(650, 140), TextAnchor.UpperLeft, 26);
        gm.waveBannerText = CreateUIText(canvasGo.transform, "WaveBannerText", defaultFont, new Vector2(0, 340), new Vector2(800, 100), TextAnchor.MiddleCenter, 44);
        RectTransform bannerRect = gm.waveBannerText.GetComponent<RectTransform>();
        bannerRect.anchorMin = new Vector2(0.5f, 0.5f);
        bannerRect.anchorMax = new Vector2(0.5f, 0.5f);
        bannerRect.pivot = new Vector2(0.5f, 0.5f);

        gm.skillGuideText = CreateUIText(canvasGo.transform, "SkillGuideText", defaultFont, new Vector2(20, 20), new Vector2(1300, 90), TextAnchor.LowerLeft, 22);
        RectTransform guideRect = gm.skillGuideText.GetComponent<RectTransform>();
        guideRect.anchorMin = new Vector2(0f, 0f);
        guideRect.anchorMax = new Vector2(0f, 0f);
        guideRect.pivot = new Vector2(0f, 0f);

        gm.gameOverText = CreateUIText(canvasGo.transform, "GameOverText", defaultFont, Vector2.zero, new Vector2(900, 220), TextAnchor.MiddleCenter, 48);
        RectTransform goRect = gm.gameOverText.GetComponent<RectTransform>();
        goRect.anchorMin = new Vector2(0.5f, 0.5f);
        goRect.anchorMax = new Vector2(0.5f, 0.5f);
        goRect.pivot = new Vector2(0.5f, 0.5f);
        gm.gameOverText.gameObject.SetActive(false);

        // 로그라이크 3택 업그레이드 카드 패널
        GameObject upgradePanel = new GameObject("UpgradeCardPanel");
        upgradePanel.transform.SetParent(canvasGo.transform, false);
        Image panelBg = upgradePanel.AddComponent<Image>();
        panelBg.color = new Color(0.05f, 0.06f, 0.1f, 0.85f);
        RectTransform panelRect = upgradePanel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        Text panelTitle = CreateUIText(upgradePanel.transform, "PanelTitle", defaultFont, new Vector2(0, 310), new Vector2(900, 80), TextAnchor.MiddleCenter, 42);
        panelTitle.text = "WAVE CLEAR! 강화를 선택하세요 (클릭 또는 1, 2, 3 키)";
        panelTitle.color = new Color(1f, 0.85f, 0.3f);
        RectTransform titleRect = panelTitle.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 0.5f);
        titleRect.anchorMax = new Vector2(0.5f, 0.5f);
        titleRect.pivot = new Vector2(0.5f, 0.5f);

        gm.upgradePanel = upgradePanel;
        gm.cardButtons = new Button[3];
        gm.cardTitleTexts = new Text[3];
        gm.cardDescTexts = new Text[3];

        float[] xOffsets = { -420f, 0f, 420f };
        for (int i = 0; i < 3; i++)
        {
            GameObject cardGo = new GameObject($"UpgradeCard_{i + 1}");
            cardGo.transform.SetParent(upgradePanel.transform, false);

            Image cardImg = cardGo.AddComponent<Image>();
            cardImg.color = new Color(0.16f, 0.19f, 0.28f, 1f);

            Button btn = cardGo.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = new Color(0.16f, 0.19f, 0.28f, 1f);
            cb.highlightedColor = new Color(0.28f, 0.35f, 0.52f, 1f);
            cb.pressedColor = new Color(0.12f, 0.14f, 0.2f, 1f);
            btn.colors = cb;

            RectTransform cardRect = cardGo.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.anchoredPosition = new Vector2(xOffsets[i], -20f);
            cardRect.sizeDelta = new Vector2(360f, 440f);

            Text cTitle = CreateUIText(cardGo.transform, "Title", defaultFont, new Vector2(0, 120), new Vector2(320, 80), TextAnchor.MiddleCenter, 30);
            cTitle.color = new Color(0.4f, 0.9f, 1f);
            RectTransform ctRect = cTitle.GetComponent<RectTransform>();
            ctRect.anchorMin = new Vector2(0.5f, 0.5f);
            ctRect.anchorMax = new Vector2(0.5f, 0.5f);
            ctRect.pivot = new Vector2(0.5f, 0.5f);

            Text cDesc = CreateUIText(cardGo.transform, "Desc", defaultFont, new Vector2(0, -30), new Vector2(310, 180), TextAnchor.MiddleCenter, 24);
            RectTransform cdRect = cDesc.GetComponent<RectTransform>();
            cdRect.anchorMin = new Vector2(0.5f, 0.5f);
            cdRect.anchorMax = new Vector2(0.5f, 0.5f);
            cdRect.pivot = new Vector2(0.5f, 0.5f);

            gm.cardButtons[i] = btn;
            gm.cardTitleTexts[i] = cTitle;
            gm.cardDescTexts[i] = cDesc;
        }

        upgradePanel.SetActive(false);
        return gm;
    }

    private static Text CreateUIText(Transform parent, string name, Font font, Vector2 anchoredPos, Vector2 size, TextAnchor anchor, int fontSize)
    {
        GameObject textGo = new GameObject(name);
        textGo.transform.SetParent(parent, false);
        Text txt = textGo.AddComponent<Text>();
        txt.font = font;
        txt.fontSize = fontSize;
        txt.color = Color.white;
        txt.alignment = anchor;

        Outline outline = textGo.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(2f, -2f);

        RectTransform rect = txt.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;

        return txt;
    }
}
#endif

