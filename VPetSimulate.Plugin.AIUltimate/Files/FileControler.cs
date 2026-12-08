using System;
using System.Text.Json;
using System.IO;

namespace VPetSimulator.Plugin.AIUltimate.Files
{
    internal class FileControler
    {
        public FileControler() { }

        public static void SaveFiles(object inst, string filename)
        {
            string json = ConversionFilesToJson(inst);
            string filePath = Path.Combine(Environment.CurrentDirectory, filename);
            SaveJsonToFile(json, filePath);
        }

        public static string ConversionFilesToJson(object obj)
        {

            var options = new JsonSerializerOptions { WriteIndented = true };
            string jsonString = JsonSerializer.Serialize(obj, options);
            return jsonString;
        }

        public static string SaveJsonToFile(string jsonString, string filePath)
        {
            File.WriteAllText(filePath, jsonString);
            return filePath;
        }

        public static T? ReadJsonFromFile<T>(string filePath)
        {
            if (!File.Exists(filePath)) return default;
            string jsonString = File.ReadAllText(filePath);
            T? obj = JsonSerializer.Deserialize<T>(jsonString);
            return obj;
        }
    }
}