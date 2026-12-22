using System;
using System.IO;
using UnityEngine;

namespace NexusKnight.Core
{
    /// <summary>
    /// Serializable player progression, economy, and weapon upgrade state
    /// persisted between play sessions.
    /// </summary>
    [Serializable]
    public class GameSaveData
    {
        public float credits = 0f;
        public int highestLevelUnlocked = 1;
        public int currentLevel = 1;
        public int selectedWeaponIndex = 0;
        public int[] weaponLevels = new int[] { 1, 0, 0, 0, 0 };
        public int heroArmorLevel = 1;
        public int heroSpeedLevel = 1;
        public int spacecraftArmorLevel = 1;
        public int spacecraftThrusterLevel = 1;
        public bool gameCompleted = false;
        public float musicVolume = 0.35f;
        public float sfxVolume = 0.65f;
        public bool musicMuted = false;
        public bool sfxMuted = false;
    }

    /// <summary>
    /// Handles saving and loading <see cref="GameSaveData"/> to JSON in persistentDataPath.
    /// </summary>
    public static class SaveSystem
    {
        private static string SaveFilePath =>
            Path.Combine(Application.persistentDataPath, "nexus_knight_save.json");

        public static GameSaveData Load()
        {
            if (File.Exists(SaveFilePath))
            {
                try
                {
                    string json = File.ReadAllText(SaveFilePath);
                    GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);
                    if (data != null)
                    {
                        EnsureArraySize(data);
                        return data;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[SaveSystem] Failed to load save file, using defaults: {ex.Message}");
                }
            }

            return new GameSaveData();
        }

        public static void Save(GameSaveData data)
        {
            if (data == null) return;
            EnsureArraySize(data);

            try
            {
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(SaveFilePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Failed to write save file: {ex.Message}");
            }
        }

        public static void DeleteSave()
        {
            if (File.Exists(SaveFilePath))
            {
                File.Delete(SaveFilePath);
            }
        }

        private static void EnsureArraySize(GameSaveData data)
        {
            const int weaponCount = 5;
            if (data.weaponLevels == null || data.weaponLevels.Length < weaponCount)
            {
                int[] resized = new int[weaponCount];
                resized[0] = 1;
                if (data.weaponLevels != null)
                {
                    Array.Copy(data.weaponLevels, resized, Mathf.Min(data.weaponLevels.Length, weaponCount));
                }
                data.weaponLevels = resized;
            }
        }
    }
}
