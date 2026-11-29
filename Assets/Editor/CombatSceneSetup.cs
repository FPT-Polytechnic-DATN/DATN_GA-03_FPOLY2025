using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CombatSceneSetup
{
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
        player.transform.position = new Vector3(0f, -1.55f, 0f);

        var rb = player.GetComponent<Rigidbody2D>();
        if (rb == null) rb = player.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 2.5f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        if (player.GetComponent<BoxCollider2D>() == null)
            player.AddComponent<BoxCollider2D>();

        if (player.GetComponent<PlayerStats>() == null) player.AddComponent<PlayerStats>();
        if (player.GetComponent<RuneInventory>() == null) player.AddComponent<RuneInventory>();
        if (player.GetComponent<Health>() == null) player.AddComponent<Health>();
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

        var enemy = GameObject.Find("Enemy");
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
            enemy.AddComponent<Health>();

            var enemyAttack = FindOrCreateChild(enemy.transform, "AttackPoint", new Vector3(0.7f, 0f, 0f));
            var ai = enemy.AddComponent<EnemyAI>();
            var aiSo = new SerializedObject(ai);
            SetObjectProperty(aiSo, "player", player.transform);
            SetObjectProperty(aiSo, "attackPoint", enemyAttack);
            SetLayerMaskProperty(aiSo, "playerLayer", LayerMask.GetMask("Player"));
            SetLayerMaskProperty(aiSo, "groundLayer", LayerMask.GetMask("Ground"));
            aiSo.ApplyModifiedProperties();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[Star Fall] Đã setup Player, Enemy và điểm đánh trong scene.");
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
        bool foundTag = false;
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
}
