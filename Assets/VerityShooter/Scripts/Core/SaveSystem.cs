using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace VerityShooter.Core
{
    public enum GameQuality
    {
        Low = 0,
        Medium = 1,
        High = 2
    }

    public enum GameState
    {
        Booting,
        MainMenu,
        Playing,
        Paused,
        GameOver,
        Victory
    }

    [Serializable]
    public class GameSettings
    {
        public float mouseSensitivity = 1.0f;
        public float verticalSensitivity = 1.0f;
        public bool invertY = false;
        public float masterVolume = 0.85f;
        public float musicVolume = 0.55f;
        public float sfxVolume = 0.85f;
        public float fieldOfView = 74f;
        public int quality = (int)GameQuality.Medium;
        public bool headBob = true;
        public bool showFps = false;

        // Display
        public int resolutionWidth = 1920;
        public int resolutionHeight = 1080;
        public int fullscreenMode = 1; // 0 = windowed, 1 = borderless fullscreen, 2 = exclusive fullscreen
        public bool vsync = false;
        public int fpsLimit = 0; // 0 = unlimited, otherwise 30/60/120

        public float Sensitivity => Mathf.Clamp(mouseSensitivity, 0.15f, 3.0f);
        public float VerticalSensitivity => Mathf.Clamp(verticalSensitivity, 0.15f, 3.0f);
        public GameQuality Quality => (GameQuality)Mathf.Clamp(quality, 0, 2);

        public GameSettings Clone()
        {
            return new GameSettings
            {
                mouseSensitivity = mouseSensitivity,
                verticalSensitivity = verticalSensitivity,
                invertY = invertY,
                masterVolume = masterVolume,
                musicVolume = musicVolume,
                sfxVolume = sfxVolume,
                fieldOfView = fieldOfView,
                quality = quality,
                headBob = headBob,
                showFps = showFps,
                resolutionWidth = resolutionWidth,
                resolutionHeight = resolutionHeight,
                fullscreenMode = fullscreenMode,
                vsync = vsync,
                fpsLimit = fpsLimit
            };
        }
    }

    [Serializable]
    public class SaveData
    {
        public int version = 2;
        public int bestScore = 0;
        public int bestWave = 0;
        public int totalKills = 0;
        public int veritymani = 0;
        public int runs = 0;
        public int selectedWeapon = 0;
        public bool bossDefeated = false;
        public bool secretFound = false;
        public List<int> unlockedWeapons = new List<int> { 0 };
        public List<int> unlockedItems = new List<int>();
        public List<int> weaponLevels = new List<int>();
        public List<string> achievements = new List<string>();

        public bool IsWeaponUnlocked(int slot)
        {
            if (unlockedWeapons == null) unlockedWeapons = new List<int>();
            return unlockedWeapons.Contains(slot);
        }

        public bool IsItemUnlocked(int id)
        {
            if (unlockedItems == null) unlockedItems = new List<int>();
            return unlockedItems.Contains(id);
        }

        public void UnlockWeapon(int slot)
        {
            if (unlockedWeapons == null) unlockedWeapons = new List<int>();
            if (!unlockedWeapons.Contains(slot)) unlockedWeapons.Add(slot);
            EnsureWeaponLevels(slot + 1);
            if (GetWeaponLevel(slot) <= 0) SetWeaponLevel(slot, 1);
        }

        public void UnlockItem(int id)
        {
            if (unlockedItems == null) unlockedItems = new List<int>();
            if (!unlockedItems.Contains(id)) unlockedItems.Add(id);
        }

        public void EnsureWeaponLevels(int count)
        {
            if (weaponLevels == null) weaponLevels = new List<int>();
            while (weaponLevels.Count < count) weaponLevels.Add(1);
        }

        public int GetWeaponLevel(int slot)
        {
            if (weaponLevels == null || slot < 0 || slot >= weaponLevels.Count) return 1;
            return Mathf.Max(1, weaponLevels[slot]);
        }

        public void SetWeaponLevel(int slot, int level)
        {
            if (slot < 0) return;
            EnsureWeaponLevels(slot + 1);
            weaponLevels[slot] = Mathf.Max(1, level);
        }

        public bool HasAchievement(string id)
        {
            if (achievements == null) achievements = new List<string>();
            return achievements.Contains(id);
        }

        public bool UnlockAchievement(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (achievements == null) achievements = new List<string>();
            if (achievements.Contains(id)) return false;
            achievements.Add(id);
            return true;
        }
    }

    public static class SaveSystem
    {
        private const string SettingsFile = "verity_settings.json";
        private const string ProgressFile = "verity_progress.json";

        public static string Folder
        {
            get
            {
                string path = Path.Combine(Application.persistentDataPath, "VerityShooter");
                if (!Directory.Exists(path)) Directory.CreateDirectory(path);
                return path;
            }
        }

        public static GameSettings LoadSettings()
        {
            return LoadJson<GameSettings>(Path.Combine(Folder, SettingsFile)) ?? new GameSettings();
        }

        public static void SaveSettings(GameSettings settings)
        {
            SaveJson(Path.Combine(Folder, SettingsFile), settings);
        }

        public static SaveData LoadProgress()
        {
            SaveData data = LoadJson<SaveData>(Path.Combine(Folder, ProgressFile));
            if (data == null) data = new SaveData();
            if (data.unlockedWeapons == null) data.unlockedWeapons = new List<int> { 0 };
            if (!data.unlockedWeapons.Contains(0)) data.unlockedWeapons.Add(0);
            if (data.unlockedItems == null) data.unlockedItems = new List<int>();
            if (data.weaponLevels == null) data.weaponLevels = new List<int>();
            if (data.achievements == null) data.achievements = new List<string>();
            data.EnsureWeaponLevels(12);
            for (int i = 0; i < data.weaponLevels.Count; i++)
            {
                if (data.weaponLevels[i] < 1) data.weaponLevels[i] = 1;
            }
            data.veritymani = Mathf.Max(0, data.veritymani);
            data.bestScore = Mathf.Max(0, data.bestScore);
            data.bestWave = Mathf.Max(0, data.bestWave);
            data.totalKills = Mathf.Max(0, data.totalKills);
            data.selectedWeapon = Mathf.Clamp(data.selectedWeapon, 0, 11);
            if (data.version < 2) data.version = 2;
            return data;
        }

        public static void SaveProgress(SaveData data)
        {
            SaveJson(Path.Combine(Folder, ProgressFile), data);
        }

        private static T LoadJson<T>(string path) where T : class
        {
            try
            {
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return null;
                return JsonUtility.FromJson<T>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[VerityShooter] Could not read " + path + ": " + e.Message);
                return null;
            }
        }

        private static void SaveJson<T>(string path, T data)
        {
            try
            {
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(path, json);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[VerityShooter] Could not write " + path + ": " + e.Message);
            }
        }
    }
}
