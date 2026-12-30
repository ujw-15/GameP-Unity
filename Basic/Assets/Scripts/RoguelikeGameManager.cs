using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class RoguelikeGameManager : MonoBehaviour
{
    public static RoguelikeGameManager Instance;

    public PlayerCombat2D player;
    public GameObject enemyPrefab;
    public GameObject aimWarningPrefab;

    [Header("기본 HUD UI")]
    public Text statusText;
    public Text waveBannerText;
    public Text skillGuideText;
    public Text gameOverText;

    [Header("로그라이크 3택 카드 UI")]
    public GameObject upgradePanel;
    public Button[] cardButtons;
    public Text[] cardTitleTexts;
    public Text[] cardDescTexts;

    private EnemyAI2D boss;
    private float nextHUD;
    private int currentWave = 0;
    private int enemiesRemaining = 0;
    private int totalKills = 0;
    private bool isSpawning = false;
    private bool isChoosingUpgrade = false;

    private struct UpgradeOption
    {
        public string title;
        public string desc;
        public System.Action applyAction;
    }

    private List<UpgradeOption> currentOptions = new List<UpgradeOption>();

    private void Awake()
    {
        QualitySettings.vSyncCount = 1;
        Application.targetFrameRate = -1;
        Instance = this;
        if(!GetComponent<CombatFxPool>())gameObject.AddComponent<CombatFxPool>();
        if(!GetComponent<CombatFeedback>())gameObject.AddComponent<CombatFeedback>();
        Time.timeScale = 1f;
    }

    private void Start()
    {
        Time.timeScale = 1f;
        StartCoroutine(StartNextWaveRoutine());
    }

    private void Update()
    {
        if(Time.unscaledTime >= nextHUD){ nextHUD=Time.unscaledTime+.08f; UpdateHUD(); }

        if (isChoosingUpgrade && Keyboard.current != null)
        {
            if (Keyboard.current.digit1Key.wasPressedThisFrame) SelectUpgradeCard(0);
            else if (Keyboard.current.digit2Key.wasPressedThisFrame) SelectUpgradeCard(1);
            else if (Keyboard.current.digit3Key.wasPressedThisFrame) SelectUpgradeCard(2);
        }

        if (player != null && player.isDead && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    private IEnumerator StartNextWaveRoutine()
    {
        isSpawning = true;
        currentWave++;
        bool bossWave = currentWave % 5 == 0;

        if (waveBannerText != null)
        {
            waveBannerText.text = bossWave ? $"BOSS WAVE {currentWave}" : $"WAVE {currentWave} START!";
            waveBannerText.gameObject.SetActive(true);
        }

        yield return new WaitForSeconds(1.5f);
        if (waveBannerText != null) waveBannerText.gameObject.SetActive(false);

        int spawnCount = bossWave ? 1 : 3 + currentWave * 2;
        enemiesRemaining = spawnCount;

        for (int i = 0; i < spawnCount; i++)
        {
            if (player == null || player.isDead) yield break;
            StartCoroutine(SpawnEnemyWithWarning(bossWave, currentWave >= 2 && i % 4 == 0));
            yield return new WaitForSeconds(0.45f);
        }

        isSpawning = false;
    }

    private IEnumerator SpawnEnemyWithWarning(bool bossWave, bool elite)
    {
        Vector2 spawnPos = new Vector2(Random.Range(-11f, 11f), Random.Range(-7f, 7f));
        if (player != null && Vector2.Distance(spawnPos, player.transform.position) < 3.5f)
        {
            spawnPos = -spawnPos;
        }

        yield return new WaitForSeconds(.5f);
        if (!player || player.isDead) yield break;
        if (enemyPrefab != null)
        {
            GameObject enemyGo = Instantiate(enemyPrefab, new Vector3(spawnPos.x, spawnPos.y, 0f), Quaternion.identity);
            EnemyAI2D ai = enemyGo.GetComponent<EnemyAI2D>();
            if (ai == null)
            {
                Debug.LogError("EnemyAI2D missing. Rebuild Enemy_Slime via Tools > 2D Skill Effects.", enemyGo);
                ai = enemyGo.AddComponent<EnemyAI2D>();
            }
            ai.SetTarget(player);
            ai.SetupWaveStats(currentWave);
            if (bossWave)
            {
                ai.MakeBoss();
                boss = ai;
            }
            else if (elite) ai.Promote();
            ai.enabled = true;
            enemyGo.SetActive(true);
        }
    }

    public void OnEnemyKilled()
    {
        totalKills++;
        enemiesRemaining--;

        if (enemiesRemaining <= 0 && !isSpawning && player != null && !player.isDead)
        {
            OpenUpgradeSelection();
        }
    }

    private void OpenUpgradeSelection()
    {
        if (upgradePanel == null || cardButtons == null || cardButtons.Length < 3)
        {
            StartCoroutine(StartNextWaveRoutine());
            return;
        }

        List<UpgradeOption> pool = new List<UpgradeOption>
        {
            new UpgradeOption {
                title = "[1] 예리한 검날",
                desc = "기본 공격력 +10 증가\n근접 검기 사거리 +15%",
                applyAction = () => { player.attackDamage += 10f; player.meleeRange *= 1.15f; }
            },
            new UpgradeOption {
                title = "[2] 질풍의 발걸음",
                desc = "검 휘두르기 쿨타임 15% 감소\n이동 속도 +0.7 증가",
                applyAction = () => { player.meleeCooldown = Mathf.Max(0.18f, player.meleeCooldown * 0.85f); player.moveSpeed += 0.7f; }
            },
            new UpgradeOption {
                title = "[3] 생명력 강화",
                desc = "최대 HP +35 증가\n현재 HP 50 즉시 회복",
                applyAction = () => { player.maxHp += 35f; player.currentHp = Mathf.Min(player.maxHp, player.currentHp + 50f); }
            },
            new UpgradeOption {
                title = "[4] 대마법 증폭",
                desc = "마법탄·폭발·번개 스킬\n피해량 +30% 증가",
                applyAction = () => { player.skillDamageMultiplier += 0.3f; }
            },
            new UpgradeOption {
                title = "[5] 연쇄 번개 확장",
                desc = "R 스킬 연쇄 전이 대상 +2마리\nR 스킬 쿨타임 1초 감소",
                applyAction = () => { player.lightningChainCount += 2; player.skillRCooldown = Mathf.Max(2f, player.skillRCooldown - 1f); }
            },
            new UpgradeOption {
                title = "[6] 거대 화염 폭발",
                desc = "E 스킬 폭발 반경 +25%\nE 스킬 쿨타임 1초 감소",
                applyAction = () => { player.aoeRadius *= 1.25f; player.skillECooldown = Mathf.Max(2f, player.skillECooldown - 1f); }
            }
        };

        for (int i = 0; i < pool.Count; i++)
        {
            int rnd = Random.Range(i, pool.Count);
            var temp = pool[i];
            pool[i] = pool[rnd];
            pool[rnd] = temp;
        }

        currentOptions.Clear();
        for (int i = 0; i < 3; i++)
        {
            UpgradeOption opt = pool[i];
            opt.title = $"[{i + 1}] " + opt.title.Substring(4);
            currentOptions.Add(opt);

            cardTitleTexts[i].text = opt.title;
            cardDescTexts[i].text = opt.desc;

            int index = i;
            cardButtons[i].onClick.RemoveAllListeners();
            cardButtons[i].onClick.AddListener(() => SelectUpgradeCard(index));
        }

        isChoosingUpgrade = true;
        upgradePanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void SelectUpgradeCard(int index)
    {
        if (!isChoosingUpgrade || index < 0 || index >= currentOptions.Count) return;

        currentOptions[index].applyAction?.Invoke();
        isChoosingUpgrade = false;
        upgradePanel.SetActive(false);
        Time.timeScale = 1f;

        StartCoroutine(StartNextWaveRoutine());
    }

    public void OnPlayerDead()
    {
        if (gameOverText != null)
        {
            gameOverText.text = $"GAME OVER\n도달 웨이브: {currentWave}  |  총 처치: {totalKills}\n[R] 키를 눌러 다시 시작";
            gameOverText.gameObject.SetActive(true);
        }
    }

    private void UpdateHUD()
    {
        if (player == null) return;

        if (statusText != null)
        {
            string bossInfo = boss ? $"  BOSS {Mathf.CeilToInt(boss.currentHp)}/{boss.maxHp:F0}" : "";
            statusText.text =
                $"WAVE : {currentWave}   (남은 적: {Mathf.Max(0, enemiesRemaining)} | 처치: {totalKills}){bossInfo}\n" +
                $"HP   : {Mathf.CeilToInt(player.currentHp)} / {Mathf.CeilToInt(player.maxHp)}\n" +
                $"ATK  : {player.attackDamage:F0}   {(player.isBuffed ? "[광폭화 버프 활성!]" : "")}";
        }

        if (skillGuideText != null)
        {
            string projReady = player.rClickTimer <= 0 ? "준비됨" : $"{player.rClickTimer:F1}s";
            string eReady = player.eTimer <= 0 ? "준비됨" : $"{player.eTimer:F1}s";
            string rReady = player.rTimer <= 0 ? "준비됨" : $"{player.rTimer:F1}s";
            string spReady = player.spaceTimer <= 0 ? "준비됨" : $"{player.spaceTimer:F1}s";

            skillGuideText.text =
                $"[이동] WASD   [기본공격] 좌클릭   [Space] 회피 {player.DashTimer:F1}초\n" +
                $"[우클릭 / Q] 마법탄 ({projReady})   [E] 에임 위치 폭발 ({eReady})   [R] 연쇄번개 ({rReady})   [B] 광폭화 ({spReady})\n" +
                $"[F] 회전베기 {player.spinCD:F1}초   [C] 보호막 {player.guardCD:F1}초   [V] 부채꼴 마법탄 {player.fanCD:F1}초";
        }
    }
}


