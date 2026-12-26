using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace WebcamStream.EditorTools
{
    public class WebcamStreamWindow : EditorWindow
    {
        WebcamStreamSettings settings;
        SerializedObject serialized;
        string[] cameras = new string[0];
        Vector2 scroll;

        [MenuItem("Tools/WebCam Stream")]
        static void Open()
        {
            GetWindow<WebcamStreamWindow>("WebCam Stream").minSize = new Vector2(360, 480);
        }

        void OnEnable() => RefreshCameras();

        void OnFocus() => RefreshCameras();

        void RefreshCameras()
        {
            cameras = WebCamTexture.devices.Select(d => d.name).ToArray();
        }

        void OnGUI()
        {
            if (settings == null)
            {
                settings = SettingsAsset.GetOrCreate();
                serialized = new SerializedObject(settings);
            }
            serialized.Update();
            scroll = EditorGUILayout.BeginScrollView(scroll);

            EditorGUILayout.LabelField("Camera", EditorStyles.boldLabel);
            DrawCameraPopup();
            Draw("width", "height", "fps", "maxBitrateKbps");

            EditorGUILayout.Space();
            Draw("signalingPort", "discoveryPort", "senderAddress");

            EditorGUILayout.Space();
            DrawViewerScene();
            Draw("screenWidthMeters", "screenDistanceMeters");

            if (serialized.ApplyModifiedProperties())
                AssetDatabase.SaveAssetIfDirty(settings);

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "Settings are baked into the builds. Rebuild the sender and the viewer after changing the ports or the pairing key.",
                MessageType.Info);
            if (GUILayout.Button("New pairing key"))
            {
                serialized.FindProperty("pairingKey").stringValue = SettingsAsset.NewKey();
                serialized.ApplyModifiedProperties();
                AssetDatabase.SaveAssetIfDirty(settings);
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Latency test", EditorStyles.boldLabel);
            serialized.Update();
            Draw("measureLatency");
            if (serialized.ApplyModifiedProperties())
                AssetDatabase.SaveAssetIfDirty(settings);
            Button("Create Latency Test Scene", WebcamStreamBuilder.CreateLatencyTestScene);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Build", EditorStyles.boldLabel);
            Button("Configure XR (PCVR + Quest)", WebcamStreamBuilder.ConfigureXr);
            Button("Build PC Sender", WebcamStreamBuilder.BuildSender);
            Button("Build PCVR Viewer", WebcamStreamBuilder.BuildPcvrViewer);
            Button("Build Quest APK", WebcamStreamBuilder.BuildQuestViewer);

            EditorGUILayout.EndScrollView();
        }

        void DrawCameraPopup()
        {
            var property = serialized.FindProperty("cameraName");
            var names = cameras.ToList();
            var current = property.stringValue;
            var missing = !string.IsNullOrEmpty(current) && !names.Contains(current);
            if (missing) names.Add(current);

            // A slash would create a submenu in the popup.
            var labels = new[] { "(first available)" }
                .Concat(names.Select(n => n.Replace('/', '\u2215')))
                .ToArray();
            var index = string.IsNullOrEmpty(current) ? 0 : names.IndexOf(current) + 1;

            EditorGUILayout.BeginHorizontal();
            var selected = EditorGUILayout.Popup("Webcam", index, labels);
            if (GUILayout.Button("Refresh", GUILayout.Width(70))) RefreshCameras();
            EditorGUILayout.EndHorizontal();
            if (selected != index) property.stringValue = selected == 0 ? "" : names[selected - 1];

            if (missing)
                EditorGUILayout.HelpBox("This camera is not connected. The sender will use the first one it finds.",
                    MessageType.Warning);
        }

        void DrawViewerScene()
        {
            EditorGUILayout.LabelField("Viewer screen", EditorStyles.boldLabel);
            var property = serialized.FindProperty("viewerScene");
            var current = AssetDatabase.LoadAssetAtPath<SceneAsset>(property.stringValue);
            var chosen = (SceneAsset)EditorGUILayout.ObjectField("Viewer Scene", current, typeof(SceneAsset), false);
            if (chosen != current) property.stringValue = chosen == null ? "" : AssetDatabase.GetAssetPath(chosen);
            if (string.IsNullOrEmpty(property.stringValue))
                EditorGUILayout.LabelField(" ", "Empty: the default scene is generated.");
        }

        void Draw(params string[] properties)
        {
            foreach (var property in properties)
                EditorGUILayout.PropertyField(serialized.FindProperty(property));
        }

        // Builds run after the GUI pass, because they replace the open scene.
        static void Button(string label, Action action)
        {
            if (!GUILayout.Button(label)) return;
            EditorApplication.delayCall += () =>
            {
                try { action(); }
                catch (OperationCanceledException) { }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    EditorUtility.DisplayDialog("WebCam Stream", e.Message, "OK");
                }
            };
        }
    }
}
