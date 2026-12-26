using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using RoyalSheru.Core;
using RoyalSheru.Missions;
using RoyalSheru.Vehicles;
using RoyalSheru.World;

namespace RoyalSheru.UI
{
    /// <summary>Black, gold and royal-red mobile interface with real gameplay bindings.</summary>
    public class GameUI : MonoBehaviour
    {
        public GameManager Manager;
        public Canvas Canvas;
        public GameObject MainMenuPanel, HudPanel, PhonePanel, PausePanel, GenericPanel, GaragePanel, MapPanel, MissionsPanel, MissionCompletePanel;
        public Text MoneyText, MissionText, WantedText, HealthText, SpeedText, LocationText, ToastText;
        public RawImage MinimapImage;
        private GameObject PhoneApps, PhoneDetail, OnFootControls, VehicleControls, FlightControls, JoystickRoot;
        private Text PhoneTitle, PhoneDetailText, GenericTitle, GenericMessage, GarageTitle, MissionCompleteText;
        private Transform PhoneAppList, GenericList, GarageList, MapList, MissionsList;
        private Font uiFont;
        private Texture2D minimapTexture;
        private float toastTimer;
        private float hudTimer;
        private float minimapTimer;
        private int genericActionIndex;
        private bool initialized;
        private readonly List<GameObject> overlays = new List<GameObject>();

        public void Initialize(GameManager manager)
        {
            Manager = manager;
            uiFont = LoadFont();
            BuildCanvas();
            BuildMainMenu();
            BuildHUD();
            BuildPhone();
            BuildGeneric();
            BuildGarage();
            BuildMap();
            BuildMissions();
            BuildPause();
            BuildMissionComplete();
            BuildToast();
            initialized = true;
            ShowMainMenu();
        }

        private Font LoadFont()
        {
            try
            {
                Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                return font;
            }
            catch { return null; }
        }

        private void BuildCanvas()
        {
            GameObject canvasObject = new GameObject("Royal Sheru Canvas", typeof(RectTransform));
            canvasObject.transform.SetParent(transform, false);
            Canvas = canvasObject.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();
            EnsureEventSystem();
        }

        private void EnsureEventSystem()
        {
            EventSystem eventSystem = FindObjectOfType<EventSystem>();
            if (eventSystem == null)
            {
                GameObject eventObject = new GameObject("Royal Sheru EventSystem");
                eventObject.transform.SetParent(transform, false);
                eventSystem = eventObject.AddComponent<EventSystem>();
            }
            if (eventSystem.GetComponent<StandaloneInputModule>() == null)
                eventSystem.gameObject.AddComponent<StandaloneInputModule>();
        }

        private RectTransform MakeRect(string name, Transform parent)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            return obj.GetComponent<RectTransform>();
        }

        private void Fill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private GameObject NewPanel(string name, Color color)
        {
            RectTransform rect = MakeRect(name, Canvas.transform);
            Fill(rect);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            GameObject panel = rect.gameObject;
            panel.SetActive(false);
            overlays.Add(panel);
            return panel;
        }

