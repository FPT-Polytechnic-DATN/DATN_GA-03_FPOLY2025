using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Collider2D))]
public class RuneChest : MonoBehaviour
{
    [SerializeField] private RuneData rune;
    [SerializeField] private string chestId = "rune_chest_01";
    [SerializeField] private Sprite openedSprite;

    private Collider2D trigger;
    private SpriteRenderer spriteRenderer;
    private Sprite closedSprite;
    private Color closedColor;
    private RuneInventory playerInventory;
    private bool playerInside;
    private bool isOpened;
    private int playerColliderCount;

    private void Awake()
    {
        trigger = GetComponent<Collider2D>();
        trigger.isTrigger = true;
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            closedSprite = spriteRenderer.sprite;
            closedColor = spriteRenderer.color;
        }
    }

    private void Start()
    {
        if (string.IsNullOrWhiteSpace(chestId))
        {
            Debug.LogError("[RuneChest] Chest ID đang trống. Hãy đặt ID riêng cho mỗi rương.", this);
            return;
        }

        RefreshForSelectedSlot();
    }

    public void RefreshForSelectedSlot()
    {
        isOpened = false;
        playerInside = false;
        playerColliderCount = 0;
        playerInventory = null;

        if (trigger != null) trigger.enabled = true;
        if (spriteRenderer != null)
        {
            spriteRenderer.sprite = closedSprite;
            spriteRenderer.color = closedColor;
        }

        SaveManager saveManager = SaveManager.Instance;
        if (!saveManager.HasFlag(chestId)) return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        RuneInventory inventory = player != null ? player.GetComponent<RuneInventory>() : null;
        if (rune != null && inventory != null && !inventory.Has(rune))
        {
            inventory.AddRune(rune);
            if (!saveManager.SaveProgress(inventory.transform.position, inventory))
                Debug.LogWarning("[RuneChest] Đã khôi phục rune từ dữ liệu rương cũ nhưng không lưu được tiến trình.", this);
        }

        SetOpened();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        playerInventory = player.GetComponent<RuneInventory>();
        if (playerInventory == null) return;

        playerColliderCount++;
        playerInside = true;
        if (!isOpened)
            Debug.Log("[RuneChest] Nhấn E để mở rương.", this);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerController>() == null) return;

        playerColliderCount = Mathf.Max(0, playerColliderCount - 1);
        if (playerColliderCount > 0) return;

        playerInside = false;
        playerInventory = null;
    }

    private void Update()
    {
        if (!playerInside || isOpened || !InteractPressed()) return;

        if (rune == null)
        {
            Debug.LogError("[RuneChest] Chưa gán RuneData cho rương.", this);
            return;
        }

        if (playerInventory == null)
        {
            Debug.LogError("[RuneChest] Không tìm thấy RuneInventory trên Player.", this);
            return;
        }

        bool alreadyOwned = playerInventory.Has(rune);
        if (!alreadyOwned && !playerInventory.AddRune(rune))
        {
            Debug.LogWarning("[RuneChest] Không thêm được rune vào inventory.", this);
            return;
        }

        SaveManager saveManager = SaveManager.Instance;
        saveManager.SetFlag(chestId);
        bool saved = saveManager.SaveProgress(playerInventory.transform.position, playerInventory);
        SetOpened();
        if (!saved)
        {
            Debug.LogWarning("[RuneChest] Đã mở rương nhưng không lưu được tiến trình xuống ổ đĩa.", this);
        }
        else if (alreadyOwned)
        {
            Debug.LogFormat(this, "[RuneChest] Đã mở rương chứa {0}; rune này đã có trong túi.", rune.displayName);
        }
        else
        {
            Debug.LogFormat(this, "[RuneChest] Đã mở rương và nhận rune {0}; tiến trình đã được lưu.", rune.displayName);
        }
    }

    private void SetOpened()
    {
        isOpened = true;
        if (spriteRenderer != null)
        {
            if (openedSprite != null)
                spriteRenderer.sprite = openedSprite;
            else
                spriteRenderer.color = Color.gray;
        }
        if (trigger != null)
            trigger.enabled = false;
    }

    private static bool InteractPressed()
    {
        bool pressed = false;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
            pressed |= Keyboard.current.eKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        pressed |= Input.GetKeyDown(KeyCode.E);
#endif
        return pressed;
    }
}
