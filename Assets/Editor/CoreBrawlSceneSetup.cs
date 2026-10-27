using System.IO;
using CoreBrawl;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CoreBrawlSceneSetup
{
    public const string ScenePath = "Assets/Scenes/CoreBrawl.unity";
    static CoreBrawlSceneSetup() { EditorApplication.update += Poll; }
    static void Poll()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!File.Exists("Temp/CoreBrawl.scene-request")) return;
        File.Delete("Temp/CoreBrawl.scene-request");
        OpenScene();
    }
    [MenuItem("Core Brawl/Open Prototype Scene")]
    public static void OpenScene()
    {
        if (File.Exists(ScenePath))
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath); return;
        }
        // Preserve existing scenes and unsaved work while creating the new asset.
        var previous = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        var camera = new GameObject("Main Camera").AddComponent<Camera>();
        camera.tag = "MainCamera"; camera.orthographic = true; camera.orthographicSize = 9;
        camera.transform.position = new Vector3(0, 1, -10);
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.035f,.052f,.085f);
        camera.gameObject.AddComponent<AudioListener>();
        new GameObject("Core Brawl - Game Controller").AddComponent<CoreBrawlGame>();
        var preview = new GameObject("Arena Preview (editor only)").AddComponent<ArenaScenePreview>();
        preview.gameObject.tag = "EditorOnly";
        EditorSceneManager.SaveScene(scene, ScenePath);
        var entries = new System.Collections.Generic.List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
        foreach (var entry in EditorBuildSettings.scenes)
            if (entry.path != ScenePath) entries.Add(new EditorBuildSettingsScene(entry.path, false));
        EditorBuildSettings.scenes = entries.ToArray();
        if (previous.IsValid() && !previous.isDirty) EditorSceneManager.CloseScene(previous, true);
        Selection.activeGameObject = preview.gameObject;
        var view = SceneView.lastActiveSceneView;
        if (view != null) { view.in2DMode = true; view.LookAt(new Vector3(0, 1, 0), Quaternion.identity, 12); view.Repaint(); }
        AssetDatabase.SaveAssets();
        Debug.Log("Core Brawl scene saved: " + ScenePath + ". Scene view = arena preview; Play = playable game.");
    }
}

[CustomEditor(typeof(ArenaScenePreview))]
public class ArenaScenePreviewInspector : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox("편집 모드의 아레나 배치 미리보기입니다. Map과 Preview Time으로 3개 맵을 확인하세요. 플레이 화면은 Game Controller의 IMGUI 코드에서 그립니다. 이 미리보기의 Transform을 바꿔도 실제 전투 배치는 바뀌지 않습니다.", MessageType.Info);
        DrawDefaultInspector();
        if (GUILayout.Button("실제 화면 미리보기 열기")) CoreBrawlScreenPreview.Open();
        if (GUILayout.Button("Play 게임 실행")) EditorApplication.isPlaying = true;
    }
}

public class CoreBrawlScreenPreview : EditorWindow
{
    CoreBrawlGame preview;
    int page, map;
    [MenuItem("Core Brawl/Screen Preview")]
    public static void Open()
    {
        var window = GetWindow<CoreBrawlScreenPreview>("Core Brawl Preview");
        window.minSize = new Vector2(1280, 825);
        window.position = new Rect(180, 90, 1280, 825);
    }
    void OnEnable()
    {
        minSize = new Vector2(1280, 825);
        var go = new GameObject("Core Brawl Screen Preview") { hideFlags = HideFlags.HideAndDontSave };
        preview = go.AddComponent<CoreBrawlGame>();
    }
    void OnDisable() { if (preview != null) DestroyImmediate(preview.gameObject); }
    void OnGUI()
    {
        EditorGUILayout.HelpBox("읽기 전용 화면 미리보기 · 실제 조작과 LAN 연결은 Play에서 실행합니다.", MessageType.Info);
        page = GUILayout.Toolbar(page, new[] { "Main Menu", "Character Select", "Battle" });
        map = EditorGUILayout.Popup("Arena", map, ArenaSimulation.MapNames);
        Rect area = GUILayoutUtility.GetRect(1280, 720);
        if (preview == null) return;
        var matrix = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(new Vector3(area.x, area.y, 0), Quaternion.identity, Vector3.one);
        preview.DrawEditorPreview(page, map, 1280, 720);
        GUI.matrix = matrix;
    }
}
