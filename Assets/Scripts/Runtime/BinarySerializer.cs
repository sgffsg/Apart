using System;
using System.IO;
using UnityEngine;

namespace Scripts.Runtime
{
    public static class BinarySerializer
    {
        public static void Serialize<T>(string path, T data)
        {
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string json = JsonUtility.ToJson(data, true);
            string temporaryPath = path + ".tmp";
            
            File.WriteAllText(temporaryPath, json);
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            File.Move(temporaryPath, path);
        }

        public static T Deserialize<T>(string path)
        {
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("Save file not found.", path);
            }

            string json = File.ReadAllText(path);
            return JsonUtility.FromJson<T>(json);
        }

        public static bool TryDeserialize<T>(string path, out T data)
        {
            data = default;
            if (!File.Exists(path))
            {
                return false;
            }

            try
            {
                data = Deserialize<T>(path);
                return data != null;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Failed to deserialize " + path + ": " + exception.Message);
                return false;
            }
        }
    }
}