        private Text MakeText(string value, Transform parent, int size, Color color, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            RectTransform rect = MakeRect(value + " text", parent);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = uiFont;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private Button MakeButton(string label, Transform parent, Action action, Color? color = null)
        {
            RectTransform rect = MakeRect(label + " button", parent);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color ?? GameConstants.Gold;
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorText(label, rect, GameConstants.Ink, 22);
            button.onClick.AddListener(() =>
            {
                if (Manager != null && Manager.Audio != null) Manager.Audio.PlayUI();
                if (action != null) action();
            });
            return button;
        }

        private void ColorText(string label, RectTransform parent, Color color, int size)
        {
            Text text = MakeText(label, parent.transform, size, color);
            Fill(text.rectTransform);
        }

        private Button MakeHoldButton(string label, Transform parent, Action<bool> setter, Color? color = null)
        {
            Button button = MakeButton(label, parent, null, color);
            EventTrigger trigger = button.gameObject.AddComponent<EventTrigger>();
            EventTrigger.Entry down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(data => setter(true));
            trigger.triggers.Add(down);
            EventTrigger.Entry up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(data => setter(false));
            trigger.triggers.Add(up);
            EventTrigger.Entry exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(data => setter(false));
            trigger.triggers.Add(exit);
            return button;
        }

        private void BuildMainMenu()
        {
            MainMenuPanel = NewPanel("Main menu", GameConstants.Ink);
            Text title = MakeText(GameConstants.GameTitle, MainMenuPanel.transform, 64, GameConstants.Gold);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -105f), new Vector2(900f, 90f));
            Text subtitle = MakeText(GameConstants.GameSubtitle, MainMenuPanel.transform, 28, GameConstants.Ivory);
            Place(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -165f), new Vector2(700f, 45f));
            Text tagline = MakeText("AN ORIGINAL OFFLINE 3D OPEN-WORLD ADVENTURE", MainMenuPanel.transform, 17, new Color(0.75f, 0.75f, 0.78f));
            Place(tagline.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -205f), new Vector2(800f, 30f));
            MakeMenuButton("PLAY ROYAL SHERU", new Vector2(0f, -265f), () => Manager.StartGame());
            MakeMenuButton("GARAGE", new Vector2(0f, -330f), () => { Manager.StartGame(); ShowGarage("Royal Garage"); });
            MakeMenuButton("GPS MAP", new Vector2(0f, -395f), () => { Manager.StartGame(); ShowMap(); });
            MakeMenuButton("MISSIONS", new Vector2(0f, -460f), () => { Manager.StartGame(); ShowMissions(); });
            MakeMenuButton("SETTINGS", new Vector2(0f, -525f), ShowSettings);
            Text footer = MakeText("TOUCH + KEYBOARD  •  LANDSCAPE  •  OFFLINE SAVE", MainMenuPanel.transform, 15, GameConstants.Gold);
            Place(footer.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(800f, 30f));
        }

        private void MakeMenuButton(string label, Vector2 position, Action action)
        {
            Button button = MakeButton(label, MainMenuPanel.transform, action, GameConstants.RoyalRed);
            Place(button.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), position, new Vector2(390f, 52f));
        }

        private void BuildHUD()
        {
            HudPanel = NewPanel("HUD", new Color(0f, 0f, 0f, 0f));
            HudPanel.GetComponent<Image>().raycastTarget = false;
            overlays.Remove(HudPanel);
            GameObject touchObject = new GameObject("Touch camera area", typeof(RectTransform));
            touchObject.transform.SetParent(HudPanel.transform, false);
            Fill(touchObject.GetComponent<RectTransform>());
            Image touchImage = touchObject.AddComponent<Image>();
            touchImage.color = new Color(0f, 0f, 0f, 0.001f);
            touchObject.AddComponent<CameraTouchArea>();
            MoneyText = MakeText("$0", HudPanel.transform, 25, GameConstants.Gold, TextAnchor.MiddleLeft);
            Place(MoneyText.rectTransform, new Vector2(0f, 1f), new Vector2(145f, -30f), new Vector2(270f, 42f));
            MissionText = MakeText("Choose a mission", HudPanel.transform, 19, GameConstants.Ivory);
            Place(MissionText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(570f, 55f));
            WantedText = MakeText("WANTED 0/5", HudPanel.transform, 21, new Color(1f, 0.35f, 0.25f));
            Place(WantedText.rectTransform, new Vector2(1f, 1f), new Vector2(-155f, -30f), new Vector2(290f, 42f));
            HealthText = MakeText("HEALTH 100", HudPanel.transform, 19, GameConstants.Ivory, TextAnchor.MiddleLeft);
            Place(HealthText.rectTransform, new Vector2(0f, 0f), new Vector2(255f, 42f), new Vector2(300f, 35f));
            LocationText = MakeText("Royal City", HudPanel.transform, 17, GameConstants.Gold, TextAnchor.MiddleLeft);
            Place(LocationText.rectTransform, new Vector2(0f, 0f), new Vector2(255f, 78f), new Vector2(360f, 32f));
            SpeedText = MakeText("ON FOOT", HudPanel.transform, 22, GameConstants.Gold);
            Place(SpeedText.rectTransform, new Vector2(1f, 0f), new Vector2(-160f, 42f), new Vector2(260f, 40f));
            MinimapImage = new GameObject("Live minimap", typeof(RectTransform), typeof(RawImage)).GetComponent<RectTransform>();
            MinimapImage.transform.SetParent(HudPanel.transform, false);
            Place(MinimapImage, new Vector2(1f, 1f), new Vector2(-115f, -135f), new Vector2(190f, 190f));
            MinimapImage.color = new Color(1f, 1f, 1f, 0.92f);
            minimapTexture = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            minimapTexture.filterMode = FilterMode.Point;
            MinimapImage.texture = minimapTexture;
            Button phone = MakeButton("PHONE", HudPanel.transform, () => Manager.TogglePhone(), GameConstants.RoyalRed);
            Place(phone.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(-105f, 105f), new Vector2(140f, 48f));
            Button pause = MakeButton("II", HudPanel.transform, () => Manager.TogglePause(), GameConstants.RoyalRed);
            Place(pause.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-35f, -30f), new Vector2(55f, 38f));
            BuildJoystick();
            BuildOnFootControls();
            BuildVehicleControls();
            SetVehicleMode(false);
        }

        private void BuildJoystick()
        {
            JoystickRoot = new GameObject("Touch joystick", typeof(RectTransform));
            JoystickRoot.transform.SetParent(HudPanel.transform, false);
            RectTransform rect = JoystickRoot.GetComponent<RectTransform>();
            Place(rect, new Vector2(0f, 0f), new Vector2(120f, 125f), new Vector2(150f, 150f));
            Image background = JoystickRoot.AddComponent<Image>();
            background.color = new Color(0.02f, 0.02f, 0.03f, 0.55f);
            JoystickRoot.AddComponent<Joystick>();
            GameObject knob = new GameObject("Joystick knob", typeof(RectTransform), typeof(Image));
            knob.transform.SetParent(JoystickRoot.transform, false);
            RectTransform knobRect = knob.GetComponent<RectTransform>();
            Place(knobRect, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(62f, 62f));
            knob.GetComponent<Image>().color = new Color(0.95f, 0.68f, 0.16f, 0.85f);
            JoystickRoot.GetComponent<Joystick>().Knob = knobRect;
        }

        private void BuildOnFootControls()
        {
            OnFootControls = new GameObject("On foot controls", typeof(RectTransform));
            OnFootControls.transform.SetParent(HudPanel.transform, false);
            Fill(OnFootControls.GetComponent<RectTransform>());
            MakeHudButton("INTERACT", OnFootControls.transform, new Vector2(1f, 0f), new Vector2(-285f, 175f), new Vector2(135f, 52f), () => InputBridge.InteractRequested = true);
            MakeHudButton("JUMP", OnFootControls.transform, new Vector2(1f, 0f), new Vector2(-285f, 110f), new Vector2(135f, 52f), () => InputBridge.JumpRequested = true);
            MakeHudButton("RUN", OnFootControls.transform, new Vector2(1f, 0f), new Vector2(-435f, 110f), new Vector2(120f, 52f), () => InputBridge.Run = !InputBridge.Run);
            MakeHudButton("ATTACK", OnFootControls.transform, new Vector2(1f, 0f), new Vector2(-285f, 45f), new Vector2(135f, 52f), () => InputBridge.AttackRequested = true, GameConstants.RoyalRed);
        }

        private void BuildVehicleControls()
        {
            VehicleControls = new GameObject("Vehicle controls", typeof(RectTransform));
            VehicleControls.transform.SetParent(HudPanel.transform, false);
            Fill(VehicleControls.GetComponent<RectTransform>());
            MakeHoldButton("GAS", VehicleControls.transform, value => InputBridge.Throttle = value ? 1f : 0f, new Vector2(1f, 0f), new Vector2(-105f, 190f), new Vector2(105f, 62f), GameConstants.Gold);
            MakeHoldButton("BRAKE", VehicleControls.transform, value => InputBridge.Brake = value ? 1f : 0f, new Vector2(1f, 0f), new Vector2(-225f, 190f), new Vector2(105f, 62f), GameConstants.RoyalRed);
            MakeHoldButton("LEFT", VehicleControls.transform, value => InputBridge.Steering = value ? -1f : 0f, new Vector2(1f, 0f), new Vector2(-390f, 115f), new Vector2(105f, 58f));
            MakeHoldButton("RIGHT", VehicleControls.transform, value => InputBridge.Steering = value ? 1f : 0f, new Vector2(1f, 0f), new Vector2(-390f, 45f), new Vector2(105f, 58f));
            MakeHoldButton("DRIFT", VehicleControls.transform, value => InputBridge.Handbrake = value ? 1f : 0f, new Vector2(1f, 0f), new Vector2(-105f, 110f), new Vector2(105f, 52f), GameConstants.RoyalRed);
            MakeHoldButton("NITRO", VehicleControls.transform, value => InputBridge.Nitro = value ? 1f : 0f, new Vector2(1f, 0f), new Vector2(-225f, 110f), new Vector2(105f, 52f), GameConstants.Gold);
            MakeHudButton("EXIT", VehicleControls.transform, new Vector2(1f, 0f), new Vector2(-105f, 35f), new Vector2(105f, 48f), () => { if (Manager.Player != null) Manager.Player.ExitVehicle(); }, GameConstants.RoyalRed);
            FlightControls = new GameObject("Aircraft controls", typeof(RectTransform));
            FlightControls.transform.SetParent(VehicleControls.transform, false);
            Fill(FlightControls.GetComponent<RectTransform>());
            MakeHoldButton("CLIMB", FlightControls.transform, value => InputBridge.Vertical = value ? 1f : 0f, new Vector2(1f, 0f), new Vector2(-525f, 190f), new Vector2(105f, 62f), GameConstants.Gold);
            MakeHoldButton("DESCEND", FlightControls.transform, value => InputBridge.Vertical = value ? -1f : 0f, new Vector2(1f, 0f), new Vector2(-525f, 110f), new Vector2(105f, 52f), GameConstants.RoyalRed);
        }

        private void MakeHudButton(string label, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Action action, Color? color = null)
        {
            Button button = MakeButton(label, parent, action, color);
            Place(button.GetComponent<RectTransform>(), anchor, position, size);
        }

        private void MakeHoldButton(string label, Transform parent, Action<bool> setter, Vector2 anchor, Vector2 position, Vector2 size, Color? color = null)
        {
            Button button = MakeHoldButton(label, parent, setter, color);
            Place(button.GetComponent<RectTransform>(), anchor, position, size);
        }

        private void BuildPhone()
        {
            PhonePanel = NewPanel("Royal phone", new Color(0.015f, 0.018f, 0.028f, 0.97f));
            PhoneTitle = MakeText("ROYAL SMARTPHONE", PhonePanel.transform, 34, GameConstants.Gold);
            Place(PhoneTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -45f), new Vector2(700f, 50f));
            Button close = MakeButton("CLOSE", PhonePanel.transform, CloseOverlay, GameConstants.RoyalRed);
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-85f, -40f), new Vector2(130f, 42f));
            PhoneApps = new GameObject("Phone applications", typeof(RectTransform));
            PhoneApps.transform.SetParent(PhonePanel.transform, false);
            Fill(PhoneApps.GetComponent<RectTransform>());
            PhoneAppList = PhoneApps.GetComponent<RectTransform>();
            string[] apps = { "Vehicle Spawn", "Character Customization", "Bodyguard Calling", "Chhotu Sheru Calling", "Convoy System", "Missions", "GPS Map", "Weather", "Settings", "Weapon Selection" };
            for (int i = 0; i < apps.Length; i++)
            {
                string app = apps[i];
                Button button = MakeButton(app, PhoneAppList, () => Manager.Phone.OpenApp(app), i % 2 == 0 ? GameConstants.RoyalRed : new Color(0.20f, 0.16f, 0.08f));
                int column = i % 2;
                int row = i / 2;
                Place(button.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2((column == 0 ? -210f : 210f), 180f - row * 85f), new Vector2(390f, 60f));
            }
            PhoneDetail = new GameObject("Phone detail", typeof(RectTransform));
            PhoneDetail.transform.SetParent(PhonePanel.transform, false);
            Fill(PhoneDetail.GetComponent<RectTransform>());
            PhoneDetailText = MakeText("", PhoneDetail.transform, 23, GameConstants.Ivory);
            Place(PhoneDetailText.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(850f, 300f));
            PhoneDetail.SetActive(false);
        }

        private void BuildGeneric()
        {
            GenericPanel = NewPanel("Generic panel", new Color(0.015f, 0.018f, 0.028f, 0.98f));
            GenericTitle = MakeText("Royal Sheru", GenericPanel.transform, 34, GameConstants.Gold);
            Place(GenericTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(900f, 52f));
            Button close = MakeButton("CLOSE", GenericPanel.transform, CloseOverlay, GameConstants.RoyalRed);
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-85f, -40f), new Vector2(130f, 42f));
            GenericMessage = MakeText("", GenericPanel.transform, 20, GameConstants.Ivory);
            Place(GenericMessage.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(1000f, 60f));
            GameObject list = new GameObject("Generic list", typeof(RectTransform));
            list.transform.SetParent(GenericPanel.transform, false);
            RectTransform listRect = list.GetComponent<RectTransform>();
            Place(listRect, new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(1000f, 480f));
            GenericList = listRect;
        }

        private void BuildGarage()
        {
            GaragePanel = NewPanel("Garage", new Color(0.015f, 0.018f, 0.028f, 0.98f));
            GarageTitle = MakeText("ROYAL GARAGE", GaragePanel.transform, 34, GameConstants.Gold);
            Place(GarageTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(700f, 50f));
            Button close = MakeButton("CLOSE", GaragePanel.transform, CloseOverlay, GameConstants.RoyalRed);
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-85f, -40f), new Vector2(130f, 42f));
            GameObject list = new GameObject("Garage list", typeof(RectTransform));
            list.transform.SetParent(GaragePanel.transform, false);
            RectTransform listRect = list.GetComponent<RectTransform>();
            Place(listRect, new Vector2(0.5f, 0.5f), new Vector2(0f, -15f), new Vector2(1120f, 540f));
            GarageList = listRect;
        }

        private void BuildMap()
        {
            MapPanel = NewPanel("GPS map", new Color(0.015f, 0.018f, 0.028f, 0.98f));
            Text title = MakeText("ROYAL GPS MAP", MapPanel.transform, 34, GameConstants.Gold);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(700f, 50f));
            Button close = MakeButton("CLOSE", MapPanel.transform, CloseOverlay, GameConstants.RoyalRed);
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-85f, -40f), new Vector2(130f, 42f));
            GameObject list = new GameObject("Map locations", typeof(RectTransform));
            list.transform.SetParent(MapPanel.transform, false);
            RectTransform listRect = list.GetComponent<RectTransform>();
            Place(listRect, new Vector2(0.5f, 0.5f), new Vector2(0f, -15f), new Vector2(1100f, 540f));
            MapList = listRect;
        }

        private void BuildMissions()
        {
            MissionsPanel = NewPanel("Missions", new Color(0.015f, 0.018f, 0.028f, 0.98f));
            Text title = MakeText("ROYAL MISSIONS", MissionsPanel.transform, 34, GameConstants.Gold);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(700f, 50f));
            Button close = MakeButton("CLOSE", MissionsPanel.transform, CloseOverlay, GameConstants.RoyalRed);
            Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-85f, -40f), new Vector2(130f, 42f));
            GameObject list = new GameObject("Mission list", typeof(RectTransform));
            list.transform.SetParent(MissionsPanel.transform, false);
            RectTransform listRect = list.GetComponent<RectTransform>();
            Place(listRect, new Vector2(0.5f, 0.5f), new Vector2(0f, -15f), new Vector2(1160f, 550f));
            MissionsList = listRect;
        }

        private void BuildPause()
        {
            PausePanel = NewPanel("Pause menu", new Color(0.015f, 0.018f, 0.028f, 0.96f));
            Text title = MakeText("GAME PAUSED", PausePanel.transform, 42, GameConstants.Gold);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(700f, 60f));
            MakePauseButton("RESUME", -120f, CloseOverlay);
            MakePauseButton("SETTINGS", -170f, ShowSettings);
            MakePauseButton("SAVE GAME", -220f, () => { Manager.Save.Save(); ShowToast("Progress saved."); });
            MakePauseButton("MAIN MENU", -270f, () => Manager.ReturnToMenu());
            MakePauseButton("QUIT", -320f, () => Application.Quit());
        }

        private void MakePauseButton(string label, float y, Action action)
        {
            Button button = MakeButton(label, PausePanel.transform, action, GameConstants.RoyalRed);
            Place(button.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(360f, 52f));
        }

        private void BuildMissionComplete()
        {
            MissionCompletePanel = NewPanel("Mission complete", new Color(0.015f, 0.018f, 0.028f, 0.97f));
            MissionCompleteText = MakeText("MISSION COMPLETE", MissionCompletePanel.transform, 38, GameConstants.Gold);
            Place(MissionCompleteText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(900f, 160f));
            Button continueButton = MakeButton("CONTINUE ROYAL ADVENTURE", MissionCompletePanel.transform, CloseOverlay, GameConstants.RoyalRed);
            Place(continueButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, -80f), new Vector2(480f, 58f));
        }

        private void BuildToast()
        {
            ToastText = MakeText("", Canvas.transform, 20, GameConstants.Gold);
            Place(ToastText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(1000f, 50f));
            ToastText.gameObject.SetActive(false);
        }

        public void ShowMainMenu()
        {
            HideOverlays();
            if (Manager != null) Manager.SetPaused(false);
            MainMenuPanel.SetActive(true);
            HudPanel.SetActive(false);
            SetGameplayInput(false);
        }

        public void ShowHUD()
        {
            HideOverlays();
            if (Manager != null) Manager.SetPaused(false);
            HudPanel.SetActive(true);
            SetGameplayInput(true);
            UpdateHUD();
        }

        private void SetGameplayInput(bool enabled)
        {
            if (!enabled) InputBridge.ClearTouchActions();
            if (Manager != null && Manager.Player != null) Manager.Player.ControlsEnabled = enabled;
        }

        private void HideOverlays()
        {
            foreach (GameObject overlay in overlays) if (overlay != null) overlay.SetActive(false);
            if (PhonePanel != null) PhonePanel.SetActive(false);
            if (PausePanel != null) PausePanel.SetActive(false);
            if (GenericPanel != null) GenericPanel.SetActive(false);
            if (GaragePanel != null) GaragePanel.SetActive(false);
            if (MapPanel != null) MapPanel.SetActive(false);
            if (MissionsPanel != null) MissionsPanel.SetActive(false);
            if (MissionCompletePanel != null) MissionCompletePanel.SetActive(false);
        }

        public void CloseOverlay()
        {
            if (Manager != null && Manager.GameStarted) ShowHUD(); else ShowMainMenu();
        }

        public void ShowPhone()
        {
            HideOverlays();
            PhonePanel.SetActive(true);
            HudPanel.SetActive(false);
            PhoneApps.SetActive(true);
            PhoneDetail.SetActive(false);
            SetGameplayInput(false);
        }

        public void ShowPhoneResult(string title, string message)
        {
            ShowGeneric(title);
            GenericMessage.text = message;
        }

        public void ShowGeneric(string title)
        {
            HideOverlays();
            GenericPanel.SetActive(true);
            HudPanel.SetActive(false);
            GenericTitle.text = title;
            GenericMessage.text = "";
            genericActionIndex = 0;
            ClearChildren(GenericList);
            SetGameplayInput(false);
        }

        public void ShowCustomization()
        {
            ShowGeneric("Character Customization");
            GenericMessage.text = "Choose Royal Sheru's original appearance. Changes save automatically.";
            string[] appearances = { "Royal White", "Crimson Royalty", "Midnight Lion" };
            foreach (string appearance in appearances)
            {
                Button button = MakeButton(appearance, GenericList, () => { if (Manager.Player != null) Manager.Player.Customize(appearance); ShowToast(appearance + " equipped."); }, GameConstants.RoyalRed);
                Place(button.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f - Array.IndexOf(appearances, appearance) * 75f), new Vector2(400f, 54f));
            }
        }

        public void ShowWeapons()
        {
            ShowGeneric("Weapon Selection");
            GenericMessage.text = "Select a non-graphic royal melee tool. Attack with Q or the ATTACK button.";
            int index = 0;
            foreach (WeaponKind weapon in Enum.GetValues(typeof(WeaponKind)))
            {
                WeaponKind selected = weapon;
                Button button = MakeButton(weapon.ToString(), GenericList, () => { if (Manager.Player != null) Manager.Player.SetWeapon(selected); ShowToast(selected + " equipped."); }, GameConstants.RoyalRed);
                Place(button.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f - index * 75f), new Vector2(400f, 54f));
                index++;
            }
        }

        public void ShowGarage(string title = "Royal Garage")
        {
            HideOverlays();
            GaragePanel.SetActive(true);
            HudPanel.SetActive(false);
            GarageTitle.text = title + "  •  $" + Manager.Save.Data.money;
            SetGameplayInput(false);
            ClearChildren(GarageList);
            int index = 0;
            foreach (VehicleDefinition definition in VehicleCatalog.All)
            {
                VehicleDefinition current = definition;
                bool unlocked = Manager.Save.IsVehicleUnlocked(current.Id);
                Text label = MakeText(current.DisplayName + "\n" + (unlocked ? "OWNED" : "$" + current.Price) + "  •  " + current.Kind, GarageList, 17, GameConstants.Ivory, TextAnchor.MiddleLeft);
                Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(250f, 235f - index * 48f), new Vector2(480f, 44f));
                Button button = MakeButton(unlocked ? "SPAWN" : "BUY + SPAWN", GarageList, () => { Manager.Vehicles.BuyAndSpawn(current.Id); ShowGarage(title); }, unlocked ? GameConstants.Gold : GameConstants.RoyalRed);
                Place(button.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(-170f, 235f - index * 48f), new Vector2(190f, 40f));
                Button paintButton = MakeButton("PAINT", GarageList, () =>
                {
                    VehicleController target = Manager.Vehicles.GetPlayerVehicle(current.Id);
                    if (target != null) Manager.Vehicles.CyclePaint(target); else ShowToast("Spawn " + current.DisplayName + " before painting it.");
                }, GameConstants.RoyalRed);
                Place(paintButton.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(-385f, 235f - index * 48f), new Vector2(130f, 40f));
                index++;
            }
        }

        public void ShowMap()
        {
            HideOverlays();
            MapPanel.SetActive(true);
            HudPanel.SetActive(false);
            SetGameplayInput(false);
            ClearChildren(MapList);
            if (Manager.World == null) return;
            int index = 0;
            foreach (WorldLocation location in Manager.World.Locations)
            {
                WorldLocation current = location;
                int column = index % 2;
                int row = index / 2;
                float y = 245f - row * 40f;
                Text label = MakeText(current.Name + "  •  " + current.Kind, MapList, 16, GameConstants.Ivory, TextAnchor.MiddleLeft);
                Vector2 labelAnchor = column == 0 ? new Vector2(0f, 0.5f) : new Vector2(0.5f, 0.5f);
                Place(label.rectTransform, labelAnchor, new Vector2(150f, y), new Vector2(300f, 32f));
                Button button = MakeButton("SET GPS", MapList, () => { Manager.SetGPS(current.Position, current.Name); ShowToast("GPS set: " + current.Name); }, GameConstants.Gold);
                Vector2 buttonAnchor = column == 0 ? new Vector2(0.25f, 0.5f) : new Vector2(0.75f, 0.5f);
                Place(button.GetComponent<RectTransform>(), buttonAnchor, new Vector2(150f, y), new Vector2(150f, 30f));
                index++;
            }
        }

        public void ShowMissions()
        {
            HideOverlays();
            MissionsPanel.SetActive(true);
            HudPanel.SetActive(false);
            SetGameplayInput(false);
            Manager.Missions.Initialize();
            ClearChildren(MissionsList);
            int index = 0;
            foreach (MissionDefinition definition in Manager.Missions.Definitions)
            {
                MissionDefinition current = definition;
                string state = Manager.Missions.GetMissionState(current.Id);
                Text label = MakeText(current.Title + "  [" + state + "]\n" + current.Description + "  Reward $" + current.Reward, MissionsList, 15, GameConstants.Ivory, TextAnchor.MiddleLeft);
                Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(390f, 255f - index * 34f), new Vector2(720f, 32f));
                string actionLabel = state == "ACTIVE" ? "CANCEL" : state == "COMPLETED" ? "REPLAY" : "START";
                Button button = MakeButton(actionLabel, MissionsList, () => { if (state == "ACTIVE") Manager.Missions.CancelActive(); else Manager.Missions.StartMission(current.Id); ShowMissions(); }, state == "ACTIVE" ? GameConstants.RoyalRed : GameConstants.Gold);
                Place(button.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(-115f, 255f - index * 34f), new Vector2(170f, 29f));
                index++;
            }
        }

        public void ShowSettings()
        {
            ShowGeneric("Settings");
            GenericMessage.text = "Audio, graphics, weather and persistent progress.";
            AddSettingButton("Music -", () => ChangeVolume(false, true));
            AddSettingButton("Music +", () => ChangeVolume(true, true));
            AddSettingButton("Effects -", () => ChangeVolume(false, false));
            AddSettingButton("Effects +", () => ChangeVolume(true, false));
            AddSettingButton("Graphics quality: " + QualitySettings.GetQualityLevel(), () =>
            {
                int quality = (QualitySettings.GetQualityLevel() + 1) % 3;
                QualitySettings.SetQualityLevel(quality);
                Manager.Save.Data.graphicsQuality = quality;
                Manager.Save.Save();
                ShowSettings();
            });
            AddSettingButton("Rain: " + (Manager.DayNight != null && Manager.DayNight.Weather == WeatherKind.Rain ? "ON" : "OFF"), () =>
            {
                if (Manager.DayNight != null) Manager.DayNight.SetWeather(Manager.DayNight.Weather == WeatherKind.Rain ? WeatherKind.Clear : WeatherKind.Rain);
                Manager.Save.Data.rainEnabled = Manager.DayNight != null && Manager.DayNight.Weather == WeatherKind.Rain;
                Manager.Save.Save();
                ShowSettings();
            });
            AddSettingButton("SAVE NOW", () => { Manager.Save.Save(); ShowToast("Progress saved."); });
            AddSettingButton("RESET PROGRESS", () => { Manager.Save.Reset(); Manager.ReturnToMenu(); });
        }

        private void AddSettingButton(string label, Action action)
        {
            int index = genericActionIndex++;
            Button button = MakeButton(label, GenericList, action, GameConstants.RoyalRed);
            Place(button.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 210f - index * 52f), new Vector2(390f, 42f));
        }

        private void ChangeVolume(bool increase, bool music)
        {
            if (music) Manager.Save.Data.musicVolume = Mathf.Clamp01(Manager.Save.Data.musicVolume + (increase ? 0.1f : -0.1f));
            else Manager.Save.Data.sfxVolume = Mathf.Clamp01(Manager.Save.Data.sfxVolume + (increase ? 0.1f : -0.1f));
            if (Manager.Audio != null) Manager.Audio.SetVolumes(Manager.Save.Data.musicVolume, Manager.Save.Data.sfxVolume);
            Manager.Save.Save();
            ShowSettings();
        }

        public void ShowPause()
        {
            HideOverlays();
            PausePanel.SetActive(true);
            HudPanel.SetActive(false);
            SetGameplayInput(false);
            if (Manager != null) Manager.SetPaused(true);
        }

        public void ShowMissionComplete(MissionDefinition definition)
        {
            HideOverlays();
            MissionCompletePanel.SetActive(true);
            HudPanel.SetActive(false);
            MissionCompleteText.text = "MISSION COMPLETE\n" + definition.Title + "\nReward: $" + definition.Reward;
            SetGameplayInput(false);
        }

        public void SetVehicleMode(bool inVehicle, bool flying = false)
        {
            if (OnFootControls != null) OnFootControls.SetActive(!inVehicle);
            if (VehicleControls != null) VehicleControls.SetActive(inVehicle);
            if (FlightControls != null) FlightControls.SetActive(inVehicle && flying);
            if (JoystickRoot != null) JoystickRoot.SetActive(!inVehicle);
        }

        public void ShowToast(string message)
        {
            if (ToastText == null) return;
            ToastText.text = message;
            ToastText.gameObject.SetActive(true);
            toastTimer = 4f;
        }

        public void RefreshHUD() => UpdateHUD();

        private void Update()
        {
            if (!initialized) return;
            if (toastTimer > 0f)
            {
                toastTimer -= Time.deltaTime;
                if (toastTimer <= 0f && ToastText != null) ToastText.gameObject.SetActive(false);
            }
            if (Manager == null || !Manager.GameStarted) return;
            hudTimer -= Time.deltaTime;
            minimapTimer -= Time.deltaTime;
            if (hudTimer <= 0f) { hudTimer = 0.12f; UpdateHUD(); }
            if (minimapTimer <= 0f) { minimapTimer = 0.18f; UpdateMinimap(); }
        }

        private void UpdateHUD()
        {
            if (Manager == null || Manager.Save == null || MoneyText == null) return;
            MoneyText.text = "$" + Manager.Save.Data.money;
            if (Manager.Missions != null)
            {
                MissionText.text = Manager.Missions.IsActive ? Manager.Missions.ObjectiveText + (Manager.Missions.ActiveDefinition.TimeLimit > 0f ? "\nTime: " + Mathf.Ceil(Manager.Missions.TimeRemaining) + "s" : "") : Manager.Missions.ObjectiveText;
            }
            int wanted = Manager.Police != null ? Manager.Police.WantedLevel : 0;
            WantedText.text = "WANTED " + wanted + "/5";
            if (Manager.Player != null)
            {
                HealthText.text = "HEALTH " + Mathf.Ceil(Manager.Player.Health);
                SpeedText.text = Manager.Player.IsInVehicle && Manager.Player.CurrentVehicle != null ? Mathf.Round(Manager.Player.CurrentVehicle.Speed * 3.6f) + " km/h" : "ON FOOT";
                SetVehicleMode(Manager.Player.IsInVehicle, Manager.Player.CurrentVehicle != null && Manager.Player.CurrentVehicle.IsFlying);
                if (Manager.World != null)
                {
                    WorldLocation nearest = null;
                    float best = float.MaxValue;
                    foreach (WorldLocation location in Manager.World.Locations)
                    {
                        float distance = Vector3.Distance(Manager.Player.transform.position, location.Position);
                        if (distance < best) { best = distance; nearest = location; }
                    }
                    if (nearest != null)
                    {
                        string gps = Manager.GPSName != null && Manager.GPSDestination.HasValue
                            ? "  •  GPS: " + Manager.GPSName + " (" + Mathf.Round(Vector3.Distance(Manager.Player.transform.position, Manager.GPSDestination.Value)) + "m)"
                            : "";
                        LocationText.text = nearest.Name + gps;
                    }
                }
            }
        }

        private void UpdateMinimap()
        {
            if (minimapTexture == null || Manager.World == null) return;
            const int size = 128;
            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(0.025f, 0.04f, 0.055f, 1f);
            DrawMapLine(pixels, size, new Vector3(-240f, 0f, 0f), new Vector3(240f, 0f, 0f), new Color(0.35f, 0.35f, 0.38f));
            DrawMapLine(pixels, size, new Vector3(0f, 0f, -240f), new Vector3(0f, 0f, 240f), new Color(0.35f, 0.35f, 0.38f));
            foreach (WorldLocation location in Manager.World.Locations) DrawMapDot(pixels, size, location.Position, GameConstants.Gold, 2);
            if (Manager.GPSDestination.HasValue) DrawMapDot(pixels, size, Manager.GPSDestination.Value, GameConstants.Gold, 3);
            if (Manager.Player != null)
            {
                if (Manager.GPSDestination.HasValue) DrawMapLine(pixels, size, Manager.Player.transform.position, Manager.GPSDestination.Value, GameConstants.Gold);
                DrawMapDot(pixels, size, Manager.Player.transform.position, Color.white, 3);
            }
            minimapTexture.SetPixels(pixels);
            minimapTexture.Apply();
        }

        private static Vector2Int MapPoint(Vector3 position, int size)
        {
            return new Vector2Int(Mathf.Clamp(Mathf.RoundToInt((position.x + 240f) / 480f * (size - 1)), 0, size - 1), Mathf.Clamp(Mathf.RoundToInt((position.z + 240f) / 480f * (size - 1)), 0, size - 1));
        }

        private static void DrawMapDot(Color[] pixels, int size, Vector3 position, Color color, int radius)
        {
            Vector2Int center = MapPoint(position, size);
            for (int x = -radius; x <= radius; x++) for (int y = -radius; y <= radius; y++)
            {
                int px = center.x + x; int py = center.y + y;
                if (px >= 0 && py >= 0 && px < size && py < size) pixels[py * size + px] = color;
            }
        }

        private static void DrawMapLine(Color[] pixels, int size, Vector3 start, Vector3 end, Color color)
        {
            for (int i = 0; i <= 100; i++)
            {
                Vector3 point = Vector3.Lerp(start, end, i / 100f);
                DrawMapDot(pixels, size, point, color, 0);
            }
        }

        private static void ClearChildren(Transform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                GameObject child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }
        }
    }
}
