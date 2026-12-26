using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using RoyalSheru.AI;
using RoyalSheru.Characters;
using RoyalSheru.Missions;
using RoyalSheru.Save;
using RoyalSheru.UI;
using RoyalSheru.Vehicles;
using RoyalSheru.World;

namespace RoyalSheru.Core
{
    /// <summary>Scene bootstrap and composition root for the complete offline game.</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public SaveSystem Save { get; private set; }
        public RoyalSheru.Audio.AudioManager Audio { get; private set; }
        public WorldBuilder World { get; private set; }
        public PlayerController Player { get; private set; }
        public FollowCamera CameraRig { get; private set; }
        public VehicleManager Vehicles { get; private set; }
        public PoliceSystem Police { get; private set; }
        public MissionSystem Missions { get; private set; }
        public RoyalSheru.Phone.PhoneSystem Phone { get; private set; }
        public GameUI UI { get; private set; }
        public DayNightCycle DayNight { get; private set; }
        public bool GameStarted { get; private set; }
        public Vector3? GPSDestination { get; private set; }
        public string GPSName { get; private set; }
        [SerializeField] private bool startAtMenu = true;

        private void Awake()
        {
            Instance = this;
            Save = gameObject.AddComponent<SaveSystem>();
            Audio = gameObject.AddComponent<RoyalSheru.Audio.AudioManager>();
            Vehicles = gameObject.AddComponent<VehicleManager>();
            Police = gameObject.AddComponent<PoliceSystem>();
            Missions = gameObject.AddComponent<MissionSystem>();
            Phone = gameObject.AddComponent<RoyalSheru.Phone.PhoneSystem>();
        }

        private void Start()
        {
            CreateUI();
            if (!startAtMenu) StartGame();
        }

        private void CreateUI()
        {
            if (UI != null) return;
            GameObject uiObject = new GameObject("Royal Sheru Interface");
            uiObject.transform.SetParent(transform, false);
            UI = uiObject.AddComponent<GameUI>();
            UI.Initialize(this);
        }

        public void StartGame()
        {
            if (GameStarted)
            {
                if (Player != null) Player.ControlsEnabled = true;
                UI.ShowHUD();
                return;
            }
            GameStarted = true;
            CreateWorld();
            CreatePlayer();
            Vehicles.Initialize(World);
            Missions.Initialize();
            Police.Initialize(World);
            ApplySavedSettings();
            UI.ShowHUD();
            Audio.PlayMusic();
            ShowToast("Welcome to Royal City. Open PHONE for missions, vehicles and GPS.");
        }

        private void CreateWorld()
        {
            if (World != null) return;
            GameObject worldObject = new GameObject("World Systems");
            worldObject.transform.SetParent(transform, false);
            World = worldObject.AddComponent<WorldBuilder>();
            World.Build();
            DayNight = worldObject.AddComponent<DayNightCycle>();
        }

        private void CreatePlayer()
        {
            if (Player != null) return;
            GameObject cameraObject = new GameObject("Royal Follow Camera");
            cameraObject.transform.SetParent(transform, false);
            CameraRig = cameraObject.AddComponent<FollowCamera>();
            cameraObject.transform.position = World.PlayerSpawn + new Vector3(0f, 5f, -8f);
            Color fur = new Color(0.96f, 0.94f, 0.86f);
            Color suit = new Color(0.48f, 0.025f, 0.055f);
            GameObject playerObject = LionFactory.CreateLion("Royal Sheru — White Lion Boss", fur, suit, true);
            playerObject.transform.position = World.PlayerSpawn;
            Player = playerObject.AddComponent<PlayerController>();
            Player.Initialize(CameraRig);
            try { Player.Weapon = (WeaponKind)Enum.Parse(typeof(WeaponKind), Save.Data.weapon); }
            catch { Player.Weapon = WeaponKind.RoyalBaton; }
        }

        private void ApplySavedSettings()
        {
            QualitySettings.SetQualityLevel(Save.Data.graphicsQuality);
            Audio.SetVolumes(Save.Data.musicVolume, Save.Data.sfxVolume);
            if (DayNight != null) DayNight.SetWeather(Save.Data.rainEnabled ? WeatherKind.Rain : WeatherKind.Clear);
        }

        public void TogglePhone()
        {
            if (!GameStarted || UI == null) return;
            if (UI.PhonePanel != null && UI.PhonePanel.activeSelf) UI.CloseOverlay(); else UI.ShowPhone();
        }

        public void TogglePause()
        {
            if (!GameStarted || UI == null) return;
            bool paused = UI.PausePanel != null && UI.PausePanel.activeSelf;
            if (paused)
            {
                UI.PausePanel.SetActive(false);
                UI.HudPanel.SetActive(true);
                if (Player != null) Player.ControlsEnabled = true;
            }
            else
            {
                UI.ShowPause();
                if (Player != null) Player.ControlsEnabled = false;
            }
        }

        public void ReturnToMenu()
        {
            Save.Save();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void SetGPS(Vector3 destination, string name)
        {
            GPSDestination = destination;
            GPSName = name;
            if (UI != null) UI.ShowToast("GPS navigation set: " + name);
            RefreshHUD();
        }

        public void CycleWeather()
        {
            if (DayNight == null) return;
            WeatherKind next = DayNight.Weather == WeatherKind.Clear ? WeatherKind.Rain : DayNight.Weather == WeatherKind.Rain ? WeatherKind.Fog : WeatherKind.Clear;
            DayNight.SetWeather(next);
            Save.Data.rainEnabled = next == WeatherKind.Rain;
            Save.Save();
        }

        public void OnVehicleChanged(VehicleController vehicle)
        {
            if (UI != null) UI.SetVehicleMode(vehicle != null);
            if (vehicle != null && UI != null) UI.ShowToast(vehicle.Definition.DisplayName + " — GAS/BRAKE/LEFT/RIGHT, DRIFT, NITRO, EXIT");
        }

        public void RefreshHUD()
        {
            if (UI != null) UI.RefreshHUD();
        }

        public void ShowToast(string message)
        {
            if (UI != null) UI.ShowToast(message);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
