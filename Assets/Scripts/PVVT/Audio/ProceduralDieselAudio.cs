using System;
using UnityEngine;
using PVVT.Vehicle;

namespace PVVT.Audio
{
    /// <summary>
    /// 100% procedural real-time audio synthesis for heavy diesel starter cranking and engine rumble
    /// via OnAudioFilterRead (zero external .wav/.mp3 dependencies).
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class ProceduralDieselAudio : MonoBehaviour
    {
        private ArmoredVehicleController _vehicle;
        private int _sampleRate;

        // Audio-thread shared state
        private volatile int _stateInt;
        private volatile float _rpm;
        private volatile float _throttle;

        // Oscillator phases (audio thread only)
        private double _crankPhase;
        private double _starterPhase;
        private double _firingPhase;
        private double _subPhase;
        private float _masterGain;
        private float _noiseFilter;
        private float _impactEnv;
        private double _impactThudPhase;
        private uint _rngState = 0x12345678u;

        public void Initialize(ArmoredVehicleController vehicle)
        {
            _vehicle = vehicle;
            _sampleRate = AudioSettings.outputSampleRate;
            if (_sampleRate <= 0) _sampleRate = 48000;

            var source = GetComponent<AudioSource>();
            source.playOnAwake = true;
            source.loop = true;
            source.spatialBlend = 0f; // Clear 2D/cockpit mix
            source.volume = 0.85f;

            // Silent carrier clip ensures Unity invokes OnAudioFilterRead continuously
            var carrier = AudioClip.Create("PVVT_ProceduralCarrier", _sampleRate, 1, _sampleRate, false);
            float[] silence = new float[_sampleRate];
            carrier.SetData(silence, 0);
            source.clip = carrier;
            source.Play();

            if (_vehicle != null)
                _vehicle.ImpactOccurred += OnVehicleImpact;
        }

        private void OnDestroy()
        {
            if (_vehicle != null)
                _vehicle.ImpactOccurred -= OnVehicleImpact;
        }

        private void OnVehicleImpact(float intensity, Vector3 point)
        {
            _impactEnv = Mathf.Max(_impactEnv, Mathf.Clamp(0.25f + intensity * 0.75f, 0.25f, 1.0f));
        }

        private void Update()
        {
            if (_vehicle == null) return;
            _stateInt = (int)_vehicle.State;
            _rpm = _vehicle.EngineRpm;
            _throttle = _vehicle.Throttle;
        }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            if (_sampleRate <= 0) return;

            int state = _stateInt;
            float rpm = _rpm;
            float throttle = _throttle;
            double dt = 1.0 / _sampleRate;

            float targetGain = state == 0 ? 0f : (state == 1 ? 0.35f : 0.42f + throttle * 0.22f);

            // 6-cylinder 4-stroke diesel firing frequency (Hz)
            float clampedRpm = rpm < 250f ? 250f : rpm;
            double firingHz = (clampedRpm / 60.0) * 3.0;
            double subHz = firingHz * 0.5;

            for (int i = 0; i < data.Length; i += channels)
            {
                _masterGain += (targetGain - _masterGain) * 0.0015f;

                float sample = 0f;

                if (_masterGain > 0.0005f)
                {
                    if (state == 1)
                    {
                        // Cranking: rhythmic compression pulses (~4.4 Hz) + starter electric motor
                        _crankPhase += 2.0 * Math.PI * 4.4 * dt;
                        _starterPhase += 2.0 * Math.PI * 195.0 * dt;
                        if (_crankPhase > 2.0 * Math.PI) _crankPhase -= 2.0 * Math.PI;
                        if (_starterPhase > 2.0 * Math.PI) _starterPhase -= 2.0 * Math.PI;

                        float pulse = 0.35f + 0.65f * (0.5f + 0.5f * (float)Math.Sin(_crankPhase));
                        float starterTone = (float)Math.Sin(_starterPhase) * 0.30f + (float)Math.Sin(_starterPhase * 2.1) * 0.15f;
                        float crankRumble = (float)Math.Sin(_crankPhase * 7.0) * 0.45f;
                        sample = (starterTone + crankRumble) * pulse;
                    }
                    else if (state == 2)
                    {
                        // Heavy diesel engine synthesis
                        _firingPhase += 2.0 * Math.PI * firingHz * dt;
                        _subPhase += 2.0 * Math.PI * subHz * dt;
                        if (_firingPhase > 2.0 * Math.PI) _firingPhase -= 2.0 * Math.PI;
                        if (_subPhase > 2.0 * Math.PI) _subPhase -= 2.0 * Math.PI;

                        float f1 = (float)Math.Sin(_firingPhase);
                        float f2 = (float)Math.Sin(_firingPhase * 2.0) * (0.42f + throttle * 0.25f);
                        float f3 = (float)Math.Sin(_firingPhase * 3.0) * (0.20f + throttle * 0.20f);
                        float sub = (float)Math.Sin(_subPhase) * 0.55f;

                        // Filtered combustion noise
                        float white = NextWhiteNoise();
                        float cutoff = 0.04f + throttle * 0.09f;
                        _noiseFilter += (white - _noiseFilter) * cutoff;

                        float raw = (sub + f1 * 0.65f + f2 + f3) * 0.42f + _noiseFilter * (0.28f + throttle * 0.35f);
                        // Soft diesel saturation
                        sample = (float)Math.Tanh(raw * (1.25f + throttle * 0.6f));
                    }
                }

                // Procedural collision thud + metallic crunch
                if (_impactEnv > 0.001f)
                {
                    _impactThudPhase += 2.0 * Math.PI * (62.0 + _impactEnv * 45.0) * dt;
                    if (_impactThudPhase > 2.0 * Math.PI) _impactThudPhase -= 2.0 * Math.PI;
                    float thud = (float)Math.Sin(_impactThudPhase) * 0.65f;
                    float crunch = NextWhiteNoise() * 0.45f;
                    sample += (thud + crunch) * _impactEnv * 0.85f;
                    _impactEnv *= 0.99965f;
                }

                float outVal = Mathf.Clamp(sample * _masterGain + (_impactEnv > 0.001f ? sample * 0.5f : 0f), -0.95f, 0.95f);
                for (int c = 0; c < channels; c++)
                {
                    data[i + c] = outVal;
                }
            }
        }

        private float NextWhiteNoise()
        {
            // Fast xorshift32 PRNG safe for audio thread
            uint x = _rngState;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _rngState = x;
            return (x / (float)uint.MaxValue) * 2f - 1f;
        }
    }
}
