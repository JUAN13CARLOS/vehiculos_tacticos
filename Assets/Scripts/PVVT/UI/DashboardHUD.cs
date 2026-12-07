using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using PVVT.Core;
using PVVT.Input;
using PVVT.Vehicle;

namespace PVVT.UI
{
    /// <summary>
    /// Procedurally builds the tactical vehicle HUD:
    /// - Analog Tachometer (0..4000 RPM)
    /// - Analog + Digital Speedometer (0..120 km/h)
    /// - Large Gear Indicator (N, 1..5)
    /// - Status/Warning Lights (Battery, Oil Pressure, Engine Running)
    /// - Clickable Ignition Switch Button (synced with [E])
    /// - Discrete controls legend
    /// </summary>
    public sealed class DashboardHUD : MonoBehaviour
    {
        private ArmoredVehicleController _vehicle;
        private VehicleInputReader _input;

        private RectTransform _rpmNeedle;
        private RectTransform _speedNeedle;
        private Text _rpmText;
        private Text _speedText;
        private Text _gearText;

        private Image _batteryLamp;
        private Image _oilLamp;
        private Image _engineLamp;

        private Image _ignitionBtnBg;
        private Text _ignitionBtnLabel;

        private float _displayedRpm;
        private float _displayedSpeed;

        private static readonly Color LampOffColor = new Color(0.16f, 0.17f, 0.18f, 1f);
        private static readonly Color BatteryOnColor = new Color(0.95f, 0.25f, 0.18f, 1f);
        private static readonly Color OilOnColor = new Color(0.98f, 0.65f, 0.12f, 1f);
        private static readonly Color EngineOnColor = new Color(0.20f, 0.88f, 0.35f, 1f);

        public void Initialize(ArmoredVehicleController vehicle, VehicleInputReader input)
        {
            _vehicle = vehicle;
            _input = input;

            EnsureInputSystemEventSystem();
            BuildCanvas();
        }

        private void EnsureInputSystemEventSystem()
        {
            var existing = Object.FindObjectsByType<EventSystem>();
            foreach (var es in existing)
            {
                Destroy(es.gameObject);
            }

            var esGo = new GameObject("PVVT_EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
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

            // Discrete controls legend in top-left corner
            BuildControlsLegend(canvasGo.transform, uiFont);

            // Bottom tactical dashboard bar
            var dashPanel = CreatePanel("DashboardPanel", canvasGo.transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 16f), new Vector2(960f, 225f),
                new Color(0.07f, 0.08f, 0.09f, 0.86f));

            // 1. Tachometer (left)
            BuildDialGauge(dashPanel.transform, uiFont, "Tachometer",
                new Vector2(-310f, 5f), 185f, "RPM x1000", 8, true,
                out _rpmNeedle, out _rpmText);

            // 2. Speedometer (center-left)
            BuildDialGauge(dashPanel.transform, uiFont, "Speedometer",
                new Vector2(-95f, 5f), 185f, "KM/H", 6, false,
                out _speedNeedle, out _speedText);

            // 3. Gear Indicator (center-right)
            var gearBox = CreatePanel("GearBox", dashPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(105f, 10f), new Vector2(125f, 150f),
                new Color(0.11f, 0.13f, 0.14f, 1f));

            CreateText("GearTitle", gearBox.transform, uiFont, "MARCHA", 16,
                new Vector2(0f, 52f), new Vector2(115f, 26f), new Color(0.72f, 0.78f, 0.72f), TextAnchor.MiddleCenter);

            _gearText = CreateText("GearValue", gearBox.transform, uiFont, "N", 72,
                new Vector2(0f, -12f), new Vector2(115f, 95f), new Color(0.95f, 0.78f, 0.20f), TextAnchor.MiddleCenter);
            _gearText.fontStyle = FontStyle.Bold;

            // 4. Warning / Status Lamps (Testigos)
            var lampsBox = CreatePanel("StatusLamps", dashPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(270f, 38f), new Vector2(170f, 100f),
                new Color(0.11f, 0.12f, 0.13f, 1f));

            _batteryLamp = CreateIndicatorLamp(lampsBox.transform, uiFont, "BATERÍA", new Vector2(0f, 30f));
            _oilLamp = CreateIndicatorLamp(lampsBox.transform, uiFont, "ACEITE", new Vector2(0f, 0f));
            _engineLamp = CreateIndicatorLamp(lampsBox.transform, uiFont, "MOTOR ON", new Vector2(0f, -30f));

            // 5. Clickable Ignition Switch
            var btnGo = CreatePanel("IgnitionButton", dashPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(270f, -54f), new Vector2(170f, 56f),
                new Color(0.35f, 0.14f, 0.14f, 1f));
            _ignitionBtnBg = btnGo.GetComponent<Image>();

            var btn = btnGo.AddComponent<Button>();
            btn.targetGraphic = _ignitionBtnBg;
            btn.onClick.AddListener(() => _input?.TriggerIgnitionFromUI());

            _ignitionBtnLabel = CreateText("IgnitionLabel", btnGo.transform, uiFont, "ENCENDER [E]", 18,
                Vector2.zero, new Vector2(160f, 48f), Color.white, TextAnchor.MiddleCenter);
            _ignitionBtnLabel.fontStyle = FontStyle.Bold;
        }

