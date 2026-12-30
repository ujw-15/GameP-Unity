using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class LineEffectController : MonoBehaviour
{
    [Header("1. 라인 이펙트 프리팹 (Assets/SkillEffects2D 폴더에서 연결)")]
    public GameObject laserBeamPrefab;
    public GameObject lightningPrefab;
    public GameObject aimWarningPrefab;

    [Header("2. 기준 위치")]
    public Transform startPoint;
    public Transform targetPoint;

    private LineRenderer activeAimLine;
    private LineRenderer activeAimCore;

    private void Update()
    {
        if (Keyboard.current == null) return;

        // 숫자 8: 레이저 빔 발사 (0.35초간 굵어졌다 사라짐)
        if (Keyboard.current.digit8Key.wasPressedThisFrame)
        {
            FireLaserBeam();
        }

        // 숫자 9: 번개 체인 발사 (지그재그 노이즈 애니메이션 후 소멸)
        if (Keyboard.current.digit9Key.wasPressedThisFrame)
        {
            FireLightningChain();
        }

        // 숫자 0: 조준 경고선 토글 (켜기/끄기)
        if (Keyboard.current.digit0Key.wasPressedThisFrame)
        {
            ToggleAimWarning();
        }

        // 조준선이 켜져 있으면 실시간으로 시작점~목표점 추적
        if (activeAimLine != null)
        {
            Vector3 sPos = GetStartPos();
            Vector3 ePos = GetEndPos();
            activeAimLine.SetPosition(0, sPos);
            activeAimLine.SetPosition(1, ePos);
        }
    }

    private Vector3 GetStartPos() => startPoint != null ? startPoint.position : Vector3.zero;
    private Vector3 GetEndPos() => targetPoint != null ? targetPoint.position : new Vector3(6f, 0f, 0f);

    // 1. 레이저 빔 연출 코루틴 실행
    public void FireLaserBeam()
    {
        if (laserBeamPrefab == null) return;
        StartCoroutine(LaserRoutine(GetStartPos(), GetEndPos(), 0.35f));
    }

    private IEnumerator LaserRoutine(Vector3 start, Vector3 end, float duration)
    {
        GameObject go = Instantiate(laserBeamPrefab, Vector3.zero, Quaternion.identity);
        LineRenderer outer = go.GetComponent<LineRenderer>();
        LineRenderer core = go.transform.childCount > 0 ? go.transform.GetChild(0).GetComponent<LineRenderer>() : null;

        outer.SetPosition(0, start);
        outer.SetPosition(1, end);
        if (core != null)
        {
            core.SetPosition(0, start);
            core.SetPosition(1, end);
        }

        float initOuterWidth = outer.startWidth;
        float initCoreWidth = core != null ? core.startWidth : 0f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            // 처음에 팽창했다가 서서히 얇아지며 소멸
            float scale = t < 0.2f ? Mathf.Lerp(0.2f, 1.3f, t / 0.2f) : Mathf.Lerp(1.3f, 0f, (t - 0.2f) / 0.8f);

            outer.startWidth = initOuterWidth * scale;
            outer.endWidth = initOuterWidth * 0.75f * scale;

            if (core != null)
            {
                core.startWidth = initCoreWidth * scale;
                core.endWidth = initCoreWidth * 0.7f * scale;
            }

            yield return null;
        }

        Destroy(go);
    }

    // 2. 번개 체인 연출 코루틴 실행
    public void FireLightningChain()
    {
        if (lightningPrefab == null) return;
        StartCoroutine(LightningRoutine(GetStartPos(), GetEndPos(), 0.25f));
    }

    private IEnumerator LightningRoutine(Vector3 start, Vector3 end, float duration)
    {
        GameObject go = Instantiate(lightningPrefab, Vector3.zero, Quaternion.identity);
        LineRenderer lr = go.GetComponent<LineRenderer>();
        int segments = lr.positionCount;

        float elapsed = 0f;
        float jitterTimer = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            jitterTimer += Time.deltaTime;

            // 0.03초마다 번개 꺾임 위치를 무작위로 갱신하여 전류가 튀는 연출
            if (jitterTimer >= 0.03f)
            {
                jitterTimer = 0f;
                lr.SetPosition(0, start);
                lr.SetPosition(segments - 1, end);

                Vector3 dir = (end - start).normalized;
                Vector3 normal = new Vector3(-dir.y, dir.x, 0f); // 2D 수직 벡터

                for (int i = 1; i < segments - 1; i++)
                {
                    float progress = (float)i / (segments - 1);
                    Vector3 basePos = Vector3.Lerp(start, end, progress);
                    float offset = Random.Range(-0.45f, 0.45f);
                    lr.SetPosition(i, basePos + normal * offset);
                }
            }

            yield return null;
        }

        Destroy(go);
    }

    // 3. 조준 경고선 켜기/끄기
    public void ToggleAimWarning()
    {
        if (activeAimLine != null)
        {
            Destroy(activeAimLine.gameObject);
            activeAimLine = null;
            return;
        }

        if (aimWarningPrefab == null) return;
        GameObject go = Instantiate(aimWarningPrefab, Vector3.zero, Quaternion.identity);
        activeAimLine = go.GetComponent<LineRenderer>();
    }
}
