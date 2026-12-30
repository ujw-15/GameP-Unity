using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class CameraFollow2D : MonoBehaviour
{
    public Transform target;
    public float smoothSpeed = 6f;

    private Vector3 lastOffset;
    private void LateUpdate()
    {
        if (target == null) return;
        Vector3 desired = new Vector3(
            Mathf.Clamp(target.position.x, -4f, 4f),
            Mathf.Clamp(target.position.y, -2.5f, 2.5f),
            -10f
        );
        var center = Vector3.Lerp(transform.position-lastOffset,desired,smoothSpeed*Time.deltaTime);
        lastOffset=CombatFeedback.active ? CombatFeedback.active.Offset() : Vector3.zero;
        transform.position=center+lastOffset;
    }
}
