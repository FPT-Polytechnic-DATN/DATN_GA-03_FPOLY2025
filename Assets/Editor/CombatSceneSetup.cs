using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CombatSceneSetup
{
    [MenuItem("Star Fall/Setup Rune Chest In Current Scene")]
    public static void SetupRuneChestInCurrentScene()
    {
        RuneAssetGenerator.Generate();
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var player = GameObject.Find("Player");
        if (player == null)
        {
            Debug.LogError("Không tìm thấy GameObject Player trong scene hiện tại.");
            return;
        }

        var stats = player.GetComponent<PlayerStats>();
        if (stats == null) stats = Undo.AddComponent<PlayerStats>(player);
        var inventory = player.GetComponent<RuneInventory>();
        if (inventory == null) inventory = Undo.AddComponent<RuneInventory>(player);
        var inventorySo = new SerializedObject(inventory);
        SetObjectProperty(inventorySo, "stats", stats);
        inventorySo.ApplyModifiedProperties();

        GameObject chest = CreateRuneChest(player.transform);
        if (chest == null) return;

        Selection.activeGameObject = chest;
        if (SceneView.lastActiveSceneView != null)
            SceneView.lastActiveSceneView.FrameSelected();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[Star Fall] Đã cấu hình rương Uruz và RuneInventory. Rương được chọn trong Hierarchy.", chest);
    }

    [MenuItem("Star Fall/Setup Combat Scene")]
    public static void Setup()
    {
        RuneAssetGenerator.Generate();
        EnsureTagAndLayer("Player", 6);
        EnsureTagAndLayer("Enemy", 7);

        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var player = GameObject.Find("Player");
        if (player == null)
        {
            Debug.LogError("Không tìm thấy GameObject Player trong scene.");
            return;
        }

        player.tag = "Player";
        player.layer = 6;

        var rb = player.GetComponent<Rigidbody2D>();
        if (rb == null) rb = player.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 2.5f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        if (player.GetComponent<BoxCollider2D>() == null)
            player.AddComponent<BoxCollider2D>();

        var playerStats = player.GetComponent<PlayerStats>();
        if (playerStats == null) playerStats = player.AddComponent<PlayerStats>();
        var runeInventory = player.GetComponent<RuneInventory>();
        if (runeInventory == null) runeInventory = player.AddComponent<RuneInventory>();
        var playerHealth = player.GetComponent<Health>();
        if (playerHealth == null) playerHealth = player.AddComponent<Health>();
        if (player.GetComponent<PlayerRespawn>() == null) player.AddComponent<PlayerRespawn>();
        var combat = player.GetComponent<PlayerCombat>();
        if (combat == null) combat = player.AddComponent<PlayerCombat>();

        var groundCheck = FindOrCreateChild(player.transform, "GroundCheck", new Vector3(0f, -0.55f, 0f));
        var attackPoint = FindOrCreateChild(player.transform, "AttackPoint", new Vector3(0.8f, 0f, 0f));
        var upPoint = FindOrCreateChild(player.transform, "UpPoint", new Vector3(0f, 0.8f, 0f));
        var downPoint = FindOrCreateChild(player.transform, "DownPoint", new Vector3(0f, -0.8f, 0f));
        var slashSpawn = FindOrCreateChild(player.transform, "SlashSpawn", new Vector3(0.9f, 0f, 0f));

        var ground = GameObject.Find("Ground");
        if (ground == null)
        {
            ground = GameObject.CreatePrimitive(PrimitiveType.Quad);
            ground.name = "Ground";
            UnityEngine.Object.DestroyImmediate(ground.GetComponent<MeshRenderer>());
            UnityEngine.Object.DestroyImmediate(ground.GetComponent<MeshFilter>());
            var box = ground.AddComponent<BoxCollider2D>();
            box.size = Vector2.one;
        }
        ground.layer = LayerMask.NameToLayer("Ground");

        var slashPrefab = CreateSlashPrefab();

        var playerController = player.GetComponent<PlayerController>();
        if (playerController != null)
        {
            var so = new SerializedObject(playerController);
            SetObjectProperty(so, "groundCheck", groundCheck);
            SetFloatProperty(so, "groundCheckRadius", 0.2f);
            SetLayerMaskProperty(so, "groundLayer", LayerMask.GetMask("Ground"));
            so.ApplyModifiedProperties();
        }

        var inventorySo = new SerializedObject(runeInventory);
        SetObjectProperty(inventorySo, "stats", playerStats);
        inventorySo.ApplyModifiedProperties();
        var healthSo = new SerializedObject(playerHealth);
        SetObjectProperty(healthSo, "stats", playerStats);
        healthSo.ApplyModifiedProperties();

        var combatSo = new SerializedObject(combat);
        SetObjectProperty(combatSo, "attackPoint", attackPoint);
        SetObjectProperty(combatSo, "upPoint", upPoint);
        SetObjectProperty(combatSo, "downPoint", downPoint);
        SetObjectProperty(combatSo, "slashSpawn", slashSpawn);
        SetObjectProperty(combatSo, "slashPrefab", slashPrefab);
        SetLayerMaskProperty(combatSo, "enemyLayer", LayerMask.GetMask("Enemy"));
        SetLayerMaskProperty(combatSo, "groundLayer", LayerMask.GetMask("Ground"));
        SetObjectProperty(combatSo, "groundCheck", groundCheck);
        combatSo.ApplyModifiedProperties();

        GameObject enemy = null;
        foreach (var candidate in GameObject.FindGameObjectsWithTag("Enemy"))
        {
            if (candidate.GetComponent<EnemyAI>() != null)
            {
                enemy = candidate;
                break;
            }
        }

        if (enemy == null)
        {
            enemy = new GameObject("Enemy");
            enemy.transform.position = new Vector3(2.5f, -1.55f, 0f);
            enemy.tag = "Enemy";
            enemy.layer = 7;

            var enemySprite = enemy.AddComponent<SpriteRenderer>();
            enemySprite.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd")
                ?? AssetDatabase.GetBuiltinExtraResource<Sprite>("Sprites/Square.psd");
            enemySprite.color = Color.red;

            var enemyRb = enemy.AddComponent<Rigidbody2D>();
            enemyRb.bodyType = RigidbodyType2D.Dynamic;
            enemyRb.gravityScale = 2.5f;
            enemyRb.freezeRotation = true;
            enemyRb.interpolation = RigidbodyInterpolation2D.Interpolate;
            enemyRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            enemy.AddComponent<BoxCollider2D>();
        }

        enemy.tag = "Enemy";
        enemy.layer = 7;
        if (enemy.GetComponent<Rigidbody2D>() == null) enemy.AddComponent<Rigidbody2D>();
        if (enemy.GetComponent<Collider2D>() == null) enemy.AddComponent<BoxCollider2D>();
        var enemyHealthComponents = enemy.GetComponents<Health>();
        if (enemyHealthComponents.Length == 0) enemy.AddComponent<Health>();
        for (int i = 1; i < enemyHealthComponents.Length; i++)
            UnityEngine.Object.DestroyImmediate(enemyHealthComponents[i]);

        var enemyAttack = FindOrCreateChild(enemy.transform, "AttackPoint", new Vector3(0.7f, 0f, 0f));
        var ai = enemy.GetComponent<EnemyAI>();
        if (ai == null) ai = enemy.AddComponent<EnemyAI>();
        var aiSo = new SerializedObject(ai);
        SetObjectProperty(aiSo, "player", player.transform);
        SetObjectProperty(aiSo, "attackPoint", enemyAttack);
        SetRuneDropPool(aiSo, "runeDropPool", new[]
        {
            AssetDatabase.LoadAssetAtPath<RuneData>("Assets/Resources/Runes/Rune_Fehu.asset"),
            AssetDatabase.LoadAssetAtPath<RuneData>("Assets/Resources/Runes/Rune_Uruz.asset"),
            AssetDatabase.LoadAssetAtPath<RuneData>("Assets/Resources/Runes/Rune_Raidho.asset")
        });
        SetLayerMaskProperty(aiSo, "playerLayer", LayerMask.GetMask("Player"));
        SetLayerMaskProperty(aiSo, "groundLayer", LayerMask.GetMask("Ground"));
        aiSo.ApplyModifiedProperties();

        foreach (var existingHealth in player.GetComponents<Health>())
        {
            if (existingHealth != playerHealth)
                UnityEngine.Object.DestroyImmediate(existingHealth);
        }

        CreateRunePickup(player.transform);
        CreateRuneChest(player.transform);
        EnsureSecondSampleCheckpoint(scene);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[Star Fall] Đã setup Player, Enemy và điểm đánh trong scene.");
    }

    private static void EnsureSecondSampleCheckpoint(UnityEngine.SceneManagement.Scene scene)
    {
        if (scene.name != "SampleScene") return;

        var checkpoints = UnityEngine.Object.FindObjectsByType<Checkpoint>(FindObjectsSortMode.None);
        if (checkpoints.Length > 1) return;

        var checkpoint = new GameObject("Checkpoint_Destination");
        checkpoint.transform.position = new Vector3(10.49f, -1.15f, 0f);
        var renderer = checkpoint.AddComponent<SpriteRenderer>();
        renderer.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("Sprites/Square.psd");
        renderer.color = new Color(0.25f, 0.75f, 0.35f, 1f);
        var collider = checkpoint.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = new Vector2(1.5f, 2f);
        checkpoint.AddComponent<Checkpoint>();
    }

    private static void CreateRunePickup(Transform player)
    {
        if (UnityEngine.Object.FindObjectsByType<RunePickup>(FindObjectsSortMode.None).Length > 0) return;

        RuneData rune = AssetDatabase.LoadAssetAtPath<RuneData>("Assets/Resources/Runes/Rune_Fehu.asset");
        if (rune == null)
        {
            Debug.LogWarning("Không tìm thấy Rune_Fehu.asset; bỏ qua tạo RunePickup.");
            return;
        }

        var pickup = new GameObject("RunePickup_Fehu");
        pickup.transform.position = player.position + new Vector3(1.5f, 0.5f, 0f);
        var renderer = pickup.AddComponent<SpriteRenderer>();
        renderer.sprite = rune.icon != null
            ? rune.icon
            : AssetDatabase.GetBuiltinExtraResource<Sprite>("Sprites/Square.psd");
        renderer.color = new Color(1f, 0.75f, 0.2f, 1f);
        var collider = pickup.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        var body = pickup.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        var pickupScript = pickup.AddComponent<RunePickup>();
        var pickupSo = new SerializedObject(pickupScript);
        SetObjectProperty(pickupSo, "rune", rune);
        pickupSo.ApplyModifiedProperties();
    }

    private static GameObject CreateRuneChest(Transform player)
    {
        if (player == null)
        {
            Debug.LogError("Không thể tạo RuneChest vì Player chưa được gán.");
            return null;
        }

        RuneData rune = AssetDatabase.LoadAssetAtPath<RuneData>("Assets/Resources/Runes/Rune_Uruz.asset");
        if (rune == null)
        {
            Debug.LogError("Không tìm thấy Rune_Uruz.asset trong Assets/Resources/Runes.");
            return null;
        }

        RuneChest[] existingChests = UnityEngine.Object.FindObjectsByType<RuneChest>(FindObjectsSortMode.None);
        bool created = existingChests.Length == 0;
        GameObject chest;
        if (created)
        {
            chest = new GameObject("RuneChest_Uruz");
            Undo.RegisterCreatedObjectUndo(chest, "Setup Rune Chest");
        }
        else
        {
            chest = existingChests[0].gameObject;
            Undo.RecordObject(chest, "Setup Rune Chest");
            Undo.RecordObject(chest.transform, "Setup Rune Chest");
        }

        chest.name = "RuneChest_Uruz";
        chest.transform.position = player.position + new Vector3(2f, 0.2f, 0f);
        chest.transform.localScale = new Vector3(1.25f, 1f, 1f);
        chest.SetActive(true);

        var renderer = chest.GetComponent<SpriteRenderer>();
        if (renderer == null) renderer = Undo.AddComponent<SpriteRenderer>(chest);
        else Undo.RecordObject(renderer, "Setup Rune Chest");
        renderer.sprite = rune.icon != null
            ? rune.icon
            : AssetDatabase.GetBuiltinExtraResource<Sprite>("Sprites/Square.psd");
        renderer.color = new Color(1f, 0.55f, 0.12f, 1f);
        renderer.sortingOrder = 20;

        var collider = chest.GetComponent<Collider2D>() as BoxCollider2D;
        if (collider == null) collider = Undo.AddComponent<BoxCollider2D>(chest);
        else Undo.RecordObject(collider, "Setup Rune Chest");
        collider.enabled = true;
        collider.isTrigger = true;
        collider.size = new Vector2(1f, 1f);
        collider.offset = Vector2.zero;

        var body = chest.GetComponent<Rigidbody2D>();
        if (body == null) body = Undo.AddComponent<Rigidbody2D>(chest);
        else Undo.RecordObject(body, "Setup Rune Chest");
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;

        var chestScript = chest.GetComponent<RuneChest>();
        if (chestScript == null) chestScript = Undo.AddComponent<RuneChest>(chest);
        else Undo.RecordObject(chestScript, "Setup Rune Chest");
        var chestSo = new SerializedObject(chestScript);
        SetObjectProperty(chestSo, "rune", rune);
        SetObjectProperty(chestSo, "openedSprite", null);
        var id = chestSo.FindProperty("chestId");
        if (id != null) id.stringValue = "sample_rune_chest_uruz";
        chestSo.ApplyModifiedProperties();
        EditorUtility.SetDirty(chest);

        return chest;
    }

    private static SwordSlash CreateSlashPrefab()
    {
        string directory = "Assets/Prefab";
        if (!AssetDatabase.IsValidFolder(directory))
            AssetDatabase.CreateFolder("Assets", "Prefab");

        string path = directory + "/SwordSlash.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<SwordSlash>(path);
        if (existing != null) return existing;

        var go = new GameObject("SwordSlash");
        var sprite = go.AddComponent<SpriteRenderer>();
        sprite.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("Sprites/Square.psd");
        sprite.color = new Color(0.3f, 0.8f, 1f, 0.9f);
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(0.8f, 0.25f);
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        var slash = go.AddComponent<SwordSlash>();

        var so = new SerializedObject(slash);
        SetLayerMaskProperty(so, "damageLayers", LayerMask.GetMask("Enemy"));
        SetLayerMaskProperty(so, "groundLayers", LayerMask.GetMask("Ground"));
        so.ApplyModifiedProperties();

        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        UnityEngine.Object.DestroyImmediate(go);
        return prefab.GetComponent<SwordSlash>();
    }

    private static Transform FindOrCreateChild(Transform parent, string name, Vector3 localPosition)
    {
        var found = parent.Find(name);
        if (found != null)
        {
            found.localPosition = localPosition;
            return found;
        }

        var go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.localPosition = localPosition;
        return go.transform;
    }

    private static void EnsureTagAndLayer(string name, int layer)
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var tags = tagManager.FindProperty("tags");
        bool foundTag = name == "Player";
        for (int i = 0; i < tags.arraySize; i++)
            if (tags.GetArrayElementAtIndex(i).stringValue == name) foundTag = true;
        if (!foundTag)
        {
            tags.InsertArrayElementAtIndex(tags.arraySize);
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = name;
        }

        var layers = tagManager.FindProperty("layers");
        layers.GetArrayElementAtIndex(layer).stringValue = name;
        tagManager.ApplyModifiedProperties();
    }

    private static void SetObjectProperty(SerializedObject so, string name, UnityEngine.Object value)
    {
        var property = so.FindProperty(name);
        if (property != null) property.objectReferenceValue = value;
    }

    private static void SetFloatProperty(SerializedObject so, string name, float value)
    {
        var property = so.FindProperty(name);
        if (property != null) property.floatValue = value;
    }

    private static void SetLayerMaskProperty(SerializedObject so, string name, LayerMask value)
    {
        var property = so.FindProperty(name);
        if (property != null) property.intValue = value;
    }

    private static void SetRuneDropPool(SerializedObject so, string propertyName, RuneData[] runes)
    {
        var property = so.FindProperty(propertyName);
        if (property == null) return;

        property.arraySize = 0;
        foreach (RuneData rune in runes)
        {
            if (rune == null) continue;
            int index = property.arraySize++;
            property.GetArrayElementAtIndex(index).objectReferenceValue = rune;
        }
    }
}
