#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using AiManager.Runtime;
using UnityEditor;
using UnityEngine;

namespace AiManager.Editor
{
    // ────────────────────────────────────────────────────────────────────────────
    // AI Behavior JSON Editor Window
    // ────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Editor window for creating and editing <c>ai_behaviors.json</c> in StreamingAssets.
    /// Open via <b>JSON Editors → AI Manager</b> or via the Manager Inspector button.
    /// </summary>
    public class AiJsonEditorWindow : EditorWindow
    {
        private const string JsonFolderName   = "ai_behaviors";
        private const string JsonSaveFileName = "ai_behaviors.json";

        private AiBehaviorEditorBridge   _bridge;
        private UnityEditor.Editor       _bridgeEditor;
        private Vector2                  _scroll;
        private string                   _status;
        private bool                     _statusError;

        [MenuItem("JSON Editors/AI Manager")]
        public static void ShowWindow() =>
            GetWindow<AiJsonEditorWindow>("AI Behavior JSON");

        private void OnEnable()
        {
            _bridge = CreateInstance<AiBehaviorEditorBridge>();
            Load();
        }

        private void OnDisable()
        {
            if (_bridgeEditor != null) DestroyImmediate(_bridgeEditor);
            if (_bridge      != null) DestroyImmediate(_bridge);
        }

        private void OnGUI()
        {
            DrawToolbar();

            if (!string.IsNullOrEmpty(_status))
                EditorGUILayout.HelpBox(_status, _statusError ? MessageType.Error : MessageType.Info);

            if (_bridge == null) return;
            if (_bridgeEditor == null)
                _bridgeEditor = UnityEditor.Editor.CreateEditor(_bridge);

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            _bridgeEditor.OnInspectorGUI();
            EditorGUILayout.EndScrollView();
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            EditorGUILayout.LabelField(
                $"StreamingAssets/{JsonFolderName}/",
                EditorStyles.miniLabel);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Load", EditorStyles.toolbarButton, GUILayout.Width(50))) Load();
            if (GUILayout.Button("Save", EditorStyles.toolbarButton, GUILayout.Width(50))) Save();
            EditorGUILayout.EndHorizontal();
        }

        private void Load()
        {
            string folderPath = Path.Combine(Application.streamingAssetsPath, JsonFolderName);
            try
            {
                var list = new List<AiBehaviorDefinition>();
                if (Directory.Exists(folderPath))
                {
                    foreach (var file in Directory.GetFiles(folderPath, "*.json", SearchOption.TopDirectoryOnly))
                    {
                        var w = JsonUtility.FromJson<AiBehaviorEditorWrapper>(File.ReadAllText(file));
                        if (w?.behaviors != null) list.AddRange(w.behaviors);
                    }
                }
                else
                {
                    Directory.CreateDirectory(folderPath);
                    File.WriteAllText(Path.Combine(folderPath, JsonSaveFileName), JsonUtility.ToJson(new AiBehaviorEditorWrapper(), true));
                    AssetDatabase.Refresh();
                }
                _bridge.behaviors = list;
                if (_bridgeEditor != null) { DestroyImmediate(_bridgeEditor); _bridgeEditor = null; }
                _status = $"Loaded {list.Count} AI behaviors from {JsonFolderName}/.";
                _statusError = false;
            }
            catch (Exception e) { _status = $"Load error: {e.Message}"; _statusError = true; }
        }

        private void Save()
        {
            try
            {
                string folderPath = Path.Combine(Application.streamingAssetsPath, JsonFolderName);
                if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);
                var w = new AiBehaviorEditorWrapper { behaviors = _bridge.behaviors.ToArray() };
                var path = Path.Combine(folderPath, JsonSaveFileName);
                File.WriteAllText(path, JsonUtility.ToJson(w, true));
                AssetDatabase.Refresh();
                _status = $"Saved {_bridge.behaviors.Count} AI behaviors to {JsonFolderName}/{JsonSaveFileName}.";
                _statusError = false;
            }
            catch (Exception e) { _status = $"Save error: {e.Message}"; _statusError = true; }
        }
    }

    // ── ScriptableObject bridge ──────────────────────────────────────────────
    internal class AiBehaviorEditorBridge : ScriptableObject
    {
        public List<AiBehaviorDefinition> behaviors = new List<AiBehaviorDefinition>();
    }

    // ── Local wrapper mirrors the internal AiBehaviorManifestJson ────────────
    [Serializable]
    internal class AiBehaviorEditorWrapper
    {
        public AiBehaviorDefinition[] behaviors = Array.Empty<AiBehaviorDefinition>();
    }
}
#endif
