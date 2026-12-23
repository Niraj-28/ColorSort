using UnityEngine;

namespace ColorSortMaster.Systems
{
    /// <summary>
    /// Procedural audio: a calm ambient music loop plus juicy, lightweight SFX.
    /// Zero external audio assets required, so the game ships small and never
    /// breaks because a clip is missing.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Optional custom clips (procedurally generated when empty)")]
        [SerializeField] private AudioClip _selectClip;
        [SerializeField] private AudioClip _pourClip;
        [SerializeField] private AudioClip _invalidClip;
        [SerializeField] private AudioClip _undoClip;
        [SerializeField] private AudioClip _victoryClip;
        [SerializeField] private AudioClip _buttonClip;
        [SerializeField] private AudioClip _coinClip;
        [SerializeField] private AudioClip _completeClip;
        [SerializeField] private AudioClip _musicClip;

        [Header("Mix")]
        [SerializeField, Range(0f, 1f)] private float _sfxVolume = 0.85f;
        [SerializeField, Range(0f, 1f)] private float _musicVolume = 0.5f;

        private AudioSource _sfxSource;
        private AudioSource _musicSource;
        private float _musicTargetVolume;
        private bool _adPlaybackActive;
        private AudioClip[] _starClips;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            _musicSource.loop = true;
            _musicSource.spatialBlend = 0f;
            _musicSource.volume = 0f;

