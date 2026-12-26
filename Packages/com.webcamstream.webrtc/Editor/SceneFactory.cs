using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WebcamStream.EditorTools
{
    static class SceneFactory
    {
        const string Folder = "Assets/WebcamStream/Scenes";

        public static string CreateSender()
        {
            var scene = NewScene();
            CreateCamera();
            new GameObject("Webcam Sender").AddComponent<WebcamSender>();
            return Save(scene, "Sender");
        }

        public static string CreateViewer()
        {
            var scene = NewScene();
            var camera = CreateCamera();
            camera.gameObject.AddComponent<HeadTracker>();
            new GameObject("Webcam Viewer").AddComponent<WebcamViewer>().head = camera.transform;
            return Save(scene, "Viewer");
        }

        public static string CreateLatencyTest()
        {
            var scene = NewScene();
            var camera = CreateCamera();
            camera.gameObject.AddComponent<HeadTracker>();
            new GameObject("Latency Test").AddComponent<LatencyTest>();
            new GameObject("Webcam Sender").AddComponent<WebcamSender>();
            new GameObject("Webcam Viewer").AddComponent<WebcamViewer>().head = camera.transform;
            return Save(scene, "LatencyTest");
        }

        static Scene NewScene()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                throw new OperationCanceledException("Cancelled.");
            return EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        static Camera CreateCamera()
        {
            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.nearClipPlane = 0.05f;
            return camera;
        }

        static string Save(Scene scene, string name)
        {
            Directory.CreateDirectory(Folder);
            var path = $"{Folder}/{name}.unity";
            if (!EditorSceneManager.SaveScene(scene, path))
                throw new IOException("Could not save " + path);
            return path;
        }
    }
}
