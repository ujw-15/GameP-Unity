using UnityEngine;

[RequireComponent(typeof(CircleCollider2D))]
public class PickupCoin : MonoBehaviour
{
    [SerializeField] Transform visual;
    [SerializeField] float degreesPerSecond = 180f;
    [SerializeField, Range(0f, 0.9f)] float pulseAmount = 0.15f;
    [SerializeField, Min(0)] float pulsesPerSecond = 1f;
    Vector3 baseScale;
    bool collected;

    void Awake()
    {
        GetComponent<CircleCollider2D>().isTrigger = true;
        BindVisual();
    }

    void BindVisual()
    {
        // Duplicated coins may still reference the original coin.
        if (!visual || visual.GetComponentInParent<PickupCoin>() != this)
        {
            visual = transform;
            foreach (var sprite in GetComponentsInChildren<SpriteRenderer>())
            {
                if (sprite.GetComponentInParent<PickupCoin>() != this) continue;
                visual = sprite.transform;
                break;
            }
        }
        baseScale = visual.localScale;
    }

    void Update()
    {
        if (!visual) BindVisual();
        float angle = Time.time * degreesPerSecond * Mathf.Deg2Rad;
        float width = Mathf.Lerp(0.18f, 1f, Mathf.Abs(Mathf.Cos(angle)));
        float wave = Mathf.Sin(Time.time * pulsesPerSecond * 2f * Mathf.PI);
        Vector3 scale = baseScale * (1f + pulseAmount * wave);
        scale.x *= width;
        visual.localScale = scale;
    }

    public bool TryCollect()
    {
        if (collected) return false;
        collected = true;
        gameObject.SetActive(false);
        Destroy(gameObject);
        return true;
    }
}

