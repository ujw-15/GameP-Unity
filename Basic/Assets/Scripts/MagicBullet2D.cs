using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class MagicBullet2D : MonoBehaviour
{
    private static readonly List<Collider2D> hits = new List<Collider2D>(64);
    private Vector2 dir;
    private float speed;
    private float damage;
    private GameObject impactVfxPrefab;

    public void Initialize(Vector2 direction, float spd, float dmg, GameObject impactPrefab = null)
    {
        dir = direction.normalized;
        speed = spd;
        damage = dmg;
        impactVfxPrefab = impactPrefab;
        Destroy(gameObject, 2.5f);
    }

    private void Update()
    {
        transform.Translate(dir * speed * Time.deltaTime);

        var filter = new ContactFilter2D();
        filter.SetLayerMask(Physics2D.DefaultRaycastLayers);
        filter.useTriggers = Physics2D.queriesHitTriggers;
        Physics2D.OverlapCircle(transform.position, .55f, filter, hits);
        foreach (var hit in hits)
        {
            EnemyAI2D enemy = hit.GetComponent<EnemyAI2D>();
            if (enemy != null)
            {
                enemy.TakeDamage(damage, dir * 6f);
                if (impactVfxPrefab != null)
                {
                    CombatFxPool.Show(impactVfxPrefab, transform.position, Quaternion.identity, .45f, true);
                }
                Destroy(gameObject);
                return;
            }
        }
    }
}