        private void BuildControlsLegend(Transform parent, Font font)
        {
            var legend = CreatePanel("ControlsLegend", parent,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -16f), new Vector2(310f, 152f),
                new Color(0.05f, 0.06f, 0.07f, 0.72f));

            string text =
                "CONTROLES VVT\n" +
                "[E] / Clic : Encendido / Apagar\n" +
                "[W/S] o [↑/↓] : Acelerar / Freno\n" +
                "[A/D] o [←/→] : Dirección\n" +
                "[Shift/Q] | [Ctrl/Z] : Subir / Bajar marcha\n" +
                "[C] : Cámara Cabina / Exterior";

            CreateText("LegendText", legend.transform, font, text, 14,
                Vector2.zero, new Vector2(288f, 136f), new Color(0.85f, 0.88f, 0.85f), TextAnchor.MiddleLeft);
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

            CreateText("Unit", container.transform, font, unitLabel, 13,
                new Vector2(0f, -32f), new Vector2(110f, 22f), new Color(0.70f, 0.76f, 0.72f), TextAnchor.MiddleCenter);

            readoutText = CreateText("Readout", container.transform, font, "0", 20,
                new Vector2(0f, -54f), new Vector2(120f, 28f), Color.white, TextAnchor.MiddleCenter);
            readoutText.fontStyle = FontStyle.Bold;

            // Needle
            var needleGo = new GameObject("Needle");
            needleGo.transform.SetParent(container.transform, false);
            needleRect = needleGo.AddComponent<RectTransform>();
            needleRect.anchorMin = needleRect.anchorMax = new Vector2(0.5f, 0.5f);
            needleRect.pivot = new Vector2(0.5f, 0.12f);
            needleRect.anchoredPosition = Vector2.zero;
            needleRect.sizeDelta = new Vector2(5f, size * 0.42f);

            var needleImg = needleGo.AddComponent<Image>();
            needleImg.color = new Color(0.95f, 0.28f, 0.16f, 1f);
        }

        private Image CreateIndicatorLamp(Transform parent, Font font, string label, Vector2 pos)
        {
            var row = new GameObject("Lamp_" + label);
            row.transform.SetParent(parent, false);
            var rt = row.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(154f, 24f);

            var dotGo = new GameObject("Dot");
            dotGo.transform.SetParent(row.transform, false);
            var dotRt = dotGo.AddComponent<RectTransform>();
            dotRt.anchorMin = dotRt.anchorMax = dotRt.pivot = new Vector2(0f, 0.5f);
            dotRt.anchoredPosition = new Vector2(8f, 0f);
            dotRt.sizeDelta = new Vector2(16f, 16f);

            var dotImg = dotGo.AddComponent<Image>();
            dotImg.color = LampOffColor;

            CreateText("Label", row.transform, font, label, 13,
                new Vector2(14f, 0f), new Vector2(120f, 22f), new Color(0.88f, 0.90f, 0.88f), TextAnchor.MiddleLeft);

            return dotImg;
        }

        private void Update()
        {
            if (_vehicle == null) return;

            _displayedRpm = Mathf.Lerp(_displayedRpm, _vehicle.EngineRpm, Time.deltaTime * 10f);
            _displayedSpeed = Mathf.Lerp(_displayedSpeed, _vehicle.SpeedKmh, Time.deltaTime * 12f);
            if (_vehicle.SpeedKmh <= 0.01f && _displayedSpeed < 0.25f)
                _displayedSpeed = 0f;

            // Sweep angle: +130 deg (left bottom) to -130 deg (right bottom)
            float rpmNorm = Mathf.Clamp01(_displayedRpm / PVVTConfig.TachometerMaxRpm);
            if (_rpmNeedle != null)
                _rpmNeedle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(130f, -130f, rpmNorm));

            float speedNorm = Mathf.Clamp01(_displayedSpeed / 120f);
            if (_speedNeedle != null)
                _speedNeedle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(130f, -130f, speedNorm));

            if (_rpmText != null)
                _rpmText.text = $"{Mathf.RoundToInt(_displayedRpm)}";

            if (_speedText != null)
                _speedText.text = $"{Mathf.RoundToInt(_displayedSpeed)} km/h";

            if (_gearText != null)
                _gearText.text = _vehicle.CurrentGearLabel;

            if (_batteryLamp != null)
                _batteryLamp.color = _vehicle.BatteryIndicatorOn ? BatteryOnColor : LampOffColor;

            if (_oilLamp != null)
                _oilLamp.color = _vehicle.OilPressureIndicatorOn ? OilOnColor : LampOffColor;

            if (_engineLamp != null)
                _engineLamp.color = _vehicle.EngineRunningIndicatorOn ? EngineOnColor : LampOffColor;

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

            var img = go.AddComponent<Image>();
            img.color = color;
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

                    if (dist > rOuter)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                    }
                    else if (dist > rInner)
                    {
                        pixels[y * size + x] = new Color32(85, 95, 90, 255);
                    }
                    else
                    {
                        pixels[y * size + x] = new Color32(22, 25, 27, 245);
                    }
                }
            }

            // Draw radial tick marks from 130 deg to -130 deg (clockwise from bottom-left)
            for (int i = 0; i <= majorTicks; i++)
            {
                float t = i / (float)majorTicks;
                float angleDeg = Mathf.Lerp(220f, -40f, t); // 0 = right, 90 = top
                float rad = angleDeg * Mathf.Deg2Rad;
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
