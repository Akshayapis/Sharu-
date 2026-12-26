using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using RoyalSheru.Core;

namespace RoyalSheru.Save
{
    [Serializable]
    public class VehiclePaintData
    {
        public string vehicleId;
        public string paintName;

        public VehiclePaintData() { }
        public VehiclePaintData(string id, string name)
        {
            vehicleId = id;
            paintName = name;
        }
    }

    [Serializable]
    public class RoyalSheruSaveData
    {
        public int money = 25000;
        public int missionsCompleted;
        public List<string> completedMissions = new List<string>();
        public List<string> unlockedVehicles = new List<string> { "royal_sedan", "street_bike" };
        public string selectedVehicle = "royal_sedan";
        public string vehiclePaint = "Royal Red";
        public List<VehiclePaintData> vehiclePaints = new List<VehiclePaintData>();
        public string appearance = "Royal White";
        public string weapon = "RoyalBaton";
        public float musicVolume = 0.65f;
        public float sfxVolume = 0.8f;
        public int graphicsQuality = 1;
        public bool rainEnabled;
        public int wantedLevel;
        public float playSeconds;
    }

    /// <summary>JSON save data is kept both in PlayerPrefs and persistentDataPath for reliability on Android.</summary>
    public class SaveSystem : MonoBehaviour
    {
        public RoyalSheruSaveData Data { get; private set; }
        public event Action<RoyalSheruSaveData> Changed;
        private string FilePath => Path.Combine(Application.persistentDataPath, "royal_sheru_save.json");

        private void Awake()
        {
            Data = new RoyalSheruSaveData();
            Load();
        }

        public void Load()
        {
            string json = null;
            try
            {
                if (File.Exists(FilePath)) json = File.ReadAllText(FilePath);
                if (string.IsNullOrEmpty(json)) json = PlayerPrefs.GetString(GameConstants.SaveKey, string.Empty);
                if (!string.IsNullOrEmpty(json))
                {
                    RoyalSheruSaveData loaded = JsonUtility.FromJson<RoyalSheruSaveData>(json);
                    if (loaded != null) Data = loaded;
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Royal Sheru save could not be read; using a safe profile. " + exception.Message);
                Data = new RoyalSheruSaveData();
            }
            Normalize();
            Changed?.Invoke(Data);
        }

        private void Normalize()
        {
            if (Data.completedMissions == null) Data.completedMissions = new List<string>();
            if (Data.unlockedVehicles == null) Data.unlockedVehicles = new List<string>();
            if (!Data.unlockedVehicles.Contains("royal_sedan")) Data.unlockedVehicles.Add("royal_sedan");
            if (!Data.unlockedVehicles.Contains("street_bike")) Data.unlockedVehicles.Add("street_bike");
            if (string.IsNullOrEmpty(Data.vehiclePaint)) Data.vehiclePaint = "Royal Red";
            if (Data.vehiclePaints == null) Data.vehiclePaints = new List<VehiclePaintData>();
            Data.vehiclePaints.RemoveAll(entry => entry == null || string.IsNullOrEmpty(entry.vehicleId));
            Data.missionsCompleted = Data.completedMissions.Count;
            Data.playSeconds = Mathf.Max(0f, Data.playSeconds);
            Data.money = Mathf.Max(0, Data.money);
            Data.musicVolume = Mathf.Clamp01(Data.musicVolume);
            Data.sfxVolume = Mathf.Clamp01(Data.sfxVolume);
            Data.graphicsQuality = Mathf.Clamp(Data.graphicsQuality, 0, 2);
            Data.wantedLevel = Mathf.Clamp(Data.wantedLevel, 0, 5);
        }

        public void Save()
        {
            Normalize();
            string json = JsonUtility.ToJson(Data, true);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllText(FilePath, json);
                PlayerPrefs.SetString(GameConstants.SaveKey, json);
                PlayerPrefs.Save();
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Royal Sheru save could not be written: " + exception.Message);
            }
            Changed?.Invoke(Data);
        }

        public void AddMoney(int amount)
        {
            Data.money = Mathf.Max(0, Data.money + amount);
            Save();
        }

        public bool Spend(int amount)
        {
            if (amount < 0 || Data.money < amount) return false;
            Data.money -= amount;
            Save();
            return true;
        }

        public bool IsVehicleUnlocked(string id) => Data.unlockedVehicles.Contains(id);

        public string GetVehiclePaint(string vehicleId)
        {
            if (Data.vehiclePaints == null) Data.vehiclePaints = new List<VehiclePaintData>();
            VehiclePaintData entry = Data.vehiclePaints.Find(item => item.vehicleId == vehicleId);
            return entry != null && !string.IsNullOrEmpty(entry.paintName) ? entry.paintName : Data.vehiclePaint;
        }

        public void SetVehiclePaint(string vehicleId, string paintName)
        {
            if (string.IsNullOrEmpty(vehicleId) || string.IsNullOrEmpty(paintName)) return;
            if (Data.vehiclePaints == null) Data.vehiclePaints = new List<VehiclePaintData>();
            VehiclePaintData entry = Data.vehiclePaints.Find(item => item.vehicleId == vehicleId);
            if (entry == null) Data.vehiclePaints.Add(new VehiclePaintData(vehicleId, paintName));
            else entry.paintName = paintName;
            // Keep the legacy default independent: each vehicle has its own record.
            Save();
        }

        public void UnlockVehicle(string id)
        {
            if (!Data.unlockedVehicles.Contains(id)) Data.unlockedVehicles.Add(id);
            Save();
        }

        public void CompleteMission(string id)
        {
            if (!Data.completedMissions.Contains(id)) Data.completedMissions.Add(id);
            Data.missionsCompleted = Data.completedMissions.Count;
            Save();
        }

        public void Reset()
        {
            Data = new RoyalSheruSaveData();
            if (File.Exists(FilePath)) File.Delete(FilePath);
            PlayerPrefs.DeleteKey(GameConstants.SaveKey);
            PlayerPrefs.Save();
            Changed?.Invoke(Data);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Save();
        }

        private void OnApplicationQuit()
        {
            Save();
        }
    }
}
