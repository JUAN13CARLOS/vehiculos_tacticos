using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using PVVT.Cam;
using PVVT.Core;
using PVVT.Input;
using PVVT.Vehicle;

namespace PVVT.UI
{
    /// <summary>
    /// Complete tactical armored vehicle HUD:
    /// - Analog Tachometer, Speedometer, Fuel Gauge, Coolant Temp Gauge
    /// - Full-word Gear Indicator (REVERSA, NEUTRO, PRIMERA..QUINTA)
    /// - Live Oil Pressure (BAR), Battery (V), Air Brakes (PSI), Odometer (km)
    /// - Dynamic Toast Notifications for every activated/deactivated option
    /// - 5 Camera Mode indicator & Mouse Orbit status, PIP Reverse Camera, Minimap, and HU-10 Summary
    /// </summary>
    public sealed class DashboardHUD : MonoBehaviour
    {
        private ArmoredVehicleController _vehicle;
        private VehicleInputReader _input;
        private CameraRigController _camRig;

        private RectTransform _rpmNeedle;
        private RectTransform _speedNeedle;
        private RectTransform _fuelNeedle;
        private RectTransform _tempNeedle;

        private Text _rpmText;
        private Text _speedText;
        private Text _odometerText;
        private Text _fuelText;
        private Text _tempText;
        private Text _systemsText;
        private Text _gearText;
        private Text _gearWordText;
        private Text _cameraStatusText;

        private Text _leftArrowText;
        private Text _rightArrowText;

        private Image _batteryLamp;
        private Image _oilLamp;
        private Image _engineLamp;
        private Image _lightsLamp;
        private Image _parkingLamp;
        private Image _lowFuelLamp;
        private Image _tempLamp;
        private Image _faultLamp;

        private Image _ignitionBtnBg;
        private Text _ignitionBtnLabel;

        private GameObject _reversePipPanel;
        private RawImage _reversePipImage;

        private GameObject _faultBanner;
        private Text _faultBannerText;

        private GameObject _toastPanel;
        private Text _toastText;
        private float _toastTimer;

        private Text _telemetryText;
        private UnityEngine.Camera _minimapCamera;
        private RenderTexture _minimapRT;

        private GameObject _summaryModal;
        private Text _summaryBodyText;
        private Text _summaryGradeText;

        private float _displayedRpm;
        private float _displayedSpeed;

        private static readonly Color LampOff = new Color(0.16f, 0.17f, 0.18f, 1f);
        private static readonly Color RedOn = new Color(0.95f, 0.22f, 0.18f, 1f);
        private static readonly Color AmberOn = new Color(0.98f, 0.65f, 0.12f, 1f);
        private static readonly Color GreenOn = new Color(0.20f, 0.90f, 0.35f, 1f);
        private static readonly Color BlueOn = new Color(0.22f, 0.65f, 0.98f, 1f);

        public void Initialize(ArmoredVehicleController vehicle, VehicleInputReader input, CameraRigController camRig)
        {
            _vehicle = vehicle;
            _input = input;
            _camRig = camRig;

            if (_vehicle != null) _vehicle.StatusNotification += ShowToast;
            if (_camRig != null) _camRig.NotificationRequested += ShowToast;

            EnsureInputSystemEventSystem();
            SetupMinimapCamera();
            BuildCanvas();
            ShowToast("SIMULADOR VVT LISTO — PRESIONE [E] PARA ENCENDER");
        }

        private void OnDestroy()
        {
            if (_vehicle != null) _vehicle.StatusNotification -= ShowToast;
            if (_camRig != null) _camRig.NotificationRequested -= ShowToast;
        }

        public void ShowToast(string message)
        {
            if (_toastPanel == null || _toastText == null) return;
            _toastText.text = message;
            _toastPanel.SetActive(true);
            _toastTimer = 2.6f;
        }

