#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

public class LineEffectGenerator : EditorWindow
{
    [MenuItem("Tools/2D Skill Effects/Generate Line Effects")]
    public static void GenerateLineEffects()
    {
        string folderPath = "Assets/SkillEffects2D";
        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            AssetDatabase.CreateFolder("Assets", "SkillEffects2D");
        }

        Material lineMat = CreateLineMaterial(folderPath + "/Default2DLineMat.mat");

        // 1. 레이저 빔 (Laser Beam) - 굵고 강렬한 직선 광선 + 코어 라인
        CreateLaserBeamPrefab(folderPath, lineMat);

        // 2. 번개 체인 (Lightning Chain) - 지그재그로 튀는 전기 줄기
        CreateLightningChainPrefab(folderPath, lineMat);

        // 3. 조준선 / 경고선 (Telegraph Aim Line) - 적 공격 전 붉은 경고선
        CreateAimLinePrefab(folderPath, lineMat);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("완료", "Assets/SkillEffects2D 폴더에 3종의 LineRenderer 이펙트 프리팹이 생성되었습니다!", "확인");
    }

    private static Material CreateLineMaterial(string path)
    {
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");

        Material mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);

        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    private static LineRenderer SetupBaseLine(GameObject go, Material mat, int sortingOrder, float startWidth, float endWidth, Color startCol, Color endCol)
    {
        LineRenderer lr = go.GetComponent<LineRenderer>();
        if (lr == null) lr = go.AddComponent<LineRenderer>();

        lr.material = mat;
        lr.sortingOrder = sortingOrder;
        lr.useWorldSpace = true;
        lr.positionCount = 2;
        lr.SetPosition(0, Vector3.zero);
        lr.SetPosition(1, Vector3.right * 5f);

        lr.startWidth = startWidth;
        lr.endWidth = endWidth;
        lr.startColor = startCol;
        lr.endColor = endCol;
        lr.numCapVertices = 4;
        lr.numCornerVertices = 4;

        return lr;
    }

    private static void SaveAsPrefab(GameObject root, string folderPath, string prefabName)
    {
        string prefabPath = $"{folderPath}/{prefabName}.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
    }

    // 1. 레이저 빔 (외곽 글로우 라인 + 내부 고휘도 코어 라인)
    private static void CreateLaserBeamPrefab(string folderPath, Material mat)
    {
        GameObject root = new GameObject("FX_Line_LaserBeam");
        SetupBaseLine(
            root, mat, 11,
            0.6f, 0.45f,
            new Color(0.2f, 1.5f, 3.0f, 0.85f),
            new Color(0.1f, 0.8f, 2.5f, 0.6f)
        );

        // 자식: 밝은 중심 코어 라인
        GameObject coreGo = new GameObject("Sub_LaserCore");
        coreGo.transform.SetParent(root.transform, false);
        SetupBaseLine(
            coreGo, mat, 12,
            0.22f, 0.15f,
            new Color(2.8f, 3.0f, 3.0f, 1f),
            new Color(2.0f, 2.8f, 3.0f, 0.9f)
        );

        SaveAsPrefab(root, folderPath, "FX_Line_LaserBeam");
    }

    // 2. 번개 체인 (지그재그 다중 세그먼트 라인)
    private static void CreateLightningChainPrefab(string folderPath, Material mat)
    {
        GameObject root = new GameObject("FX_Line_Lightning");
        LineRenderer lr = SetupBaseLine(
            root, mat, 12,
            0.25f, 0.08f,
            new Color(1.5f, 2.4f, 3.0f, 1f),
            new Color(0.6f, 1.5f, 3.0f, 0.8f)
        );
        lr.positionCount = 8;
        lr.numCornerVertices = 0; // 날카로운 꺾임

        SaveAsPrefab(root, folderPath, "FX_Line_Lightning");
    }

    // 3. 조준선 / 적 공격 경고선 (점점 가늘어지는 붉은 선)
    private static void CreateAimLinePrefab(string folderPath, Material mat)
    {
        GameObject root = new GameObject("FX_Line_AimWarning");
        SetupBaseLine(
            root, mat, 10,
            0.12f, 0.03f,
            new Color(2.5f, 0.2f, 0.2f, 0.9f),
            new Color(2.5f, 0.2f, 0.2f, 0.15f)
        );

        SaveAsPrefab(root, folderPath, "FX_Line_AimWarning");
    }
}
#endif