            EnsureFallbackClips();
            StartMusic();
        }

        private void Update()
        {
            if (_musicSource == null) return;

            bool shouldPlay = _musicClip != null && !_adPlaybackActive && SaveManager.IsMusicEnabled;
            _musicTargetVolume = shouldPlay ? _musicVolume : 0f;

            if (_musicSource.clip == null && _musicClip != null)
            {
                _musicSource.clip = _musicClip;
                _musicSource.Play();
            }

            _musicSource.volume = Mathf.MoveTowards(_musicSource.volume, _musicTargetVolume, Time.unscaledDeltaTime * 0.8f);

            if (shouldPlay && !_musicSource.isPlaying && _musicSource.clip != null)
            {
                _musicSource.Play();
            }
        }

        public void StartMusic()
        {
            if (_musicClip == null || _musicSource == null) return;
            if (_musicSource.isPlaying) return;
            _musicSource.clip = _musicClip;
            _musicSource.volume = 0f;
            _musicSource.Play();
        }

        /// <summary>Duck all audio while a full-screen ad is on screen (AdMob best practice).</summary>
        public void SetAdPlaybackActive(bool active)
        {
            _adPlaybackActive = active;
            if (_sfxSource != null) _sfxSource.mute = active;
        }

        public void RefreshMusicPreference()
        {
            // Handled every frame in Update; kept for clarity / external callers.
        }

        public void PlayTubeSelect() => PlayClip(_selectClip, 0.55f);
        public void PlayPour() => PlayClip(_pourClip, 0.65f);
        public void PlayInvalidMove() => PlayClip(_invalidClip, 0.5f);
        public void PlayUndo() => PlayClip(_undoClip, 0.5f);
        public void PlayVictory() => PlayClip(_victoryClip, 0.8f);
        public void PlayButtonClick() => PlayClip(_buttonClip, 0.45f);
        public void PlayCoin() => PlayClip(_coinClip, 0.6f);
        public void PlayComplete() => PlayClip(_completeClip, 0.65f);

        public void PlayStar(int index)
        {
            if (_starClips == null)
            {
                _starClips = new AudioClip[3];
                for (int i = 0; i < _starClips.Length; i++)
                {
                    _starClips[i] = CreateSparkleClip($"Star_{i}", 780f + i * 180f);
                }
            }

            AudioClip clip = _starClips[Mathf.Clamp(index, 0, _starClips.Length - 1)];
            PlayClip(clip, 0.55f);
        }

        private void PlayClip(AudioClip clip, float volume)
        {
            if (clip == null || _sfxSource == null) return;
            if (!SaveManager.IsSoundEnabled) return;
            if (_adPlaybackActive) return;
            _sfxSource.PlayOneShot(clip, volume * _sfxVolume);
        }

        // ==================================================================
        //  PROCEDURAL CLIPS
        // ==================================================================
        private void EnsureFallbackClips()
        {
            if (_selectClip == null) _selectClip = CreateBlip("Select", 620f, 900f, 0.085f);
            if (_pourClip == null) _pourClip = CreatePourClip();
            if (_invalidClip == null) _invalidClip = CreateBlip("Invalid", 190f, 120f, 0.16f);
            if (_undoClip == null) _undoClip = CreateBlip("Undo", 420f, 640f, 0.11f);
            if (_buttonClip == null) _buttonClip = CreateBlip("Button", 880f, 980f, 0.05f);
            if (_coinClip == null) _coinClip = CreateCoinClip();
            if (_completeClip == null) _completeClip = CreateCompleteClip();
            if (_victoryClip == null) _victoryClip = CreateVictoryClip();
            if (_musicClip == null) _musicClip = CreateAmbientLoop();
        }

        private static AudioClip CreateBlip(string clipName, float startFreq, float endFreq, float duration)
        {
            const int sampleRate = 22050;
            int count = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] samples = new float[count];

            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                float env = Mathf.Pow(1f - t, 2.2f) * Mathf.Clamp01(t * 40f);
                phase += 2f * Mathf.PI * freq / sampleRate;
                samples[i] = Mathf.Sin(phase) * env * 0.4f;
            }

            return BuildClip(clipName, samples, sampleRate);
        }

        private static AudioClip CreatePourClip()
        {
            const int sampleRate = 22050;
            const float duration = 0.42f;
            int count = Mathf.RoundToInt(sampleRate * duration);
            float[] samples = new float[count];
            float lowPass = 0f;
            float phase = 0f;
            System.Random rng = new System.Random(7);
            float wobble = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;

                // Glug: descending sine with a bubbly tremolo
                wobble += 0.0009f + t * 0.0006f;
                float freq = Mathf.Lerp(300f, 150f, t) + Mathf.Sin(wobble * 900f) * 26f;
                phase += 2f * Mathf.PI * freq / sampleRate;
                float glug = Mathf.Sin(phase) * 0.22f * Mathf.Pow(1f - t, 1.6f);

                // Watery noise
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lowPass += (noise - lowPass) * 0.12f;
                float water = lowPass * 0.20f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 1.1f));

                samples[i] = (glug + water) * Mathf.Clamp01(t * 18f);
            }

            return BuildClip("Pour", samples, sampleRate);
        }

        private static AudioClip CreateCoinClip()
        {
            const int sampleRate = 22050;
            const float duration = 0.22f;
            int count = Mathf.RoundToInt(sampleRate * duration);
            float[] samples = new float[count];

            float[] freqs = { 1046.5f, 1568f };
            for (int n = 0; n < freqs.Length; n++)
            {
                int offset = n * Mathf.RoundToInt(sampleRate * 0.045f);
                for (int i = offset; i < count; i++)
                {
                    float t = (i - offset) / (float)(count - offset);
                    float env = Mathf.Pow(1f - t, 3f) * Mathf.Clamp01(t * 50f);
                    samples[i] += Mathf.Sin(2f * Mathf.PI * freqs[n] * (i - offset) / (float)sampleRate) * env * 0.24f;
                }
            }

            return BuildClip("Coin", samples, sampleRate);
        }

        private static AudioClip CreateSparkleClip(string name, float frequency)
        {
            const int sampleRate = 22050;
            const float duration = 0.26f;
            int count = Mathf.RoundToInt(sampleRate * duration);
            float[] samples = new float[count];

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float env = Mathf.Pow(1f - t, 3.2f) * Mathf.Clamp01(t * 60f);
                float tone = Mathf.Sin(2f * Mathf.PI * frequency * i / sampleRate) * 0.24f;
                float harmonic = Mathf.Sin(2f * Mathf.PI * frequency * 2f * i / sampleRate) * 0.10f;
                samples[i] = (tone + harmonic) * env;
            }

            return BuildClip(name, samples, sampleRate);
        }

        private static AudioClip CreateCompleteClip()
        {
            const int sampleRate = 22050;
            float[] notes = { 659.25f, 830.61f, 987.77f }; // E5, G#5, B5
            float noteDur = 0.09f;
            int perNote = Mathf.RoundToInt(sampleRate * noteDur);
            int count = perNote * notes.Length + Mathf.RoundToInt(sampleRate * 0.16f);
            float[] samples = new float[count];

            for (int n = 0; n < notes.Length; n++)
            {
                for (int i = 0; i < count - n * perNote; i++)
                {
                    float t = i / (float)sampleRate;
                    float env = Mathf.Exp(-t * 9f) * Mathf.Clamp01(t * 80f);
                    samples[n * perNote + i] += Mathf.Sin(2f * Mathf.PI * notes[n] * t) * env * 0.20f;
                }
            }

            return BuildClip("Complete", samples, sampleRate);
        }

        private static AudioClip CreateVictoryClip()
        {
            const int sampleRate = 22050;
            float[] melody = { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f };
            float noteDur = 0.115f;
            int perNote = Mathf.RoundToInt(sampleRate * noteDur);
            int tail = Mathf.RoundToInt(sampleRate * 0.5f);
            int count = perNote * melody.Length + tail;
            float[] samples = new float[count];

            for (int n = 0; n < melody.Length; n++)
            {
                for (int i = 0; i < count - n * perNote; i++)
                {
                    float t = i / (float)sampleRate;
                    float env = Mathf.Exp(-t * 4.2f) * Mathf.Clamp01(t * 90f);
                    float fundamental = Mathf.Sin(2f * Mathf.PI * melody[n] * t);
                    float octave = Mathf.Sin(2f * Mathf.PI * melody[n] * 2f * t) * 0.25f;
                    samples[n * perNote + i] += (fundamental + octave) * env * 0.17f;
                }
            }

            return BuildClip("Victory", samples, sampleRate);
        }

        /// <summary>
        /// 16 second seamless ambient loop: warm pad chords + sparse music-box arpeggio.
        /// </summary>
        private static AudioClip CreateAmbientLoop()
        {
            const int sampleRate = 22050;
            const float duration = 16f;
            const float chordLength = 4f;
            int count = Mathf.RoundToInt(sampleRate * duration);
            float[] samples = new float[count];

            // A minor, F major, C major, G major
            float[][] chords =
            {
                new[] { 110.00f, 261.63f, 329.63f, 440.00f }, // A2 C4 E4 A4
                new[] { 87.31f, 220.00f, 261.63f, 349.23f },  // F2 A3 C4 F4
                new[] { 130.81f, 246.94f, 329.63f, 392.00f }, // C3 B3 E4 G4
                new[] { 98.00f, 246.94f, 293.66f, 392.00f }   // G2 B3 D4 G4
            };

            float[] arpeggio = { 440.00f, 523.25f, 659.25f, 783.99f, 880.00f, 1046.50f };
            int[] arpSteps = { 0, 2, 1, 3, 2, 4, 3, 5, 2, 4, 1, 3, 0, -1, -1, -1 };

            for (int i = 0; i < count; i++)
            {
                float time = i / (float)sampleRate;
                int block = Mathf.FloorToInt(time / chordLength) % chords.Length;
                int next = (block + 1) % chords.Length;
                float local = time - Mathf.Floor(time / chordLength) * chordLength;
                float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.72f, 1f, local / chordLength));

                float pad = 0f;
                pad += ChordSample(chords[block], time) * (1f - blend);
                pad += ChordSample(chords[next], time) * blend;

                // Gentle stereo-free tremolo keeps the pad alive.
                float breath = 0.86f + Mathf.Sin(time * 0.55f) * 0.08f;
                pad *= breath;

                // Music box arpeggio (one note every 0.5s, leaving air at the loop seam)
                float arp = 0f;
                float step = Mathf.Floor(time / 0.5f);
                float within = time - step * 0.5f;
                int stepIndex = Mathf.RoundToInt(step) % arpSteps.Length;
                int noteIndex = arpSteps[stepIndex];
                if (noteIndex >= 0 && time < duration - 0.6f)
                {
                    float freq = arpeggio[Mathf.Clamp(noteIndex, 0, arpeggio.Length - 1)];
                    float env = Mathf.Exp(-within * 4.6f) * Mathf.Clamp01(within * 120f);
                    arp = Mathf.Sin(2f * Mathf.PI * freq * time) * env * 0.055f;
                    arp += Mathf.Sin(2f * Mathf.PI * freq * 2f * time) * env * 0.018f;
                }

                samples[i] = (pad * 0.045f + arp) * 0.9f;
            }

            return BuildClip("AmbientLoop", samples, sampleRate);
        }

        private static float ChordSample(float[] chord, float time)
        {
            float value = 0f;
            for (int i = 0; i < chord.Length; i++)
            {
                float detune = 1f + (i - 1.5f) * 0.0009f;
                value += Mathf.Sin(2f * Mathf.PI * chord[i] * detune * time) / (i + 1.6f);
            }
            return value;
        }

        private static AudioClip BuildClip(string name, float[] samples, int sampleRate)
        {
            float peak = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                peak = Mathf.Max(peak, Mathf.Abs(samples[i]));
            }
            if (peak > 0.9f)
            {
                float scale = 0.9f / peak;
                for (int i = 0; i < samples.Length; i++) samples[i] *= scale;
            }

            AudioClip clip = AudioClip.Create(name, samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
