using UnityEngine;

public class CoinCamera : MonoBehaviour
{
    [SerializeField] Transform player;

    void LateUpdate()
    {
        if (player == null) return;
        transform.position = new Vector3(player.position.x, player.position.y, transform.position.z);
    }
}
