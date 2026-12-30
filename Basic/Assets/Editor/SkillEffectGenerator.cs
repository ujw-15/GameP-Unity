#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;

public class SkillEffectGenerator : EditorWindow
{
    [MenuItem("Tools/2D Skill Effects/Generate All Prefabs")]
    public static void GenerateAllPrefabs()
    {
        string folderPath = "Assets/SkillEffects2D";
        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            AssetDatabase.CreateFolder("Assets", "SkillEffects2D");
        }

        // 1. 공용 머티리얼 생성 (URP 및 Built-in 자동 호환)
        Material particleMat = CreateParticleMaterial(folderPath + "/Default2DParticleMat.mat");
        Material trailMat = CreateParticleMaterial(folderPath + "/Default2DTrailMat.mat");

        // 2. 7종 이펙트 프리팹 생성
        CreatePlayerHitEffect(folderPath, particleMat);
        CreateEnemyHitEffect(folderPath, particleMat);
        CreateEnemyDestroyEffect(folderPath, particleMat);
        CreateMeleeSlashEffect(folderPath, particleMat, trailMat);
        CreateMagicProjectileEffect(folderPath, particleMat);
        CreateAoEExplosionEffect(folderPath, particleMat);
        CreateBuffEffect(folderPath, particleMat);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("완료", "Assets/SkillEffects2D 폴더에 7종의 2D 파티클 프리팹이 생성되었습니다!", "확인");
    }

    private static Material CreateParticleMaterial(string path)
    {
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");

        Material mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
        
        // URP 파티클 부드러운 알파 블렌딩 설정
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // Transparent
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f); // Alpha

        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    private static ParticleSystem SetupBasePS(GameObject go, Material mat, int sortingOrder, bool looping = false, bool destroyOnStop = false)
    {
        ParticleSystem ps = go.GetComponent<ParticleSystem>();
        if (ps == null) ps = go.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.loop = looping;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        if (destroyOnStop) main.stopAction = ParticleSystemStopAction.Destroy;

        var emission = ps.emission;
        emission.rateOverTime = 0f;

        var shape = ps.shape;
        shape.enabled = false;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.material = mat;
        renderer.sortingOrder = sortingOrder;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;

        return ps;
    }

    private static void SaveAsPrefab(GameObject root, string folderPath, string prefabName)
    {
        string prefabPath = $"{folderPath}/{prefabName}.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
    }

    // 1. 플레이어 피격 효과 (붉은색 파편 + 섬광 + 충격파)
    private static void CreatePlayerHitEffect(string folderPath, Material mat)
    {
        GameObject root = new GameObject("FX_PlayerHit");
        var ps = SetupBasePS(root, mat, 10, false, true);
        var main = ps.main;
        main.duration = 0.25f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(8f, 15f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.25f);
        main.startColor = new Color(1.8f, 0.2f, 0.2f, 1f);
        main.gravityModifier = 1.5f;

        var emission = ps.emission;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 15) });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.1f;

        var renderer = root.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = 0.05f;
        renderer.lengthScale = 2f;

        CreateHitSubParticles(root, mat, new Color(2.5f, 0.8f, 0.8f, 1f), new Color(1.5f, 0.1f, 0.1f, 1f));
        SaveAsPrefab(root, folderPath, "FX_PlayerHit");
    }

    // 2. 적 피격 효과 (노란/흰색 파편 + 섬광 + 충격파)
    private static void CreateEnemyHitEffect(string folderPath, Material mat)
    {
        GameObject root = new GameObject("FX_EnemyHit");
        var ps = SetupBasePS(root, mat, 10, false, true);
        var main = ps.main;
        main.duration = 0.25f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(8f, 15f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.25f);
        main.startColor = new Color(2.2f, 1.8f, 0.4f, 1f);
        main.gravityModifier = 1.5f;

        var emission = ps.emission;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.1f;

        var renderer = root.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = 0.05f;
        renderer.lengthScale = 2f;

        CreateHitSubParticles(root, mat, new Color(2.8f, 2.8f, 2.2f, 1f), new Color(2.0f, 1.5f, 0.2f, 1f));
        SaveAsPrefab(root, folderPath, "FX_EnemyHit");
    }

    private static void CreateHitSubParticles(GameObject root, Material mat, Color flashColor, Color waveColor)
    {
        // 자식 1: 섬광 (Flash)
        GameObject flashGo = new GameObject("Sub_Flash");
        flashGo.transform.SetParent(root.transform, false);
        var psFlash = SetupBasePS(flashGo, mat, 11);
        var mFlash = psFlash.main;
        mFlash.duration = 0.1f;
        mFlash.startLifetime = 0.08f;
        mFlash.startSpeed = 0f;
        mFlash.startSize = 1.2f;
        mFlash.startColor = flashColor;
        psFlash.emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });

        var solFlash = psFlash.sizeOverLifetime;
        solFlash.enabled = true;
        solFlash.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        // 자식 2: 충격파 (Shockwave)
        GameObject waveGo = new GameObject("Sub_Shockwave");
        waveGo.transform.SetParent(root.transform, false);
        var psWave = SetupBasePS(waveGo, mat, 9);
        var mWave = psWave.main;
        mWave.duration = 0.2f;
        mWave.startLifetime = 0.15f;
        mWave.startSpeed = 0f;
        mWave.startSize = 1.5f;
        mWave.startColor = waveColor;
        psWave.emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });

        var solWave = psWave.sizeOverLifetime;
        solWave.enabled = true;
        solWave.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.2f, 1f, 1.2f));

        var colWave = psWave.colorOverLifetime;
        colWave.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        colWave.color = grad;
    }

    // 3. 적 파괴 효과 (큰 파편 + 중심 폭발 + 연기)
    private static void CreateEnemyDestroyEffect(string folderPath, Material mat)
    {
        GameObject root = new GameObject("FX_EnemyDestroy");
        var ps = SetupBasePS(root, mat, 10, false, true);
        var main = ps.main;
        main.duration = 0.8f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 12f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
        main.startColor = new Color(2.0f, 0.6f, 0.1f, 1f);
        main.gravityModifier = 1.0f;

        ps.emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 25) });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.2f;

        var limitVel = ps.limitVelocityOverLifetime;
        limitVel.enabled = true;
        limitVel.limit = 1f;
        limitVel.dampen = 0.15f;

        // 자식 1: 중심 폭발 (CoreBurst)
        GameObject coreGo = new GameObject("Sub_CoreBurst");
        coreGo.transform.SetParent(root.transform, false);
        var psCore = SetupBasePS(coreGo, mat, 11);
        var mCore = psCore.main;
        mCore.duration = 0.25f;
        mCore.startLifetime = 0.2f;
        mCore.startSpeed = 0f;
        mCore.startSize = 2.5f;
        mCore.startColor = new Color(2.8f, 2.0f, 0.8f, 1f);
        psCore.emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });

        var solCore = psCore.sizeOverLifetime;
        solCore.enabled = true;
        AnimationCurve coreCurve = new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.3f, 1.5f), new Keyframe(1f, 0f));
        solCore.size = new ParticleSystem.MinMaxCurve(1f, coreCurve);

        // 자식 2: 피어오르는 연기 (SmokeSoul)
        GameObject smokeGo = new GameObject("Sub_SmokeSoul");
        smokeGo.transform.SetParent(root.transform, false);
        var psSmoke = SetupBasePS(smokeGo, mat, 9);
        var mSmoke = psSmoke.main;
        mSmoke.duration = 1.0f;
        mSmoke.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.0f);
        mSmoke.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3f);
        mSmoke.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.0f);
        mSmoke.startColor = new Color(0.3f, 0.25f, 0.35f, 0.8f);
        mSmoke.gravityModifier = -0.3f;
        psSmoke.emission.SetBursts(new[] { new ParticleSystem.Burst(0.05f, 10) });

        var sSmoke = psSmoke.shape;
        sSmoke.enabled = true;
        sSmoke.shapeType = ParticleSystemShapeType.Circle;
        sSmoke.radius = 0.3f;

        var colSmoke = psSmoke.colorOverLifetime;
        colSmoke.enabled = true;
        Gradient smokeGrad = new Gradient();
        smokeGrad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.gray, 1f) },
            new[] { new GradientAlphaKey(0.7f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        colSmoke.color = smokeGrad;

        SaveAsPrefab(root, folderPath, "FX_EnemyDestroy");
    }

    // 4. 근접 검기 (초승달 Trail 궤적 + 스파크)
    private static void CreateMeleeSlashEffect(string folderPath, Material mat, Material trailMat)
    {
        GameObject root = new GameObject("FX_MeleeSlash");
        var ps = SetupBasePS(root, mat, 12, false, true);
        var main = ps.main;
        main.duration = 0.35f;
        main.startLifetime = 0.15f;
        main.startSpeed = 12f;
        main.startSize = 0.05f;
        main.startColor = new Color(1.2f, 2.2f, 3.0f, 1f);

        ps.emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.orbitalZ = 18f;

        var trails = ps.trails;
        trails.enabled = true;
        trails.lifetime = new ParticleSystem.MinMaxCurve(0.15f);
        AnimationCurve widthCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.5f, 1.2f), new Keyframe(1f, 0f));
        trails.widthOverTrail = new ParticleSystem.MinMaxCurve(1f, widthCurve);

        var renderer = root.GetComponent<ParticleSystemRenderer>();
        renderer.trailMaterial = trailMat;

        // 자식 1: 검기 스파크
        GameObject sparkGo = new GameObject("Sub_SlashSparks");
        sparkGo.transform.SetParent(root.transform, false);
        var psSpark = SetupBasePS(sparkGo, mat, 13);
        var mSpark = psSpark.main;
        mSpark.duration = 0.15f;
        mSpark.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.35f);
        mSpark.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
        mSpark.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.15f);
        mSpark.startColor = new Color(2.0f, 2.5f, 3.0f, 1f);

        var eSpark = psSpark.emission;
        eSpark.rateOverTime = 80f;

        var sSpark = psSpark.shape;
        sSpark.enabled = true;
        sSpark.shapeType = ParticleSystemShapeType.Circle;
        sSpark.radius = 0.8f;
        sSpark.arc = 160f;

        SaveAsPrefab(root, folderPath, "FX_MeleeSlash");
    }

    // 5. 마법 투사체 (코어 구체 + World 꼬리 잔상 + 주변 부유 입자)
    private static void CreateMagicProjectileEffect(string folderPath, Material mat)
    {
        GameObject root = new GameObject("FX_MagicProjectile");
        var ps = SetupBasePS(root, mat, 11, true, false);
        var main = ps.main;
        main.startLifetime = 0.2f;
        main.startSpeed = 0f;
        main.startSize = 0.6f;
        main.startColor = new Color(1.5f, 0.6f, 2.8f, 1f);

        var emission = ps.emission;
        emission.rateOverTime = 20f;

        // 자식 1: 꼬리 잔상 (World Space)
        GameObject tailGo = new GameObject("Sub_MagicTail");
        tailGo.transform.SetParent(root.transform, false);
        var psTail = SetupBasePS(tailGo, mat, 10, true, false);
        var mTail = psTail.main;
        mTail.simulationSpace = ParticleSystemSimulationSpace.World;
        mTail.startLifetime = 0.3f;
        mTail.startSpeed = 0f;
        mTail.startSize = 0.5f;
        mTail.startColor = new Color(1.2f, 0.3f, 2.2f, 0.8f);

        var eTail = psTail.emission;
        eTail.rateOverDistance = 15f;

        var solTail = psTail.sizeOverLifetime;
        solTail.enabled = true;
        solTail.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        // 자식 2: 주변 오라 입자
        GameObject auraGo = new GameObject("Sub_AuraParticles");
        auraGo.transform.SetParent(root.transform, false);
        var psAura = SetupBasePS(auraGo, mat, 12, true, false);
        var mAura = psAura.main;
        mAura.simulationSpace = ParticleSystemSimulationSpace.World;
        mAura.startLifetime = 0.4f;
        mAura.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
        mAura.startSize = 0.12f;
        mAura.startColor = new Color(2.0f, 1.2f, 3.0f, 1f);

        var eAura = psAura.emission;
        eAura.rateOverTime = 25f;

        var sAura = psAura.shape;
        sAura.enabled = true;
        sAura.shapeType = ParticleSystemShapeType.Circle;
        sAura.radius = 0.3f;

        var noiseAura = psAura.noise;
        noiseAura.enabled = true;
        noiseAura.strength = 1.5f;
        noiseAura.frequency = 2.0f;

        SaveAsPrefab(root, folderPath, "FX_MagicProjectile");
    }

    // 6. 폭발 범위기 (충격파 + 연쇄 화염구 + 바닥 잔열 + 튀어 오르는 파편)
    private static void CreateAoEExplosionEffect(string folderPath, Material mat)
    {
        GameObject root = new GameObject("FX_AoE_Explosion");
        var ps = SetupBasePS(root, mat, 9, false, true);
        var main = ps.main;
        main.duration = 1.3f;
        main.startLifetime = 0.35f;
        main.startSpeed = 0f;
        main.startSize = 5.0f;
        main.startColor = new Color(2.5f, 0.8f, 0.1f, 0.9f);

        ps.emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.1f, 1f, 1f));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient ringGrad = new Gradient();
        ringGrad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.red, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        col.color = ringGrad;

        // 자식 1: 다중 화염구
        GameObject fireGo = new GameObject("Sub_FirePillars");
        fireGo.transform.SetParent(root.transform, false);
        var psFire = SetupBasePS(fireGo, mat, 11);
        var mFire = psFire.main;
        mFire.duration = 0.6f;
        mFire.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.5f);
        mFire.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3f);
        mFire.startSize = new ParticleSystem.MinMaxCurve(1.0f, 2.0f);
        mFire.startColor = new Color(2.8f, 1.2f, 0.2f, 1f);
        psFire.emission.SetBursts(new[] {
            new ParticleSystem.Burst(0f, 15),
            new ParticleSystem.Burst(0.1f, 10)
        });

        var sFire = psFire.shape;
        sFire.enabled = true;
        sFire.shapeType = ParticleSystemShapeType.Circle;
        sFire.radius = 2.5f;

        // 자식 2: 바닥 잔열
        GameObject scorchGo = new GameObject("Sub_GroundScorch");
        scorchGo.transform.SetParent(root.transform, false);
        var psScorch = SetupBasePS(scorchGo, mat, 10);
        var mScorch = psScorch.main;
        mScorch.duration = 1.2f;
        mScorch.startLifetime = 1.2f;
        mScorch.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
        mScorch.startSize = 0.18f;
        mScorch.startColor = new Color(2.5f, 0.5f, 0.1f, 1f);
        mScorch.gravityModifier = -0.2f;
        psScorch.emission.SetBursts(new[] { new ParticleSystem.Burst(0.05f, 25) });

        var sScorch = psScorch.shape;
        sScorch.enabled = true;
        sScorch.shapeType = ParticleSystemShapeType.Circle;
        sScorch.radius = 2.5f;

        // 자식 3: 튀어 오르는 파편
        GameObject debrisGo = new GameObject("Sub_Debris");
        debrisGo.transform.SetParent(root.transform, false);
        var psDebris = SetupBasePS(debrisGo, mat, 12);
        var mDebris = psDebris.main;
        mDebris.duration = 0.8f;
        mDebris.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.8f);
        mDebris.startSpeed = new ParticleSystem.MinMaxCurve(8f, 16f);
        mDebris.startSize = 0.22f;
        mDebris.startColor = new Color(2.5f, 1.8f, 0.3f, 1f);
        mDebris.gravityModifier = 2.0f;
        psDebris.emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 20) });

        var sDebris = psDebris.shape;
        sDebris.enabled = true;
        sDebris.shapeType = ParticleSystemShapeType.Cone;
        sDebris.angle = 45f;
        sDebris.rotation = new Vector3(-90f, 0f, 0f);

        SaveAsPrefab(root, folderPath, "FX_AoE_Explosion");
    }

    // 7. 버프 이펙트 (상승 입자 + 발밑 마법진 오라 + 빛기둥 잔상)
    private static void CreateBuffEffect(string folderPath, Material mat)
    {
        GameObject root = new GameObject("FX_BuffEffect");
        var ps = SetupBasePS(root, mat, 11, true, false);
        var main = ps.main;
        main.startLifetime = 1.0f;
        main.startSpeed = 2.0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.2f);
        main.startColor = new Color(0.4f, 2.5f, 1.2f, 1f);

        var emission = ps.emission;
        emission.rateOverTime = 15f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.SingleSidedEdge;
        shape.radius = 0.5f;
        shape.rotation = new Vector3(-90f, 0f, 0f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.orbitalZ = 4.0f;

        // 자식 1: 발밑 오라
        GameObject ringGo = new GameObject("Sub_BottomRing");
        ringGo.transform.SetParent(root.transform, false);
        var psRing = SetupBasePS(ringGo, mat, 9, true, false);
        var mRing = psRing.main;
        mRing.startLifetime = 0.8f;
        mRing.startSpeed = 0f;
        mRing.startSize = 1.2f;
        mRing.startColor = new Color(0.2f, 2.0f, 1.0f, 0.8f);

        var eRing = psRing.emission;
        eRing.rateOverTime = 2f;

        var solRing = psRing.sizeOverLifetime;
        solRing.enabled = true;
        solRing.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.2f));

        var colRing = psRing.colorOverLifetime;
        colRing.enabled = true;
        Gradient buffGrad = new Gradient();
        buffGrad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        colRing.color = buffGrad;

        // 자식 2: 빛기둥 잔상
        GameObject beamGo = new GameObject("Sub_VerticalBeams");
        beamGo.transform.SetParent(root.transform, false);
        var psBeam = SetupBasePS(beamGo, mat, 12, true, false);
        var mBeam = psBeam.main;
        mBeam.startLifetime = 0.6f;
        mBeam.startSpeed = 3.5f;
        mBeam.startSize = 0.08f;
        mBeam.startColor = new Color(0.8f, 2.8f, 1.8f, 1f);

        var eBeam = psBeam.emission;
        eBeam.rateOverTime = 8f;

        var sBeam = psBeam.shape;
        sBeam.enabled = true;
        sBeam.shapeType = ParticleSystemShapeType.SingleSidedEdge;
        sBeam.radius = 0.45f;
        sBeam.rotation = new Vector3(-90f, 0f, 0f);

        var rBeam = beamGo.GetComponent<ParticleSystemRenderer>();
        rBeam.renderMode = ParticleSystemRenderMode.Stretch;
        rBeam.lengthScale = 4.0f;

        SaveAsPrefab(root, folderPath, "FX_BuffEffect");
    }
}
#endif
