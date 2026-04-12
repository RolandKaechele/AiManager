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
        private const string JsonFileName = "ai_behaviors.json";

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
                Path.Combine("StreamingAssets", JsonFileName),
                EditorStyles.miniLabel);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Load", EditorStyles.toolbarButton, GUILayout.Width(50))) Load();
            if (GUILayout.Button("Save", EditorStyles.toolbarButton, GUILayout.Width(50))) Save();
            EditorGUILayout.EndHorizontal();
        }

        private void Load()
        {
            var path = Path.Combine(Application.streamingAssetsPath, JsonFileName);
            try
            {
                if (!File.Exists(path))
                {
                    File.WriteAllText(path, JsonUtility.ToJson(new AiBehaviorEditorWrapper(), true));
                    AssetDatabase.Refresh();
                }

                var w = JsonUtility.FromJson<AiBehaviorEditorWrapper>(File.ReadAllText(path));
                _bridge.behaviors = new List<AiBehaviorDefinition>(
                    w.behaviors ?? Array.Empty<AiBehaviorDefinition>());

                if (_bridgeEditor != null) { DestroyImmediate(_bridgeEditor); _bridgeEditor = null; }

                _status     = $"Loaded {_bridge.behaviors.Count} AI behaviors.";
                _statusError = false;
            }
            catch (Exception e)
            {
                _status     = $"Load error: {e.Message}";
                _statusError = true;
            }
        }

        private void Save()
        {
            try
            {
                var w    = new AiBehaviorEditorWrapper { behaviors = _bridge.behaviors.ToArray() };
                var path = Path.Combine(Application.streamingAssetsPath, JsonFileName);
                File.WriteAllText(path, JsonUtility.ToJson(w, true));
                AssetDatabase.Refresh();
                _status     = $"Saved {_bridge.behaviors.Count} behaviors to {JsonFileName}.";
                _statusError = false;
            }
            catch (Exception e)
            {
                _status     = $"Save error: {e.Message}";
                _statusError = true;
            }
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
