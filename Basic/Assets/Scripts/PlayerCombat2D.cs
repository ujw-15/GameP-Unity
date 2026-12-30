using Cue = CombatFeedback.Cue;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class PlayerCombat2D : MonoBehaviour
{
    [Header("플레이어 스탯")]
    public float maxHp = 100f;
    public float currentHp = 100f;
    public float attackDamage = 25f;
    public float moveSpeed = 6.5f;

    [Header("기본 근접 공격 (좌클릭 검 휘두르기)")]
    public Transform weaponPivot;
    public Transform aimIndicator;
    public float meleeCooldown = 0.4f;
    public float meleeRange = 2.6f;
    public float meleeAngle = 150f;

    [Header("스킬 강화 배율")]
    public float skillDamageMultiplier = 1.0f;
    public int lightningChainCount = 4;
    public float aoeRadius = 2.8f;

    [Header("이펙트 프리팹")]
    public GameObject playerHitPrefab;
    public GameObject meleeSlashPrefab;
    public GameObject magicProjectilePrefab;
    public GameObject aoeExplosionPrefab;
    public GameObject buffEffectPrefab;
    public GameObject lightningPrefab;

    // 쿨타임 관리
    public float skillRightClickCooldown = 2.2f;
    public float skillECooldown = 5.0f;
    public float skillRCooldown = 5.0f;
    public float skillSpaceCooldown = 10.0f;

    [HideInInspector] public float meleeTimer, rClickTimer, eTimer, rTimer, spaceTimer;
    [HideInInspector] public bool isBuffed = false;
    [HideInInspector] public bool isDead = false;

    [Header("마우스 방향 회피")]
    [Min(.1f)] public float dashDistance = 2.6f;
    [Min(.02f)] public float dashDuration = .14f;
    [Min(.15f)] public float dashCooldown = .9f;
    public float DashTimer { get; private set; }
    private float dashLeft;
    private Vector2 dashDirection, recoil;
    private float recoilLeft;
    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private CombatBody body;
    private Camera mainCam;
    private Vector2 moveInput;
    private Vector2 aimDir = Vector2.right;
    private Vector3 mouseWorldPos;
    private float invincibleTimer;
    private bool isSwinging = false;
    private float swingAngleOffset = 0f;
    private int swingDirection = 1;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        body = CombatBody.Bind(sr);
        mainCam = Camera.main;
        currentHp = maxHp;

        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.simulated = true;
        }
    }

    private void Update()
    {
        if (isDead || Time.timeScale == 0f) return;

        UpdateMouseAim();
        HandleMovementInput();
        UpdateCooldowns();
        HandleCombatInput();
    }

    private void UpdateMouseAim()
    {
        if (Mouse.current == null) return;
        if (mainCam == null) mainCam = Camera.main;
        if (mainCam == null) return;

        Vector2 screenPos = Mouse.current.position.ReadValue();
        Vector3 worldPos = mainCam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, Mathf.Abs(mainCam.transform.position.z)));
        worldPos.z = 0f;
        mouseWorldPos = worldPos;

        Vector2 dir = (Vector2)(mouseWorldPos - transform.position);
        if (dir.sqrMagnitude > 0.001f)
        {
            aimDir = dir.normalized;
        }

        if (aimIndicator != null)
        {
            aimIndicator.position = mouseWorldPos;
        }

        if (weaponPivot != null)
        {
            float baseAngle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
            float idleOffset = isSwinging ? swingAngleOffset : -45f * swingDirection;
            weaponPivot.rotation = Quaternion.Euler(0f, 0f, baseAngle + idleOffset);
        }
    }

    private void HandleMovementInput()
    {
        if (Keyboard.current == null) return;

        float x = 0f, y = 0f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) x -= 1f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) x += 1f;
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) y -= 1f;
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) y += 1f;

        moveInput = new Vector2(x, y).normalized;
    }

    private void UpdateCooldowns()
    {
        if (meleeTimer > 0f) meleeTimer -= Time.deltaTime;
        if (rClickTimer > 0f) rClickTimer -= Time.deltaTime;
        if (eTimer > 0f) eTimer -= Time.deltaTime;
        if (rTimer > 0f) rTimer -= Time.deltaTime;
        if (spaceTimer > 0f) spaceTimer -= Time.deltaTime;
        if (invincibleTimer > 0f) invincibleTimer -= Time.deltaTime;
    }

    public float spinCD, guardCD, fanCD;
    private void ExtraSkills()
    {
        spinCD = Mathf.Max(0,spinCD-Time.deltaTime);
        guardCD = Mathf.Max(0,guardCD-Time.deltaTime);
        fanCD = Mathf.Max(0,fanCD-Time.deltaTime);
        var k = Keyboard.current;
        if(k == null) return;
        if(k.fKey.wasPressedThisFrame && spinCD <= 0)
        {
            spinCD = 4;
            CombatFeedback.Play(Cue.Swing,.15f);
            if(body) body.Pulse(-.13f);
            for(int i=0;i<4 && meleeSlashPrefab;i++)
            {
                var rot = Quaternion.Euler(0,0,i*90);
                CombatFxPool.Show(meleeSlashPrefab,transform.position + rot*Vector3.right*1.45f,rot);
            }
            var seen = new HashSet<EnemyAI2D>();
            foreach(var col in Physics2D.OverlapCircleAll(transform.position,3f))
            {
                var e = col.GetComponentInParent<EnemyAI2D>();
                if(e && seen.Add(e)) e.TakeDamage(attackDamage*1.8f*skillDamageMultiplier,
                    (Vector2)(e.transform.position-transform.position).normalized*10);
            }
        }
        if(k.cKey.wasPressedThisFrame && guardCD <= 0)
        {
            guardCD = 8;
            CombatFeedback.Play(Cue.Guard);
            invincibleTimer = 1.5f;
            if(buffEffectPrefab) Destroy(Instantiate(buffEffectPrefab,transform),1.5f);
        }
        if(k.vKey.wasPressedThisFrame && fanCD <= 0 && magicProjectilePrefab)
        {
            fanCD = 5;
            CombatFeedback.Play(Cue.Magic);
            for(int i=-2;i<=2;i++)
            {
                Vector2 d = Quaternion.Euler(0,0,i*15)*(Vector3)aimDir;
                var go = Instantiate(magicProjectilePrefab, transform.position+(Vector3)d*.65f,Quaternion.identity);
                var bullet = go.GetComponent<MagicBullet2D>() ?? go.AddComponent<MagicBullet2D>();
                bullet.Initialize(d,15,attackDamage*.85f*skillDamageMultiplier,aoeExplosionPrefab);
            }
        }
    }

    private void HandleCombatInput()
    {
        DashTimer = Mathf.Max(0, DashTimer - Time.deltaTime);
        if (rb && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame
            && DashTimer <= 0 && dashLeft <= 0)
        {
            dashDirection = aimDir;
            recoilLeft = 0;
            if(body) body.Pulse(Mathf.Abs(aimDir.x)>.7f ? .35f : -.25f);
            CombatFeedback.Play(Cue.Dash);
            dashLeft = dashDuration;
            DashTimer = dashCooldown;
            invincibleTimer = Mathf.Max(invincibleTimer, dashDuration + Time.fixedDeltaTime);
        }
        ExtraSkills();
        if (Mouse.current != null && Mouse.current.leftButton.isPressed && meleeTimer <= 0f)
        {
            PerformMeleeSlash(aimDir);
            meleeTimer = isBuffed ? meleeCooldown * 0.6f : meleeCooldown;
        }

        bool castProj = (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame) ||
                        (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame);
        if (castProj && rClickTimer <= 0f)
        {
            CastMagicProjectile(aimDir);
        }

        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame && eTimer <= 0f)
        {
            CastAoEExplosion(mouseWorldPos);
        }

        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame && rTimer <= 0f)
        {
            CastLightningChain();
        }

        if (Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame && spaceTimer <= 0f)
        {
            CastBuff();
        }
    }

    private void FixedUpdate()
    {
        if (rb == null) return;
        if (isDead || Time.timeScale == 0f)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }
        if (dashLeft > 0)
        {
            float dt = Mathf.Min(Time.fixedDeltaTime, dashLeft);
            dashLeft = Mathf.Max(0, dashLeft - dt);
            Vector2 goal = rb.position + dashDirection * (dashDistance * dt / dashDuration);
            goal.x = Mathf.Clamp(goal.x, -12.5f, 12.5f);
            goal.y = Mathf.Clamp(goal.y, -8.5f, 8.5f);
            rb.MovePosition(goal);
            return;
        }
        if(recoilLeft>0){
            rb.linearVelocity=recoil*(recoilLeft/.15f);
            recoilLeft-=Time.fixedDeltaTime;
            return;
        }
        float speedMult = isBuffed ? 1.35f : 1.0f;
        rb.linearVelocity = moveInput * (moveSpeed * speedMult);
    }

    private void PerformMeleeSlash(Vector2 dir)
    {
        StartCoroutine(SwordSwingRoutine());
            CombatFeedback.Play(Cue.Swing);
            if(body) body.Pulse(-.13f);

        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        if (meleeSlashPrefab != null)
        {
            Vector3 spawnPos = transform.position + (Vector3)(dir * 1.15f);
            CombatFxPool.Show(meleeSlashPrefab, spawnPos, Quaternion.Euler(0f, 0f, angle), meleeRange/2.6f);
        }

        float dmg = isBuffed ? attackDamage * 1.5f : attackDamage;
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, meleeRange);
        foreach (var hit in hits)
        {
            EnemyAI2D enemy = hit.GetComponent<EnemyAI2D>();
            if (enemy != null)
            {
                Vector2 toEnemy = ((Vector2)enemy.transform.position - (Vector2)transform.position).normalized;
                if (Vector2.Angle(dir, toEnemy) <= meleeAngle * 0.5f)
                {
                    enemy.TakeDamage(dmg, dir * 7f);
                }
            }
        }
    }

    private IEnumerator SwordSwingRoutine()
    {
        isSwinging = true;
        float startAngle = -75f * swingDirection;
        float endAngle = 75f * swingDirection;
        float duration = 0.14f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            swingAngleOffset = Mathf.Lerp(startAngle, endAngle, elapsed / duration);
            yield return null;
        }

        swingDirection *= -1;
        isSwinging = false;
    }

    private void CastMagicProjectile(Vector2 dir)
    {
        rClickTimer = skillRightClickCooldown;
            CombatFeedback.Play(Cue.Magic);

        if (magicProjectilePrefab != null)
        {
            GameObject proj = Instantiate(magicProjectilePrefab, transform.position + (Vector3)(dir * 0.8f), Quaternion.identity);
            var bullet = proj.AddComponent<MagicBullet2D>();
            bullet.Initialize(dir, 15f, attackDamage * 1.5f * skillDamageMultiplier, aoeExplosionPrefab);
        }
    }

    private void CastAoEExplosion(Vector3 targetPos)
    {
        eTimer = skillECooldown;
            CombatFeedback.Play(Cue.Blast,.55f);

        if (aoeExplosionPrefab != null)
        {
            CombatFxPool.Show(aoeExplosionPrefab, targetPos, Quaternion.identity, aoeRadius/2.8f);
        }

        Collider2D[] hits = Physics2D.OverlapCircleAll(targetPos, aoeRadius);
        foreach (var hit in hits)
        {
            EnemyAI2D enemy = hit.GetComponent<EnemyAI2D>();
            if (enemy != null)
            {
                Vector2 knockDir = ((Vector2)enemy.transform.position - (Vector2)targetPos).normalized;
                enemy.TakeDamage(attackDamage * 2.3f * skillDamageMultiplier, knockDir * 10f);
            }
        }
    }

    private void CastLightningChain()
    {
        rTimer = skillRCooldown;
        List<EnemyAI2D> chainTargets = FindChainEnemies(lightningChainCount, 8f);
        if (chainTargets.Count == 0) return;
            CombatFeedback.Play(Cue.Magic,.32f);

        Vector3 prevPos = transform.position;
        foreach (var enemy in chainTargets)
        {
            if (lightningPrefab != null)
            {
                StartCoroutine(SpawnLightningSegment(prevPos, enemy.transform.position, 0.25f));
            }
            enemy.TakeDamage(attackDamage * 1.7f * skillDamageMultiplier, Vector2.zero);
            prevPos = enemy.transform.position;
        }
    }

    private IEnumerator SpawnLightningSegment(Vector3 start, Vector3 end, float duration)
    {
        GameObject go = Instantiate(lightningPrefab, Vector3.zero, Quaternion.identity);
        LineRenderer lr = go.GetComponent<LineRenderer>();
        int segments = lr != null ? lr.positionCount : 2;
        float elapsed = 0f;
        float jitter = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            jitter += Time.deltaTime;
            if (lr != null && jitter >= 0.03f)
            {
                jitter = 0f;
                lr.SetPosition(0, start);
                lr.SetPosition(segments - 1, end);
                Vector3 dir = (end - start).normalized;
                Vector3 normal = new Vector3(-dir.y, dir.x, 0f);
                for (int i = 1; i < segments - 1; i++)
                {
                    float t = (float)i / (segments - 1);
                    lr.SetPosition(i, Vector3.Lerp(start, end, t) + normal * Random.Range(-0.4f, 0.4f));
                }
            }
            yield return null;
        }
        Destroy(go);
    }

    private void CastBuff()
    {
        spaceTimer = skillSpaceCooldown;
            CombatFeedback.Play(Cue.Guard);
        StartCoroutine(BuffRoutine(5.0f));
    }

    private IEnumerator BuffRoutine(float duration)
    {
        isBuffed = true;
        currentHp = Mathf.Min(maxHp, currentHp + 20f);
        GameObject buffFx = null;
        if (buffEffectPrefab != null)
        {
            buffFx = Instantiate(buffEffectPrefab, transform);
            buffFx.transform.localPosition = new Vector3(0f, -0.45f, 0f);
        }

        yield return new WaitForSeconds(duration);

        isBuffed = false;
        if (buffFx != null) Destroy(buffFx);
    }

    public void TakeDamage(float dmg, Vector2 knockback)
    {
        if (isDead || dashLeft > 0 || invincibleTimer > 0f) return;

        currentHp = Mathf.Max(0f, currentHp - dmg);
        invincibleTimer = 0.55f;
        recoil=knockback; recoilLeft=.15f;

        if (playerHitPrefab != null)
        {
            CombatFxPool.Show(playerHitPrefab, transform.position, Quaternion.identity);
        }

        if(body)body.Pulse(.36f,true);
        CombatFeedback.Play(Cue.Hurt,.88f);

        if (currentHp <= 0f)
        {
            isDead = true;
            if (sr != null) sr.color = Color.gray;
            if (RoguelikeGameManager.Instance != null)
                RoguelikeGameManager.Instance.OnPlayerDead();
        }
    }

    private List<EnemyAI2D> FindChainEnemies(int maxCount, float jumpRange)
    {
        List<EnemyAI2D> result = new List<EnemyAI2D>();
        Vector3 currentPos = mouseWorldPos;

        for (int i = 0; i < maxCount; i++)
        {
            Collider2D[] cols = Physics2D.OverlapCircleAll(currentPos, jumpRange);
            EnemyAI2D nextEnemy = null;
            float minDist = float.MaxValue;
            foreach (var c in cols)
            {
                EnemyAI2D e = c.GetComponent<EnemyAI2D>();
                if (e != null && !result.Contains(e))
                {
                    float d = Vector2.Distance(currentPos, e.transform.position);
                    if (d < minDist)
                    {
                        minDist = d;
                        nextEnemy = e;
                    }
                }
            }
            if (nextEnemy == null) break;
            result.Add(nextEnemy);
            currentPos = nextEnemy.transform.position;
        }
        return result;
    }
}


