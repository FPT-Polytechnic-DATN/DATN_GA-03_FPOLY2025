using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Checkpoint kiêm bàn thờ rune.
/// - Bước vào vùng: lưu game, mở quyền đổi rune.
/// - Bấm E: nghỉ (hồi đầy máu, lưu lại). Gắn UnityEvent onRest để mở UI rune.
/// Đặt trước đoạn khó và trước phòng boss như tài liệu thiết kế.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour
{
    [Tooltip("Vị trí hồi sinh. Để trống = vị trí của chính checkpoint")]
    [SerializeField] private Transform respawnPoint;
    [SerializeField] private bool autoSaveOnEnter = true;
    [SerializeField] private UnityEvent onActivated;
    [SerializeField] private UnityEvent onRest;

    private Health playerHealth;
    private RuneInventory playerRunes;
    private bool playerInside;
    private bool menuOpen;
    private bool previousPlayerInputLock;
    private bool previousCombatInputLock;
    private float previousTimeScale = 1f;
    private PlayerController playerController;
    private PlayerCombat playerCombat;
    private Vector2 teleportScroll;
    private Vector2 runeScroll;

    private Vector2 RespawnPosition => respawnPoint != null ? respawnPoint.position : transform.position;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        GameObject player = other.GetComponentInParent<PlayerController>()?.gameObject ?? other.gameObject;
        ActivateForPlayer(player, autoSaveOnEnter);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        playerInside = false;
        if (!menuOpen && playerRunes != null) playerRunes.AtAltar = false;
    }

    private void Update()
    {
        if (!playerInside) return;

        if (menuOpen)
        {
            if (MenuClosePressed()) CloseMenu();
            return;
        }

        if (MenuOpenPressed()) OpenMenu();
    }

    private void ActivateForPlayer(GameObject player, bool save)
    {
        playerHealth = player.GetComponentInParent<Health>();
        playerRunes = player.GetComponentInParent<RuneInventory>();
        playerController = player.GetComponentInParent<PlayerController>();
        playerCombat = player.GetComponentInParent<PlayerCombat>();
        playerInside = true;

        if (playerRunes != null) playerRunes.AtAltar = true;
        if (playerHealth != null && !playerHealth.IsDead) playerHealth.Heal(playerHealth.Max);
        if (save) SaveGame();
        onActivated?.Invoke();
    }

    private void OpenMenu()
    {
        menuOpen = true;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;

        if (playerController != null)
        {
            previousPlayerInputLock = playerController.InputLocked;
            playerController.InputLocked = true;
        }
        if (playerCombat != null)
        {
            previousCombatInputLock = playerCombat.InputLocked;
            playerCombat.InputLocked = true;
        }
    }

    private void CloseMenu()
    {
        menuOpen = false;
        Time.timeScale = previousTimeScale;

        if (playerController != null) playerController.InputLocked = previousPlayerInputLock;
        if (playerCombat != null) playerCombat.InputLocked = previousCombatInputLock;
        if (playerRunes != null && !playerInside) playerRunes.AtAltar = false;
    }

    private void OnGUI()
    {
        if (!playerInside) return;
        if (!menuOpen)
        {
            GUI.Label(new Rect(Screen.width * 0.5f - 115f, Screen.height - 70f, 230f, 32f),
                "Checkpoint: nhấn F để nghỉ / dịch chuyển");
            return;
        }

        Rect window = new Rect(Screen.width * 0.5f - 240f, Screen.height * 0.5f - 230f, 480f, 460f);
        GUI.Window(GetInstanceID(), window, DrawMenu, "Checkpoint - F / Esc để đóng");
    }

    private void DrawMenu(int windowId)
    {
        GUILayout.Label("Đã hồi đầy máu và lưu tại checkpoint.");
        GUILayout.Space(8f);
        GUILayout.Label(playerRunes != null
            ? string.Format("Rune: {0}/{1} điểm đang dùng", playerRunes.UsedCapacity, playerRunes.Capacity)
            : "Không tìm thấy RuneInventory trên Player.");

        runeScroll = GUILayout.BeginScrollView(runeScroll, GUILayout.Height(180f));
        if (playerRunes != null)
        {
            foreach (RuneData rune in playerRunes.Owned)
            {
                if (rune == null) continue;
                GUILayout.BeginHorizontal("box");
                string status = playerRunes.IsEquipped(rune) ? "Đang gắn" : "Chưa gắn";
                GUILayout.BeginVertical();
                GUILayout.Label(string.Format("{0} {1} ({2}, {3} điểm) - {4}", rune.glyph,
                    rune.displayName, rune.rarity, rune.cost, status));
                string effect = rune.BuildEffectSummary();
                if (!string.IsNullOrEmpty(effect)) GUILayout.Label(effect);
                GUILayout.EndVertical();

                bool equipped = playerRunes.IsEquipped(rune);
                string reason = null;
                bool canChange = equipped || playerRunes.CanEquip(rune, out reason);
                GUI.enabled = canChange;
                if (GUILayout.Button(equipped ? "Tháo" : "Gắn", GUILayout.Width(75f)))
                {
                    bool changed = equipped ? playerRunes.Unequip(rune) : playerRunes.Equip(rune);
                    if (changed)
                    {
                        if (playerHealth != null) playerHealth.Heal(playerHealth.Max);
                        SaveGame();
                    }
                }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
                if (!equipped && !canChange && !string.IsNullOrEmpty(reason))
                    GUILayout.Label(reason);
            }

            if (playerRunes.Owned.Count == 0)
                GUILayout.Label("Chưa có rune. Hãy nhặt rune hoặc mở rương trước.");
        }
        GUILayout.EndScrollView();

        GUILayout.Space(8f);
        GUILayout.Label("Dịch chuyển đến checkpoint trong scene này:");
        teleportScroll = GUILayout.BeginScrollView(teleportScroll, GUILayout.Height(130f));
        Checkpoint[] checkpoints = FindObjectsByType<Checkpoint>(FindObjectsSortMode.None);
        bool foundDestination = false;
        foreach (Checkpoint checkpoint in checkpoints)
        {
            if (checkpoint == this || checkpoint.gameObject.scene != SceneManager.GetActiveScene()) continue;
            foundDestination = true;
            if (GUILayout.Button("Đi tới: " + checkpoint.gameObject.name))
                TeleportTo(checkpoint);
        }
        if (!foundDestination) GUILayout.Label("Chưa có checkpoint đích khác trong scene.");
        GUILayout.EndScrollView();

        if (GUILayout.Button("Đóng", GUILayout.Height(30f))) CloseMenu();
        GUI.DragWindow(new Rect(0f, 0f, 10000f, 24f));
    }

    private void TeleportTo(Checkpoint destination)
    {
        if (destination == null || playerController == null) return;

        GameObject player = playerController.gameObject;
        if (playerRunes != null) playerRunes.AtAltar = false;
        player.transform.position = destination.RespawnPosition;
        if (playerHealth != null && !playerHealth.IsDead) playerHealth.Heal(playerHealth.Max);

        playerInside = false;
        CloseMenu();
        destination.ActivateForPlayer(player, true);
        destination.OpenMenu();
    }

    private void SaveGame() => SaveManager.Instance.Save(RespawnPosition, playerRunes);

    private bool MenuOpenPressed()
    {
        bool pressed = false;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null) pressed |= Keyboard.current.fKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        pressed |= Input.GetKeyDown(KeyCode.F);
#endif
        return pressed;
    }

    private static bool MenuClosePressed()
    {
        bool pressed = false;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
            pressed |= Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.fKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        pressed |= Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.F);
#endif
        return pressed;
    }
}
