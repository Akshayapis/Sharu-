using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using RoyalSheru.AI;
using RoyalSheru.Characters;
using RoyalSheru.Missions;
using RoyalSheru.Save;
using RoyalSheru.UI;
using RoyalSheru.Utils;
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
        public WorldStreamer Streamer { get; private set; }
        public bool GameStarted { get; private set; }
        public bool IsPaused { get; private set; }
        public Vector3? GPSDestination { get; private set; }
        public string GPSName { get; private set; }
        [SerializeField] private bool startAtMenu = true;
        private float playSaveTimer;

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
            SetPaused(false);
            if (GameStarted)
            {
                if (Player != null) Player.ControlsEnabled = true;
                if (UI != null) UI.ShowHUD();
                return;
            }
            GameStarted = true;
            CreateWorld();
            CreatePlayer();
            if (Vehicles != null) Vehicles.Initialize(World);
            if (Missions != null) Missions.Initialize();
            if (Police != null) Police.Initialize(World);
            ApplySavedSettings();
            if (UI != null) UI.ShowHUD();
            if (Audio != null) Audio.PlayMusic();
            ShowToast("Welcome to Royal City. Open PHONE for missions, vehicles and GPS.");
        }

        private void CreateWorld()
        {
            if (World == null)
            {
                GameObject worldObject = new GameObject("World Systems");
                worldObject.transform.SetParent(transform, false);
                World = worldObject.AddComponent<WorldBuilder>();
                World.Build();
            }
            if (DayNight == null) DayNight = World.gameObject.AddComponent<DayNightCycle>();
        }

        private void CreatePlayer()
        {
            if (Player != null || World == null) return;
            GameObject cameraObject = new GameObject("Royal Follow Camera");
            cameraObject.transform.SetParent(transform, false);
            CameraRig = cameraObject.AddComponent<FollowCamera>();
            cameraObject.transform.position = World.PlayerSpawn + new Vector3(0f, 5f, -8f);
            Color fur = new Color(0.96f, 0.94f, 0.86f);
            Color suit = new Color(0.48f, 0.025f, 0.055f);
            GameObject playerObject = LionFactory.CreateLion("Royal Sheru — White Lion Boss", fur, suit, true);
            UnityObjectFactory.SetLayerRecursive(playerObject, GameConstants.PlayerLayer);
            playerObject.transform.position = World.PlayerSpawn;
            Player = playerObject.AddComponent<PlayerController>();
            Player.Initialize(CameraRig);
            if (Streamer == null)
            {
                Streamer = World.gameObject.AddComponent<WorldStreamer>();
                Streamer.Initialize(World, Player.transform);
            }
            if (Save != null)
            {
                try { Player.Weapon = (WeaponKind)Enum.Parse(typeof(WeaponKind), Save.Data.weapon); }
                catch { Player.Weapon = WeaponKind.RoyalBaton; }
            }
        }

        private void ApplySavedSettings()
        {
            if (Save == null) return;
            if (QualitySettings.names.Length > 0)
                QualitySettings.SetQualityLevel(Mathf.Clamp(Save.Data.graphicsQuality, 0, QualitySettings.names.Length - 1));
            if (Audio != null) Audio.SetVolumes(Save.Data.musicVolume, Save.Data.sfxVolume);
            if (DayNight != null) DayNight.SetWeather(Save.Data.rainEnabled ? WeatherKind.Rain : WeatherKind.Clear);
        }

        public void SetPaused(bool paused)
        {
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            if (paused) InputBridge.ClearTouchActions();
        }

        public void TogglePhone()
        {
            if (!GameStarted || UI == null) return;
            if (UI.PhonePanel != null && UI.PhonePanel.activeSelf) UI.CloseOverlay(); else UI.ShowPhone();
        }

        public void TogglePause()
        {
            if (!GameStarted || UI == null) return;
            if (IsPaused) UI.CloseOverlay(); else UI.ShowPause();
        }

        public void ReturnToMenu()
        {
            if (Save != null) Save.Save();
            SetPaused(false);
            InputBridge.ClearTouchActions();
            SceneManager.LoadScene("MainMenu");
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
            if (Save != null)
            {
                Save.Data.rainEnabled = next == WeatherKind.Rain;
                Save.Save();
            }
        }

        public void OnVehicleChanged(VehicleController vehicle)
        {
            if (UI != null) UI.SetVehicleMode(vehicle != null, vehicle != null && vehicle.IsFlying);
            InputBridge.ClearTouchActions();
            if (vehicle != null && vehicle.Definition != null && UI != null)
                UI.ShowToast(vehicle.Definition.DisplayName + " — GAS/BRAKE/LEFT/RIGHT, DRIFT, NITRO, EXIT");
        }

        public void RefreshHUD()
        {
            if (UI != null) UI.RefreshHUD();
        }

        public void ShowToast(string message)
        {
            if (UI != null) UI.ShowToast(message);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) TogglePause();
            if (!GameStarted || Save == null || IsPaused) return;
            Save.Data.playSeconds += Time.deltaTime;
            playSaveTimer += Time.deltaTime;
            if (playSaveTimer >= 30f)
            {
                playSaveTimer = 0f;
                Save.Save();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                if (IsPaused) Time.timeScale = 1f;
                Instance = null;
            }
        }
    }
}
