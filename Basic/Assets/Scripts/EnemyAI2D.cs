using Cue = CombatFeedback.Cue;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class EnemyAI2D : MonoBehaviour
{
    [Header("적 스탯")]
    public float maxHp = 50f;
    public float currentHp = 50f;
    public float attackDamage = 12f;
    public float moveSpeed = 3.2f;

    [Header("적 공격 모션 & 이펙트")]
    public float attackRange = 2.2f;
    public float attackCooldown = 1.6f;
    public Transform hpBarFill;
    public GameObject hitEffectPrefab;
    public GameObject destroyEffectPrefab;
    public GameObject enemyAttackSlashPrefab;
    public GameObject enemyAimWarningPrefab;

    private Transform playerTransform;
    private PlayerCombat2D playerCombat;
    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private CombatBody body;
    private Color originColor = new Color(0.9f, 0.25f, 0.3f);
    private bool isAttacking = false;
    private float attackTimer = 0f;
    private Vector2 knockbackVelocity = Vector2.zero;
    private float knockbackTimer = 0f;

    public bool elite;
    public bool Boss { get; private set; }
    private int phase;
    public void MakeBoss()
    {
        Boss = true;
        gameObject.name = "Boss_TileGuardian";
        transform.localScale = Vector3.one * 2f;
        maxHp *= 8f;
        currentHp = maxHp;
        attackDamage *= 1.5f;
        moveSpeed = 2.5f;
        attackRange = 7f;
        originColor = new Color(.67f,.29f,1f);
        if(sr) sr.color = originColor;
    }
    public void SetupWaveStats(int wave)
    {
        maxHp = 40f + (wave - 1) * 15f;
        currentHp = maxHp;
        attackDamage = 10f + (wave - 1) * 3f;
        moveSpeed = Mathf.Min(5.5f, 3.0f + (wave - 1) * 0.25f);
    }

    public void Promote()
    {
        elite = true;
        maxHp *= 1.8f;
        currentHp = maxHp;
        attackDamage *= 1.3f;
        attackRange = 4f;
        originColor = new Color(1f,.56f,.05f);
        if (sr) sr.color = originColor;
    }
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        body = CombatBody.Bind(sr);
        if (sr != null) originColor = sr.color;

        // 물리 엔진 설정이 꼬여 있어도 런타임에서 즉시 정상화
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.simulated = true;
            rb.WakeUp();
        }
    }

    public void SetTarget(PlayerCombat2D target)
    {
        playerCombat = target;
        playerTransform = target != null ? target.transform : null;
    }

    private void Start()
    {
        if (playerCombat == null) FindPlayer();
    }

    private void FindPlayer()
    {
        playerCombat = Object.FindAnyObjectByType<PlayerCombat2D>();
        if (playerCombat != null)
        {
            playerTransform = playerCombat.transform;
            return;
        }
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            playerTransform = p.transform;
            playerCombat = p.GetComponent<PlayerCombat2D>();
        }
    }

    private void FixedUpdate()
    {
        if (Time.timeScale == 0f) return;

        if (playerTransform == null)
        {
            FindPlayer();
            if (playerTransform == null) return;
        }

        if (playerCombat != null && playerCombat.isDead) return;

        if (attackTimer > 0f) attackTimer -= Time.fixedDeltaTime;

        // 1. 넉백 처리 중이면 넉백 방향으로 밀려남
        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.fixedDeltaTime;
            MoveByPosition(knockbackVelocity * Time.fixedDeltaTime * Mathf.Clamp01((knockbackTimer+.02f)/.14f));
            return;
        }

        // 2. 공격 코루틴 실행 중이면 이동 대기 (코루틴 내부에서 돌진 제어)
        if (isAttacking) { if(rb) rb.linearVelocity = Vector2.zero; return; }

        // 3. 플레이어 위치로 추적 이동
        Vector3 myPos = transform.position;
        Vector3 targetPos = playerTransform.position;
        myPos.z = 0f;
        targetPos.z = 0f;

        Vector2 toPlayer = (Vector2)(targetPos - myPos);
        float dist = toPlayer.magnitude;
        Vector2 dir = dist > 0.001f ? toPlayer / dist : Vector2.zero;

        // 공격 사거리 안으로 들어오면 공격 모션 발동
        if (dist <= attackRange && attackTimer <= 0f)
        {
            StartCoroutine(TileStrike());
            return;
        }

        // Rigidbody2D sleep이나 damping에 무관하게 매 프레임 확실히 이동
        MoveByPosition(dir * (moveSpeed * Time.fixedDeltaTime));
    }

    private void MoveByPosition(Vector2 delta)
    {
        Vector3 nextPos = transform.position + (Vector3)delta;
        // 아레나 벽 바깥으로 나가지 않도록 안전 클램프
        nextPos.x = Mathf.Clamp(nextPos.x, Boss ? -12f : -12.4f, Boss ? 12f : 12.4f);
        nextPos.y = Mathf.Clamp(nextPos.y, Boss ? -8f : -8.4f, Boss ? 8f : 8.4f);
        nextPos.z = 0f;

        if (rb != null)
        {
            rb.MovePosition((Vector2)nextPos);
        }
        else
        {
            transform.position = nextPos;
        }
    }

    private GameObject tiles;
    readonly List<SpriteRenderer> marks = new List<SpriteRenderer>(13);
    readonly List<Vector2Int> cells = new List<Vector2Int>(13);
    void OnDestroy(){if(tiles)Destroy(tiles);}
    private bool cross = true;

    private static Vector2Int Cell(Vector3 p) =>
        new Vector2Int(Mathf.FloorToInt(p.x / 2f), Mathf.FloorToInt(p.y / 2f));

    private void ClearTiles()
    {
        if (tiles) tiles.SetActive(false);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        ClearTiles();
        isAttacking = false;
        if(sr) sr.color = originColor;
    }

    private IEnumerator TileStrike()
    {
        isAttacking = true;
        if(body) body.Pulse(.16f);
        attackTimer = attackCooldown;
        var center = Cell(playerTransform.position);
        cells.Clear(); cells.Add(center);
        bool rage = Boss && currentHp <= maxHp * .5f;
        if (Boss)
        {
            attackTimer = rage ? 1.35f : 1.9f;
            int pattern = phase++ % 3;
            for(int x=-3;x<=3;x++)
            for(int y=-3;y<=3;y++)
            {
                if(x==0 && y==0) continue;
                bool hit = pattern == 0 ? (x==0 || y==0)
                    : pattern == 1 ? Mathf.Abs(x)==Mathf.Abs(y)
                    : Mathf.Max(Mathf.Abs(x),Mathf.Abs(y))<=1;
                if(hit) cells.Add(center + new Vector2Int(x,y));
            }
        }
        else if (elite)
        {
            for(int x=-1;x<=1;x++)
            for(int y=-1;y<=1;y++)
            {
                if (x==0 && y==0) continue;
                if (cross ? x*y==0 : x*y!=0) cells.Add(center + new Vector2Int(x,y));
            }
            cross = !cross;
        }
        if(!tiles) tiles = new GameObject("TileWarning");
        tiles.SetActive(true);
        int used=0;
        foreach(var c in cells)
        {
            float x0 = Mathf.Max(-13,c.x*2), x1 = Mathf.Min(13,c.x*2+2);
            float y0 = Mathf.Max(-9,c.y*2), y1 = Mathf.Min(9,c.y*2+2);
            if(x1<=x0 || y1<=y0) continue;
            if(used==marks.Count) marks.Add(new GameObject("Danger").AddComponent<SpriteRenderer>());
            var mark=marks[used++];
            mark.enabled=true;
            mark.transform.SetParent(tiles.transform);
            mark.sprite = sr.sprite;
            mark.sortingOrder = -5;
            mark.transform.position = new Vector3((x0+x1)/2,(y0+y1)/2,0);
            var size = mark.sprite.bounds.size;
            mark.transform.localScale = new Vector3((x1-x0-.05f)/size.x,(y1-y0-.05f)/size.y,1);
        }
        for(int i=used;i<marks.Count;i++)marks[i].enabled=false;
        float delay = Boss ? (rage ? .8f : 1.05f) : elite ? .95f : .72f;
        for(float t=0;t<delay;t+=Time.deltaTime)
        {
            if(!playerCombat || playerCombat.isDead) { ClearTiles(); isAttacking=false; yield break; }
            foreach(var m in marks) m.color = Boss ? new Color(.83f,.25f,1f,.3f+.5f*t/delay) : new Color(1,elite ? .45f : .06f,.06f,.24f+.48f*t/delay);
            yield return null;
        }
        CombatFeedback.Play(Cue.Slam, Boss ? .7f : 0f);
        if(body) body.Pulse(-.2f);
        foreach(var m in marks) m.color = new Color(1,.84f,.55f,.85f);
        if(playerCombat && !playerCombat.isDead && cells.Contains(Cell(playerCombat.transform.position)))
            playerCombat.TakeDamage(attackDamage, ((Vector2)(playerCombat.transform.position-transform.position)).normalized * (Boss ? 12f : 8f));
        yield return new WaitForSeconds(.12f);
        ClearTiles();
        isAttacking = false;
    }

    public void TakeDamage(float dmg, Vector2 knockback)
    {
        if(currentHp <= 0) return;
        currentHp -= dmg;
        if (!Boss && knockback.sqrMagnitude > 0.01f)
        {
            knockbackVelocity = knockback;
            knockbackTimer = 0.14f;
        }

        if (currentHp > 0 && hitEffectPrefab != null)
        {
            CombatFxPool.Show(hitEffectPrefab, transform.position, Quaternion.identity, 1f, true);
        }

        if (hpBarFill != null)
        {
            float ratio = Mathf.Clamp01(currentHp / maxHp);
            hpBarFill.localScale = new Vector3(ratio, 1f, 1f);
        }

        if(body) body.Pulse(.31f,true);
        CombatFeedback.Play(currentHp<=0 ? Cue.Kill : Cue.Hit,currentHp<=0 ? (Boss ? 1f : .48f) : .24f);

        if (currentHp <= 0f) Die();
    }

    private void Die()
    {
        if (destroyEffectPrefab != null)
        {
            CombatFxPool.Show(destroyEffectPrefab, transform.position, Quaternion.identity, 1f, true);
        }
        if (RoguelikeGameManager.Instance != null)
        {
            RoguelikeGameManager.Instance.OnEnemyKilled();
        }
        Destroy(gameObject);
    }
}