        private void EnsureInputSystemEventSystem()
        {
            var existing = Object.FindObjectsByType<EventSystem>();
            foreach (var es in existing)
                Destroy(es.gameObject);

            var esGo = new GameObject("PVVT_EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }

        private void SetupMinimapCamera()
        {
            var camGo = new GameObject("PVVT_MinimapCamera");
            camGo.transform.SetParent(transform, false);
            camGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            _minimapCamera = camGo.AddComponent<UnityEngine.Camera>();
            _minimapCamera.orthographic = true;
            _minimapCamera.orthographicSize = 75f;
            _minimapCamera.clearFlags = CameraClearFlags.SolidColor;
            _minimapCamera.backgroundColor = new Color(0.08f, 0.10f, 0.09f, 1f);

            _minimapRT = new RenderTexture(256, 256, 16);
            _minimapCamera.targetTexture = _minimapRT;
        }

        private void BuildCanvas()
        {
            var canvasGo = new GameObject("PVVT_DashboardCanvas");
            canvasGo.transform.SetParent(transform, false);

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (uiFont == null) uiFont = Font.CreateDynamicFontFromOSFont("Arial", 16);

            BuildControlsLegend(canvasGo.transform, uiFont);
            BuildMinimapPanel(canvasGo.transform, uiFont);
            BuildToastAndFaultBanners(canvasGo.transform, uiFont);
            BuildReversePip(canvasGo.transform, uiFont);
            BuildBottomDashboard(canvasGo.transform, uiFont);
            BuildSummaryModal(canvasGo.transform, uiFont);
        }

        private void BuildControlsLegend(Transform parent, Font font)
        {
            var legend = CreatePanel("ControlsLegend", parent,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -16f), new Vector2(390f, 255f),
                new Color(0.05f, 0.06f, 0.07f, 0.76f));

            string text =
                "CONTROLES VVT (HU-01 a HU-10)\n" +
                "[E] / Clic : Encender / Apagar motor\n" +
                "[W/S] o [↑/↓] : Acelerar / Freno de servicio\n" +
                "[A/D] o [←/→] : Dirección hidráulica\n" +
                "[Shift/Q] | [Ctrl/Z] : Subir / Bajar marcha\n" +
                "[1] / [2] : Direccional Izquierda / Derecha\n" +
                "[F] : Faros  |  [L] : Luz Cabina  |  [P] : Plumillas  |  [K] : Lluvia\n" +
                "[Espacio] : Freno Mano  |  [H] : Falla  |  [R] : Reparar\n" +
                "[C] : Cambiar Vista (5 ángulos)  |  [M] : Órbita Mouse\n" +
                "[Tab] : Ficha de Evaluación";

            CreateText("LegendText", legend.transform, font, text, 13,
                new Vector2(0f, 14f), new Vector2(370f, 210f), new Color(0.88f, 0.91f, 0.88f), TextAnchor.MiddleLeft);

            _cameraStatusText = CreateText("CamStatusText", legend.transform, font,
                "VISTA: CABINA (1RA PERSONA) | ÓRBITA [M]: OFF", 12,
                new Vector2(0f, -106f), new Vector2(370f, 24f), new Color(0.40f, 0.90f, 0.95f), TextAnchor.MiddleLeft);
            _cameraStatusText.fontStyle = FontStyle.Bold;
        }

        private void BuildMinimapPanel(Transform parent, Font font)
        {
            var panel = CreatePanel("MinimapPanel", parent,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-16f, -16f), new Vector2(215f, 250f),
                new Color(0.06f, 0.07f, 0.08f, 0.82f));

            var rawGo = new GameObject("MinimapFeed");
            rawGo.transform.SetParent(panel.transform, false);
            var rt = rawGo.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -10f);
            rt.sizeDelta = new Vector2(192f, 192f);
            rawGo.AddComponent<RawImage>().texture = _minimapRT;

