using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public class GameSaveData
{
    public string sceneName;
    public float posX, posY;
    public RuneSaveData runes = new RuneSaveData();
    public List<string> flags = new List<string>(); // boss đã hạ, câu đố đã giải, ghi chép đã nhặt...
}

/// <summary>
/// Lưu tiến trình tại checkpoint (vị trí, rune, cờ thế giới) vào file JSON.
/// Chết -> nạp lại scene, quái hồi sinh, mọi thứ chưa lưu bị hoàn tác.
/// </summary>
public class SaveManager : MonoBehaviour
{
    private static SaveManager instance;
    public static SaveManager Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("SaveManager");
                instance = go.AddComponent<SaveManager>();
                DontDestroyOnLoad(go);
            }
            return instance;
        }
    }

    public GameSaveData Data { get; private set; } = new GameSaveData();
    /// <summary>True khi scene vừa nạp xong cần áp dụng dữ liệu lưu lên player.</summary>
    public bool PendingApply { get; private set; }
    public string ActiveSlot { get; private set; } = "slot1";
    public bool HasSave => File.Exists(FilePath);

    public static bool SlotHasSave(string slotName)
    {
        string slot = SanitizeSlot(slotName);
        string path = Path.Combine(Application.persistentDataPath, "save_" + slot + ".json");
        return File.Exists(path) || (slot == "slot1" && File.Exists(Path.Combine(Application.persistentDataPath, "savegame.json")));
    }

    private readonly HashSet<string> flags = new HashSet<string>();
    private string FilePath => Path.Combine(Application.persistentDataPath, "save_" + ActiveSlot + ".json");
    private string LegacyFilePath => Path.Combine(Application.persistentDataPath, "savegame.json");
    private const string ActiveSlotPreference = "active_save_slot";

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
        ActiveSlot = SanitizeSlot(PlayerPrefs.GetString(ActiveSlotPreference, "slot1"));
        LoadFromDisk();
    }

    public static void SelectSlot(string slotName)
    {
        string slot = SanitizeSlot(slotName);
        PlayerPrefs.SetString(ActiveSlotPreference, slot);
        PlayerPrefs.Save();

        if (instance != null && instance.ActiveSlot != slot)
        {
            instance.ActiveSlot = slot;
            instance.PendingApply = false;
            instance.LoadFromDisk();

            RuneInventory inventory = FindFirstObjectByType<RuneInventory>();
            if (inventory != null)
            {
                if (instance.HasSave) instance.RestoreRunesForCurrentScene(inventory);
                else inventory.LoadSaveData(new RuneSaveData());
            }

            foreach (RuneChest chest in FindObjectsByType<RuneChest>(FindObjectsSortMode.None))
                chest.RefreshForSelectedSlot();
        }
    }

    private static string SanitizeSlot(string slotName)
    {
        if (string.IsNullOrWhiteSpace(slotName)) return "slot1";

        char[] invalid = Path.GetInvalidFileNameChars();
        string sanitized = slotName.Trim();
        foreach (char character in invalid)
            sanitized = sanitized.Replace(character.ToString(), string.Empty);

        return string.IsNullOrWhiteSpace(sanitized) ? "slot1" : sanitized;
    }

    // ---------- CỜ THẾ GIỚI ----------
    // Ví dụ: SaveManager.Instance.SetFlag("boss_area1"); if (HasFlag("puzzle_gate_2")) mở cổng ngay.
    public void SetFlag(string id) => flags.Add(id);
    public bool HasFlag(string id) => flags.Contains(id);

    // ---------- LƯU ----------
    public bool Save(Vector2 respawnPosition, RuneInventory runes)
    {
        Data.sceneName = SceneManager.GetActiveScene().name;
        Data.posX = respawnPosition.x;
        Data.posY = respawnPosition.y;
        if (runes != null) Data.runes = runes.GetSaveData();
        Data.flags = new List<string>(flags);
        return WriteSaveFile();
    }

    public bool SaveProgress(Vector2 currentPosition, RuneInventory runes)
    {
        if (string.IsNullOrEmpty(Data.sceneName))
        {
            Data.sceneName = SceneManager.GetActiveScene().name;
            Data.posX = currentPosition.x;
            Data.posY = currentPosition.y;
        }

        if (runes != null) Data.runes = runes.GetSaveData();
        Data.flags = new List<string>(flags);
        return WriteSaveFile();
    }

    public void RestoreRunesForCurrentScene(RuneInventory runes)
    {
        if (runes == null || !HasSave || Data.runes == null) return;

        runes.LoadSaveData(Data.runes);
    }

    private bool WriteSaveFile()
    {
        try
        {
            File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true));
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError("[Save] Không ghi được file: " + e.Message);
            return false;
        }
    }

    // ---------- TẢI ----------
    private void LoadFromDisk()
    {
        Data = new GameSaveData();
        flags.Clear();

        string sourcePath = FilePath;
        if (!File.Exists(sourcePath) && ActiveSlot == "slot1" && File.Exists(LegacyFilePath))
            sourcePath = LegacyFilePath;
        if (!File.Exists(sourcePath)) return;

        try
        {
            Data = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(sourcePath)) ?? new GameSaveData();
            if (Data.runes == null) Data.runes = new RuneSaveData();
            if (Data.flags == null) Data.flags = new List<string>();
            foreach (string f in Data.flags)
                if (!string.IsNullOrEmpty(f)) flags.Add(f);

            if (sourcePath == LegacyFilePath)
                File.Move(LegacyFilePath, FilePath);
        }
        catch (Exception e)
        {
            Debug.LogError("[Save] Không thể tải file lưu: " + e.Message);
            Data = new GameSaveData();
            flags.Clear();
        }
    }

    /// <summary>Dùng cho nút "Tiếp tục" ở menu chính và khi nhân vật chết.</summary>
    public void RequestLoad()
    {
        Time.timeScale = 1f;

        if (string.IsNullOrEmpty(Data.sceneName))
        {
            // Chưa từng chạm checkpoint: chơi lại scene hiện tại từ đầu
            flags.Clear();
            PendingApply = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }

        // Hoàn tác mọi cờ đặt sau lần lưu cuối
        flags.Clear();
        foreach (string f in Data.flags) flags.Add(f);

        PendingApply = true;
        SceneManager.LoadScene(Data.sceneName);
    }

    /// <summary>PlayerRespawn gọi sau khi scene nạp xong.</summary>
    public void ApplyTo(GameObject player)
    {
        PendingApply = false;

        player.transform.position = new Vector3(Data.posX, Data.posY, player.transform.position.z);

        if (player.TryGetComponent(out RuneInventory runes)) runes.LoadSaveData(Data.runes);
        if (player.TryGetComponent(out Health health)) health.ResetHealth(); // hồi sinh đầy máu
    }

    public void DeleteSave()
    {
        try
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
            if (ActiveSlot == "slot1" && File.Exists(LegacyFilePath)) File.Delete(LegacyFilePath);
        }
        catch (Exception e)
        {
            Debug.LogError("[Save] Không xóa được file lưu: " + e.Message);
            return;
        }

        Data = new GameSaveData();
        flags.Clear();
        PendingApply = false;

        RuneInventory inventory = FindFirstObjectByType<RuneInventory>();
        if (inventory != null) inventory.LoadSaveData(new RuneSaveData());

        foreach (RuneChest chest in FindObjectsByType<RuneChest>(FindObjectsSortMode.None))
            chest.RefreshForSelectedSlot();

        Debug.Log("[Save] Đã xóa toàn bộ tiến trình của " + ActiveSlot + ".");
    }
}
