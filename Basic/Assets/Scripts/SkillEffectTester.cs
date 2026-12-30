using UnityEngine;
using UnityEngine.InputSystem;

public class SkillEffectTester : MonoBehaviour
{
    [Header("1. 프리팹 연결 (Assets/SkillEffects2D 폴더에서 드래그)")]
    public GameObject playerHitPrefab;
    public GameObject enemyHitPrefab;
    public GameObject enemyDestroyPrefab;
    public GameObject meleeSlashPrefab;
    public GameObject magicProjectilePrefab;
    public GameObject aoeExplosionPrefab;
    public GameObject buffEffectPrefab;

    [Header("2. 테스트 대상 및 설정")]
    public Transform playerTransform;
    public Transform enemyTransform;
    public float projectileSpeed = 12f;
    public float buffDuration = 5f;

    private GameObject activeBuffInstance;

    private void Update()
    {
        if (Keyboard.current == null) return;

        // 숫자 1 ~ 7 키로 각 이펙트 테스트
        if (Keyboard.current.digit1Key.wasPressedThisFrame) PlayPlayerHit();
        if (Keyboard.current.digit2Key.wasPressedThisFrame) PlayEnemyHit();
        if (Keyboard.current.digit3Key.wasPressedThisFrame) PlayEnemyDestroy();
        if (Keyboard.current.digit4Key.wasPressedThisFrame) PlayMeleeSlash();
        if (Keyboard.current.digit5Key.wasPressedThisFrame) FireMagicProjectile();
        if (Keyboard.current.digit6Key.wasPressedThisFrame) PlayAoEExplosion();
        if (Keyboard.current.digit7Key.wasPressedThisFrame) ApplyBuff();
    }

    public void PlayPlayerHit()
    {
        if (playerHitPrefab == null) return;
        Vector3 pos = playerTransform != null ? playerTransform.position : Vector3.zero;
        Instantiate(playerHitPrefab, pos, Quaternion.identity);
    }

    public void PlayEnemyHit()
    {
        if (enemyHitPrefab == null) return;
        Vector3 pos = enemyTransform != null ? enemyTransform.position : new Vector3(3f, 0f, 0f);
        Instantiate(enemyHitPrefab, pos, Quaternion.identity);
    }

    public void PlayEnemyDestroy()
    {
        if (enemyDestroyPrefab == null) return;
        Vector3 pos = enemyTransform != null ? enemyTransform.position : new Vector3(3f, 0f, 0f);
        Instantiate(enemyDestroyPrefab, pos, Quaternion.identity);
    }

    public void PlayMeleeSlash()
    {
        if (meleeSlashPrefab == null) return;
        Vector3 pos = playerTransform != null ? playerTransform.position + Vector3.right * 1.2f : new Vector3(1.2f, 0f, 0f);
        Instantiate(meleeSlashPrefab, pos, Quaternion.identity);
    }

    public void FireMagicProjectile()
    {
        if (magicProjectilePrefab == null) return;
        Vector3 startPos = playerTransform != null ? playerTransform.position + Vector3.right * 0.8f : Vector3.zero;
        GameObject proj = Instantiate(magicProjectilePrefab, startPos, Quaternion.identity);

        // 간단한 직선 이동 및 자동 삭제 처리
        SimpleProjectileMover mover = proj.AddComponent<SimpleProjectileMover>();
        mover.Initialize(Vector2.right, projectileSpeed, 2.5f);
    }

    public void PlayAoEExplosion()
    {
        if (aoeExplosionPrefab == null) return;
        Vector3 pos = enemyTransform != null ? enemyTransform.position : new Vector3(3f, 0f, 0f);
        Instantiate(aoeExplosionPrefab, pos, Quaternion.identity);
    }

    public void ApplyBuff()
    {
        if (buffEffectPrefab == null) return;
        if (activeBuffInstance != null) Destroy(activeBuffInstance);

        Transform target = playerTransform != null ? playerTransform : transform;
        activeBuffInstance = Instantiate(buffEffectPrefab, target);
        activeBuffInstance.transform.localPosition = new Vector3(0f, -0.5f, 0f);
        Destroy(activeBuffInstance, buffDuration);
    }
}

public class SimpleProjectileMover : MonoBehaviour
{
    private Vector2 direction;
    private float speed;

    public void Initialize(Vector2 dir, float spd, float lifeTime)
    {
        direction = dir.normalized;
        speed = spd;
        Destroy(gameObject, lifeTime);
    }

    private void Update()
    {
        transform.Translate(direction * speed * Time.deltaTime);
    }
}
