using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class CoinPlayer : MonoBehaviour
{
    [SerializeField, Min(0)] float speed = 5f;
    [SerializeField] TMP_Text scoreText;
    Rigidbody2D body;
    InputAction move;
    int score;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.gravityScale = 0;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        move = new InputAction("Move", InputActionType.Value);
        BindKeys("w", "s", "a", "d");
        BindKeys("upArrow", "downArrow", "leftArrow", "rightArrow");
        move.AddBinding("<Gamepad>/leftStick");
        ShowScore();
    }

    void BindKeys(string up, string down, string left, string right)
    {
        move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/" + up)
            .With("Down", "<Keyboard>/" + down)
            .With("Left", "<Keyboard>/" + left)
            .With("Right", "<Keyboard>/" + right);
    }

    void OnEnable() => move.Enable();
    void OnDisable() => move.Disable();
    void OnDestroy() => move?.Dispose();

    void FixedUpdate()
    {
        Vector2 direction = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);
        body.MovePosition(body.position + direction * speed * Time.fixedDeltaTime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out PickupCoin coin) && coin.TryCollect())
        {
            score++;
            ShowScore();
        }
    }

    void ShowScore()
    {
        if (scoreText != null) scoreText.text = $"Score: {score}";
        else Debug.LogWarning("Assign Score Text to CoinPlayer.", this);
    }
}