            _telemetryText = CreateText("TelemetryText", panel.transform, font, "TERRENO: ASFALTO\nCHECKPOINTS: 0/5", 13,
                new Vector2(0f, -100f), new Vector2(195f, 38f), new Color(0.85f, 0.92f, 0.85f), TextAnchor.MiddleCenter);
        }

        private void BuildToastAndFaultBanners(Transform parent, Font font)
        {
            _toastPanel = CreatePanel("ToastBanner", parent,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -18f), new Vector2(560f, 44f),
                new Color(0.07f, 0.14f, 0.18f, 0.90f));
            _toastText = CreateText("ToastText", _toastPanel.transform, font, "", 16,
                Vector2.zero, new Vector2(540f, 36f), new Color(0.92f, 0.98f, 1f), TextAnchor.MiddleCenter);
            _toastText.fontStyle = FontStyle.Bold;
            _toastPanel.SetActive(false);

            _faultBanner = CreatePanel("FaultAlertBanner", parent,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -70f), new Vector2(640f, 48f),
                new Color(0.75f, 0.10f, 0.10f, 0.92f));
            _faultBannerText = CreateText("FaultText", _faultBanner.transform, font, "", 17,
                Vector2.zero, new Vector2(620f, 40f), Color.white, TextAnchor.MiddleCenter);
            _faultBannerText.fontStyle = FontStyle.Bold;
            _faultBanner.SetActive(false);
        }

        private void BuildReversePip(Transform parent, Font font)
        {
            _reversePipPanel = CreatePanel("ReversePipPanel", parent,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-20f, 30f), new Vector2(310f, 210f),
                new Color(0.06f, 0.07f, 0.08f, 0.92f));

            CreateText("PipTitle", _reversePipPanel.transform, font, "CÁMARA DE RETROCESO (R)", 14,
                new Vector2(0f, 88f), new Vector2(290f, 22f), new Color(0.95f, 0.80f, 0.20f), TextAnchor.MiddleCenter);

            var rawGo = new GameObject("ReverseFeed");
            rawGo.transform.SetParent(_reversePipPanel.transform, false);
            var rt = rawGo.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -10f);
            rt.sizeDelta = new Vector2(290f, 164f);
            _reversePipImage = rawGo.AddComponent<RawImage>();

            CreatePanel("GuideLeft", rawGo.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-78f, 6f), new Vector2(4f, 88f), new Color(0.2f, 0.95f, 0.3f, 0.75f)).transform.localRotation = Quaternion.Euler(0f, 0f, -14f);
            CreatePanel("GuideRight", rawGo.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(78f, 6f), new Vector2(4f, 88f), new Color(0.2f, 0.95f, 0.3f, 0.75f)).transform.localRotation = Quaternion.Euler(0f, 0f, 14f);
            CreatePanel("GuideDanger", rawGo.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 24f), new Vector2(130f, 3f), new Color(0.95f, 0.2f, 0.2f, 0.85f));

            _reversePipPanel.SetActive(false);
        }

        private void BuildBottomDashboard(Transform parent, Font font)
        {
            var dashPanel = CreatePanel("DashboardPanel", parent,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 12f), new Vector2(1360f, 244f),
                new Color(0.06f, 0.07f, 0.08f, 0.89f));

            _leftArrowText = CreateText("TurnLeftArrow", dashPanel.transform, font, "◄", 34,
                new Vector2(-625f, 88f), new Vector2(50f, 44f), LampOff, TextAnchor.MiddleCenter);
            _rightArrowText = CreateText("TurnRightArrow", dashPanel.transform, font, "►", 34,
                new Vector2(625f, 88f), new Vector2(50f, 44f), LampOff, TextAnchor.MiddleCenter);

            // Fuel & Temp secondary analog dials (left)
            BuildDialGauge(dashPanel.transform, font, "FuelGauge",
                new Vector2(-535f, 40f), 118f, "DIÉSEL", 4, false, out _fuelNeedle, out _fuelText);
            BuildDialGauge(dashPanel.transform, font, "TempGauge",
                new Vector2(-535f, -72f), 118f, "TEMP °C", 4, true, out _tempNeedle, out _tempText);

            // Primary Tachometer & Speedometer
            BuildDialGauge(dashPanel.transform, font, "Tachometer",
                new Vector2(-365f, 6f), 192f, "RPM x1000", 8, true, out _rpmNeedle, out _rpmText);
            BuildDialGauge(dashPanel.transform, font, "Speedometer",
                new Vector2(-150f, 6f), 192f, "KM/H", 6, false, out _speedNeedle, out _speedText);

            _odometerText = CreateText("OdometerText", dashPanel.transform, font, "ODO: 0.00 km", 13,
                new Vector2(-150f, -104f), new Vector2(160f, 22f), new Color(0.75f, 0.85f, 0.78f), TextAnchor.MiddleCenter);

            // Full-word Gear Box
            var gearBox = CreatePanel("GearBox", dashPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(45f, 20f), new Vector2(150f, 156f),
                new Color(0.11f, 0.13f, 0.14f, 1f));
            CreateText("GearTitle", gearBox.transform, font, "MARCHA ACTUAL", 13,
                new Vector2(0f, 58f), new Vector2(140f, 22f), new Color(0.72f, 0.78f, 0.72f), TextAnchor.MiddleCenter);
            _gearText = CreateText("GearValue", gearBox.transform, font, "N", 66,
                new Vector2(0f, 6f), new Vector2(130f, 82f), new Color(0.95f, 0.78f, 0.20f), TextAnchor.MiddleCenter);
            _gearText.fontStyle = FontStyle.Bold;
            _gearWordText = CreateText("GearWord", gearBox.transform, font, "NEUTRO", 18,
                new Vector2(0f, -54f), new Vector2(140f, 28f), new Color(0.95f, 0.90f, 0.65f), TextAnchor.MiddleCenter);
            _gearWordText.fontStyle = FontStyle.Bold;

            // Live Systems Telemetry strip under Gear Box
            _systemsText = CreateText("SystemsTelemetry", dashPanel.transform, font,
                "ACEITE: 0.0 BAR  |  BAT: 24.2 V  |  AIRE: 115 PSI", 13,
                new Vector2(145f, -92f), new Vector2(360f, 28f), new Color(0.78f, 0.86f, 0.82f), TextAnchor.MiddleCenter);

            // 8 Status Lamps (2 columns of 4)
            var lampsBox = CreatePanel("StatusLamps", dashPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(280f, 22f), new Vector2(285f, 152f),
                new Color(0.11f, 0.12f, 0.13f, 1f));

            _batteryLamp = CreateIndicatorLamp(lampsBox.transform, font, "BATERÍA", new Vector2(-68f, 52f));
            _oilLamp = CreateIndicatorLamp(lampsBox.transform, font, "ACEITE", new Vector2(-68f, 18f));
            _engineLamp = CreateIndicatorLamp(lampsBox.transform, font, "MOTOR ON", new Vector2(-68f, -16f));
            _lightsLamp = CreateIndicatorLamp(lampsBox.transform, font, "FAROS", new Vector2(-68f, -50f));

            _parkingLamp = CreateIndicatorLamp(lampsBox.transform, font, "FRENO MANO", new Vector2(68f, 52f));
            _lowFuelLamp = CreateIndicatorLamp(lampsBox.transform, font, "RESERVA", new Vector2(68f, 18f));
            _tempLamp = CreateIndicatorLamp(lampsBox.transform, font, "TEMP ALTA", new Vector2(68f, -16f));
            _faultLamp = CreateIndicatorLamp(lampsBox.transform, font, "FALLA", new Vector2(68f, -50f));

            // Ignition & Summary Buttons
            var ignGo = CreatePanel("IgnitionButton", dashPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(520f, 36f), new Vector2(170f, 58f),
                new Color(0.40f, 0.14f, 0.14f, 1f));
            _ignitionBtnBg = ignGo.GetComponent<Image>();
            var ignBtn = ignGo.AddComponent<Button>();
            ignBtn.targetGraphic = _ignitionBtnBg;
            ignBtn.onClick.AddListener(() => _input?.TriggerIgnitionFromUI());
            _ignitionBtnLabel = CreateText("IgnitionLabel", ignGo.transform, font, "ENCENDER [E]", 16,
                Vector2.zero, new Vector2(160f, 48f), Color.white, TextAnchor.MiddleCenter);
            _ignitionBtnLabel.fontStyle = FontStyle.Bold;

            var sumGo = CreatePanel("SummaryButton", dashPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(520f, -38f), new Vector2(170f, 44f),
                new Color(0.16f, 0.24f, 0.34f, 1f));
            var sumBtn = sumGo.AddComponent<Button>();
            sumBtn.targetGraphic = sumGo.GetComponent<Image>();
            sumBtn.onClick.AddListener(() => _input?.TriggerSummaryFromUI());
            CreateText("SummaryLabel", sumGo.transform, font, "RESUMEN [TAB]", 15,
                Vector2.zero, new Vector2(160f, 38f), Color.white, TextAnchor.MiddleCenter);
        }

        private void BuildSummaryModal(Transform parent, Font font)
        {
            _summaryModal = CreatePanel("SummaryModal", parent,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 40f), new Vector2(560f, 380f),
                new Color(0.06f, 0.08f, 0.10f, 0.95f));

            CreateText("SummaryTitle", _summaryModal.transform, font, "FICHA DE EVALUACIÓN DE PRÁCTICA (HU-10)", 20,
                new Vector2(0f, 150f), new Vector2(520f, 34f), new Color(0.95f, 0.80f, 0.20f), TextAnchor.MiddleCenter).fontStyle = FontStyle.Bold;

            _summaryBodyText = CreateText("SummaryBody", _summaryModal.transform, font, "", 18,
                new Vector2(0f, 15f), new Vector2(500f, 195f), Color.white, TextAnchor.MiddleLeft);

            _summaryGradeText = CreateText("SummaryGrade", _summaryModal.transform, font, "APROBADO", 28,
                new Vector2(0f, -112f), new Vector2(460f, 44f), GreenOn, TextAnchor.MiddleCenter);
            _summaryGradeText.fontStyle = FontStyle.Bold;

            CreateText("SummaryHint", _summaryModal.transform, font, "Presione [TAB] para cerrar", 14,
                new Vector2(0f, -158f), new Vector2(300f, 24f), new Color(0.7f, 0.75f, 0.75f), TextAnchor.MiddleCenter);

            _summaryModal.SetActive(false);
        }

        private void Update()
        {
            if (_vehicle == null) return;

            if (_toastPanel != null && _toastPanel.activeSelf)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f) _toastPanel.SetActive(false);
            }

            if (_minimapCamera != null)
                _minimapCamera.transform.position = _vehicle.transform.position + new Vector3(0f, 95f, 0f);

            _displayedRpm = Mathf.Lerp(_displayedRpm, _vehicle.EngineRpm, Time.deltaTime * 10f);
            _displayedSpeed = Mathf.Lerp(_displayedSpeed, _vehicle.SpeedKmh, Time.deltaTime * 12f);
            if (_vehicle.SpeedKmh <= 0.01f && _displayedSpeed < 0.25f) _displayedSpeed = 0f;

            if (_rpmNeedle != null)
                _rpmNeedle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(130f, -130f, Mathf.Clamp01(_displayedRpm / PVVTConfig.TachometerMaxRpm)));
            if (_speedNeedle != null)
                _speedNeedle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(130f, -130f, Mathf.Clamp01(_displayedSpeed / 120f)));
            if (_fuelNeedle != null)
                _fuelNeedle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(130f, -130f, Mathf.Clamp01(_vehicle.FuelPercent / 100f)));
            if (_tempNeedle != null)
            {
                float tempNorm = Mathf.InverseLerp(20f, 120f, _vehicle.CoolantTempC);
                _tempNeedle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(130f, -130f, tempNorm));
            }

            if (_rpmText != null) _rpmText.text = $"{Mathf.RoundToInt(_displayedRpm)}";
            if (_speedText != null) _speedText.text = $"{Mathf.RoundToInt(_displayedSpeed)} km/h";
            if (_odometerText != null) _odometerText.text = $"ODO: {_vehicle.OdometerKm:F2} km";
            if (_fuelText != null) _fuelText.text = $"{Mathf.RoundToInt(_vehicle.FuelPercent)}%";
            if (_tempText != null) _tempText.text = $"{Mathf.RoundToInt(_vehicle.CoolantTempC)}°C";
            if (_systemsText != null)
                _systemsText.text = $"ACEITE: {_vehicle.OilPressureBar:F1} BAR  |  BAT: {_vehicle.BatteryVolts:F1} V  |  AIRE: {_vehicle.AirBrakePsi:F0} PSI  |  BLINDAJE: {_vehicle.HullIntegrityPercent:F0}%";

            if (_gearText != null) _gearText.text = _vehicle.CurrentGearLabel;
            if (_gearWordText != null) _gearWordText.text = _vehicle.CurrentGearFullName;

            if (_camRig != null && _cameraStatusText != null)
            {
                string orbitState = _camRig.MouseOrbitActive ? "ON (Mouse+Rueda)" : "OFF";
                _cameraStatusText.text = $"VISTA: {CameraRigController.GetModeLabel(_camRig.CurrentMode)} | ÓRBITA [M]: {orbitState}";
            }

            if (_leftArrowText != null)
                _leftArrowText.color = (_vehicle.LeftSignalActive && _vehicle.BlinkPhaseOn) ? GreenOn : LampOff;
            if (_rightArrowText != null)
                _rightArrowText.color = (_vehicle.RightSignalActive && _vehicle.BlinkPhaseOn) ? GreenOn : LampOff;

            if (_batteryLamp != null) _batteryLamp.color = _vehicle.BatteryIndicatorOn ? RedOn : LampOff;
            if (_oilLamp != null) _oilLamp.color = _vehicle.OilPressureIndicatorOn ? AmberOn : LampOff;
            if (_engineLamp != null) _engineLamp.color = _vehicle.EngineRunningIndicatorOn ? GreenOn : LampOff;
            if (_lightsLamp != null) _lightsLamp.color = _vehicle.HeadlightsOn ? BlueOn : LampOff;
            if (_parkingLamp != null) _parkingLamp.color = _vehicle.ParkingBrakeOn ? RedOn : LampOff;
            if (_lowFuelLamp != null) _lowFuelLamp.color = _vehicle.LowFuelWarning ? AmberOn : LampOff;
            if (_tempLamp != null) _tempLamp.color = _vehicle.CoolantTempC >= 100f ? RedOn : LampOff;
            if (_faultLamp != null)
                _faultLamp.color = (_vehicle.ActiveFault != FaultType.None && _vehicle.FaultFlashOn) ? RedOn : LampOff;

            if (_reversePipPanel != null)
            {
                bool showPip = _vehicle.IsReversing && _vehicle.ReverseCameraTexture != null;
                if (_reversePipPanel.activeSelf != showPip)
                    _reversePipPanel.SetActive(showPip);
                if (showPip && _reversePipImage != null && _reversePipImage.texture == null)
                    _reversePipImage.texture = _vehicle.ReverseCameraTexture;
            }

            if (_faultBanner != null)
            {
                bool hasFault = _vehicle.ActiveFault != FaultType.None;
                _faultBanner.SetActive(hasFault);
                if (hasFault && _faultBannerText != null)
                {
                    string fName = _vehicle.ActiveFault == FaultType.BrakeFailure ? "FALLA DE FRENOS" : "SOBRECALENTAMIENTO MOTOR";
                    _faultBannerText.text = $"¡ALERTA: {fName}! DETENGA EL BLINDADO PARA RESOLVER";
                }
            }

            if (_telemetryText != null)
                _telemetryText.text = $"TERRENO: {SurfaceNameEs(_vehicle.CurrentSurface)}\nCHECKPOINTS: {_vehicle.CheckpointsPassed}/{_vehicle.TotalCheckpoints}";

            if (_ignitionBtnBg != null && _ignitionBtnLabel != null)
            {
                switch (_vehicle.State)
                {
                    case EngineState.Off:
                        _ignitionBtnBg.color = new Color(0.42f, 0.15f, 0.15f, 1f);
                        _ignitionBtnLabel.text = "ENCENDER [E]";
                        break;
                    case EngineState.Cranking:
                        _ignitionBtnBg.color = new Color(0.55f, 0.42f, 0.10f, 1f);
                        _ignitionBtnLabel.text = "ARRANCANDO...";
                        break;
                    case EngineState.Running:
                        _ignitionBtnBg.color = new Color(0.14f, 0.45f, 0.20f, 1f);
                        _ignitionBtnLabel.text = "APAGAR [E]";
                        break;
                }
            }

            if (_summaryModal != null)
            {
                if (_summaryModal.activeSelf != _vehicle.SummaryVisible)
                    _summaryModal.SetActive(_vehicle.SummaryVisible);

                if (_vehicle.SummaryVisible && _summaryBodyText != null && _summaryGradeText != null)
                {
                    _summaryBodyText.text =
                        $"Tiempo total de práctica : {_vehicle.SessionTimeSeconds:F1} s\n" +
                        $"Distancia recorrida      : {_vehicle.OdometerKm:F2} km\n" +
                        $"Velocidad máxima         : {_vehicle.MaxSpeedKmh:F1} km/h\n" +
                        $"Velocidad promedio       : {_vehicle.AverageSpeedKmh:F1} km/h\n" +
                        $"Combustible restante     : {_vehicle.FuelLiters:F1} L ({_vehicle.FuelPercent:F0}%)\n" +
                        $"Integridad del blindaje  : {_vehicle.HullIntegrityPercent:F0}% ({_vehicle.CollisionCount} impactos)\n" +
                        $"Checkpoints superados    : {_vehicle.CheckpointsPassed} / {_vehicle.TotalCheckpoints}\n" +
                        $"Fallas resueltas         : {_vehicle.FaultsResolved}";

                    bool passed = _vehicle.PassedPractice;
                    _summaryGradeText.text = passed ? "CALIFICACIÓN: APROBADO" : "CALIFICACIÓN: EN PROGRESO";
                    _summaryGradeText.color = passed ? GreenOn : AmberOn;
                }
            }
        }

        private static string SurfaceNameEs(SurfaceType s)
        {
            switch (s)
            {
                case SurfaceType.Dirt: return "TIERRA";
                case SurfaceType.Mud: return "LODO";
                case SurfaceType.Gravel: return "PIEDRA / BACHES";
                default: return "ASFALTO";
            }
        }

        private void BuildDialGauge(
            Transform parent, Font font, string name, Vector2 pos, float size, string unitLabel,
            int majorTicks, bool hasRedline, out RectTransform needleRect, out Text readoutText)
        {
            var container = new GameObject(name);
            container.transform.SetParent(parent, false);
            var rt = container.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);

            var dialImg = container.AddComponent<Image>();
            dialImg.sprite = CreateDialSprite(256, majorTicks, hasRedline);

            int unitFont = size < 140f ? 10 : 13;
            int readFont = size < 140f ? 14 : 19;
            float unitY = size < 140f ? -18f : -32f;
            float readY = size < 140f ? -34f : -54f;

            CreateText("Unit", container.transform, font, unitLabel, unitFont,
                new Vector2(0f, unitY), new Vector2(100f, 20f), new Color(0.70f, 0.76f, 0.72f), TextAnchor.MiddleCenter);

            readoutText = CreateText("Readout", container.transform, font, "0", readFont,
                new Vector2(0f, readY), new Vector2(110f, 26f), Color.white, TextAnchor.MiddleCenter);
            readoutText.fontStyle = FontStyle.Bold;

            var needleGo = new GameObject("Needle");
            needleGo.transform.SetParent(container.transform, false);
            needleRect = needleGo.AddComponent<RectTransform>();
            needleRect.anchorMin = needleRect.anchorMax = new Vector2(0.5f, 0.5f);
            needleRect.pivot = new Vector2(0.5f, 0.12f);
            needleRect.anchoredPosition = Vector2.zero;
            needleRect.sizeDelta = new Vector2(size < 140f ? 3.5f : 5f, size * 0.42f);
            needleGo.AddComponent<Image>().color = new Color(0.95f, 0.28f, 0.16f, 1f);
        }

        private Image CreateIndicatorLamp(Transform parent, Font font, string label, Vector2 pos)
        {
            var row = new GameObject("Lamp_" + label);
            row.transform.SetParent(parent, false);
            var rt = row.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(130f, 22f);

            var dotGo = new GameObject("Dot");
            dotGo.transform.SetParent(row.transform, false);
            var dotRt = dotGo.AddComponent<RectTransform>();
            dotRt.anchorMin = dotRt.anchorMax = dotRt.pivot = new Vector2(0f, 0.5f);
            dotRt.anchoredPosition = new Vector2(6f, 0f);
            dotRt.sizeDelta = new Vector2(13f, 13f);

            var dotImg = dotGo.AddComponent<Image>();
            dotImg.color = LampOff;

            CreateText("Label", row.transform, font, label, 11,
                new Vector2(12f, 0f), new Vector2(100f, 20f), new Color(0.88f, 0.90f, 0.88f), TextAnchor.MiddleLeft);

            return dotImg;
        }

        private static GameObject CreatePanel(
            string name, Transform parent,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            go.AddComponent<Image>().color = color;
            return go;
        }

        private static Text CreateText(
            string name, Transform parent, Font font, string content, int fontSize,
            Vector2 anchoredPos, Vector2 size, Color color, TextAnchor alignment)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var txt = go.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        private static Sprite CreateDialSprite(int size, int majorTicks, bool hasRedline)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            float half = size * 0.5f;
            float rOuter = half - 2f;
            float rInner = half - 7f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > rOuter) pixels[y * size + x] = new Color32(0, 0, 0, 0);
                    else if (dist > rInner) pixels[y * size + x] = new Color32(85, 95, 90, 255);
                    else pixels[y * size + x] = new Color32(22, 25, 27, 245);
                }
            }

            for (int i = 0; i <= majorTicks; i++)
            {
                float t = i / (float)majorTicks;
                float rad = Mathf.Lerp(220f, -40f, t) * Mathf.Deg2Rad;
                Color32 tickCol = (hasRedline && t >= 0.78f)
                    ? new Color32(235, 65, 50, 255)
                    : new Color32(225, 232, 225, 255);
                DrawTick(pixels, size, half, rad, rInner - 18f, rInner - 2f, 2, tickCol);
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static void DrawTick(Color32[] pixels, int size, float center, float rad, float r0, float r1, int thickness, Color32 col)
        {
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);
            for (float r = r0; r <= r1; r += 0.8f)
            {
                int cx = Mathf.RoundToInt(center + cos * r);
                int cy = Mathf.RoundToInt(center + sin * r);
                for (int oy = -thickness; oy <= thickness; oy++)
                {
                    for (int ox = -thickness; ox <= thickness; ox++)
                    {
                        int px = cx + ox;
                        int py = cy + oy;
                        if (px >= 0 && px < size && py >= 0 && py < size)
                            pixels[py * size + px] = col;
                    }
                }
            }
        }
    }
}
