using System;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;

namespace WebcamStream.EditorTools
{
    static class SettingsAsset
    {
        const string Folder = "Assets/WebcamStream/Resources";
        const string AssetPath = Folder + "/" + WebcamStreamSettings.ResourceName + ".asset";

        public static WebcamStreamSettings GetOrCreate()
        {
            var settings = AssetDatabase.LoadAssetAtPath<WebcamStreamSettings>(AssetPath);
            if (settings == null)
            {
                Directory.CreateDirectory(Folder);
                AssetDatabase.Refresh();
                settings = ScriptableObject.CreateInstance<WebcamStreamSettings>();
                settings.pairingKey = NewKey();
                AssetDatabase.CreateAsset(settings, AssetPath);
                AssetDatabase.SaveAssets();
            }
            else if (string.IsNullOrEmpty(settings.pairingKey))
            {
                settings.pairingKey = NewKey();
                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssets();
            }
            return settings;
        }

        public static string NewKey()
        {
            var bytes = new byte[16];
            using (var random = RandomNumberGenerator.Create()) random.GetBytes(bytes);
            return Convert.ToBase64String(bytes);
        }
    }
}
