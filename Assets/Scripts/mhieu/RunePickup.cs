using UnityEngine;
using UnityEngine.Events;

/// <summary>Rune nằm trong màn chơi (trên bệ đá, sau câu đố, trong phòng bí mật...). Chạm vào là nhặt.</summary>
[RequireComponent(typeof(Collider2D))]
public class RunePickup : MonoBehaviour
{
    [SerializeField] private RuneData rune;
    [Tooltip("Gắn âm thanh, hiệu ứng hạt, popup lore...")]
    [SerializeField] private UnityEvent onCollected;

    public void Initialize(RuneData data)
    {
        rune = data;
    }

    public static RunePickup Spawn(RuneData data, Vector3 position, Sprite fallbackSprite = null)
    {
        if (data == null)
        {
            Debug.LogError("[RunePickup] Không thể tạo rune rơi vì RuneData đang trống.");
            return null;
        }

        var pickup = new GameObject("RunePickup_" + data.displayName);
        pickup.transform.position = position;

        var renderer = pickup.AddComponent<SpriteRenderer>();
        renderer.sprite = data.icon != null ? data.icon : fallbackSprite;
        renderer.color = new Color(1f, 0.75f, 0.2f, 1f);
        if (renderer.sprite == null)
            Debug.LogWarning("[RunePickup] Rune không có icon và không có sprite dự phòng; pickup sẽ không nhìn thấy.", pickup);

        var collider = pickup.AddComponent<CircleCollider2D>();
        collider.isTrigger = true;
        collider.radius = 0.35f;

        var body = pickup.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;

        var script = pickup.AddComponent<RunePickup>();
        script.Initialize(data);
        return script;
    }

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Start()
    {
        // Sau khi load game, rune đã nhặt thì không xuất hiện lại
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null && player.TryGetComponent(out RuneInventory inv) && inv.Has(rune))
            Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        RuneInventory inv = other.GetComponentInParent<RuneInventory>();
        if (inv == null) return;

        if (inv.AddRune(rune))
        {
            onCollected?.Invoke();
            Destroy(gameObject);
        }
    }
}
