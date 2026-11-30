using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class SaveSlotSelection : MonoBehaviour
{
    private static readonly string[] SlotIds = { "slot1", "slot2", "slot3" };
    private static readonly string[] SlotTitles = { "HÀNH TRÌNH I", "HÀNH TRÌNH II", "HÀNH TRÌNH III" };

    private int selectedSlot;
    private bool pickerVisible;
    private bool deleteConfirmation;
    private bool initialized;
    private float previousTimeScale = 1f;
    private PlayerController playerController;
    private PlayerCombat playerCombat;
    private bool previousControllerLock;
    private bool previousCombatLock;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateForGameLaunch()
    {
        var root = new GameObject("Save Slot Selection");
        DontDestroyOnLoad(root);
        root.AddComponent<SaveSlotSelection>();
    }

    private void Awake()
    {
        selectedSlot = GetSlotIndex(SaveManager.Instance.ActiveSlot);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (pickerVisible) RestoreGameplay();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (initialized) return;

        initialized = true;
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            playerController = player.GetComponentInParent<PlayerController>();
            playerCombat = player.GetComponentInParent<PlayerCombat>();
        }

        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        if (playerController != null)
        {
            previousControllerLock = playerController.InputLocked;
            playerController.InputLocked = true;
        }
        if (playerCombat != null)
        {
            previousCombatLock = playerCombat.InputLocked;
            playerCombat.InputLocked = true;
        }

        pickerVisible = true;
    }

    private void OnGUI()
    {
        if (!pickerVisible) return;

        float width = Mathf.Min(760f, Screen.width - 32f);
        float height = Mathf.Min(430f, Screen.height - 32f);
        Rect panel = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
        GUI.Box(panel, GUIContent.none);

        float padding = 28f;
        GUI.Label(new Rect(panel.x + padding, panel.y + 22f, width - padding * 2f, 42f),
            "STAR FALL  /  CHỌN HÀNH TRÌNH", HeaderStyle());
        GUI.Label(new Rect(panel.x + padding, panel.y + 66f, width - padding * 2f, 30f),
            "Mỗi hành trình có túi rune và tiến trình riêng.", BodyStyle());

        float gap = 14f;
        float cardWidth = (width - padding * 2f - gap * 2f) / 3f;
        float cardY = panel.y + 122f;
        float cardHeight = 126f;
        for (int i = 0; i < SlotIds.Length; i++)
        {
            Rect card = new Rect(panel.x + padding + i * (cardWidth + gap), cardY, cardWidth, cardHeight);
            bool exists = SaveManager.SlotHasSave(SlotIds[i]);
            string state = exists ? "ĐÃ LƯU" : "HÀNH TRÌNH MỚI";
            string status = i == selectedSlot ? "ĐANG CHỌN" : "CHỌN SLOT";
            Color oldColor = GUI.backgroundColor;
            GUI.backgroundColor = i == selectedSlot ? new Color(0.75f, 0.48f, 0.19f) : new Color(0.18f, 0.2f, 0.24f);
            if (GUI.Button(card, SlotTitles[i] + "\n" + state + "\n\n" + status, CardStyle()))
                Select(i);
            GUI.backgroundColor = oldColor;
        }

        float buttonsY = panel.y + height - 76f;
        Rect deleteButton = new Rect(panel.x + padding, buttonsY, 170f, 42f);
        Rect playButton = new Rect(panel.x + width - padding - 220f, buttonsY, 220f, 42f);
        Color previousColor = GUI.backgroundColor;
        GUI.backgroundColor = new Color(0.36f, 0.17f, 0.15f);
        if (GUI.Button(deleteButton, "XÓA SLOT NÀY", ButtonStyle()))
            deleteConfirmation = true;
        GUI.backgroundColor = new Color(0.75f, 0.48f, 0.19f);
        if (GUI.Button(playButton, "BẮT ĐẦU CHƠI", ButtonStyle()))
            StartGame();
        GUI.backgroundColor = previousColor;

        if (deleteConfirmation) DrawDeleteConfirmation(panel);
    }

    private void DrawDeleteConfirmation(Rect panel)
    {
        Rect dialog = new Rect(panel.x + panel.width * 0.5f - 190f, panel.y + panel.height * 0.5f - 78f, 380f, 156f);
        GUI.Box(dialog, GUIContent.none);
        GUI.Label(new Rect(dialog.x + 18f, dialog.y + 18f, dialog.width - 36f, 54f),
            "Xóa vĩnh viễn dữ liệu của slot này?", BodyStyle());

        Rect cancel = new Rect(dialog.x + 18f, dialog.y + 94f, 150f, 40f);
        Rect confirm = new Rect(dialog.x + dialog.width - 168f, dialog.y + 94f, 150f, 40f);
        if (GUI.Button(cancel, "HỦY", ButtonStyle())) deleteConfirmation = false;
        Color oldColor = GUI.backgroundColor;
        GUI.backgroundColor = new Color(0.55f, 0.2f, 0.16f);
        if (GUI.Button(confirm, "XÓA", ButtonStyle()))
        {
            SaveManager.Instance.DeleteSave();
            deleteConfirmation = false;
        }
        GUI.backgroundColor = oldColor;
    }

    private void Select(int index)
    {
        selectedSlot = index;
        SaveManager.SelectSlot(SlotIds[index]);
    }

    private void StartGame()
    {
        SaveManager.SelectSlot(SlotIds[selectedSlot]);
        pickerVisible = false;
        deleteConfirmation = false;
        RestoreGameplay();
    }

    private void RestoreGameplay()
    {
        Time.timeScale = previousTimeScale;
        if (playerController != null) playerController.InputLocked = previousControllerLock;
        if (playerCombat != null) playerCombat.InputLocked = previousCombatLock;
    }

    private static int GetSlotIndex(string slotId)
    {
        for (int i = 0; i < SlotIds.Length; i++)
            if (SlotIds[i] == slotId) return i;
        return 0;
    }

    private static GUIStyle HeaderStyle()
    {
        return new GUIStyle(GUI.skin.label)
        {
            fontSize = 25,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.95f, 0.78f, 0.48f) }
        };
    }

    private static GUIStyle BodyStyle()
    {
        return new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.83f, 0.84f, 0.86f) }
        };
    }

    private static GUIStyle CardStyle()
    {
        return new GUIStyle(GUI.skin.button)
        {
            fontSize = 17,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            normal = { textColor = Color.white },
            hover = { textColor = new Color(1f, 0.9f, 0.68f) }
        };
    }

    private static GUIStyle ButtonStyle()
    {
        return new GUIStyle(GUI.skin.button)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white }
        };
    }
}
