using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace EchoesOfTheForgotten.Core
{
    /// <summary>
    /// Singleton quản lý toàn bộ âm thanh trong game:
    /// nhạc nền (crossfade), hiệu ứng âm thanh (SFX pooling),
    /// âm thanh môi trường (ambient), và điều chỉnh âm lượng.
    /// Tồn tại xuyên suốt các scene (DontDestroyOnLoad).
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        #region Singleton

        private static AudioManager _instance;

        /// <summary>
        /// Truy cập instance duy nhất của AudioManager.
        /// </summary>
        public static AudioManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<AudioManager>();
                    if (_instance == null)
                    {
                        var go = new GameObject("[AudioManager]");
                        _instance = go.AddComponent<AudioManager>();
                    }
                }
                return _instance;
            }
        }

        #endregion

        #region Serialized Fields

        [Header("=== Cấu hình âm lượng ===")]
        [SerializeField, Range(0f, 1f), Tooltip("Âm lượng tổng")]
        private float _masterVolume = 1f;

        [SerializeField, Range(0f, 1f), Tooltip("Âm lượng nhạc nền")]
        private float _musicVolume = 0.7f;

        [SerializeField, Range(0f, 1f), Tooltip("Âm lượng hiệu ứng")]
        private float _sfxVolume = 1f;

        [SerializeField, Range(0f, 1f), Tooltip("Âm lượng môi trường")]
        private float _ambientVolume = 0.5f;

        [Header("=== Cấu hình nhạc nền ===")]
        [SerializeField, Tooltip("Thời gian crossfade giữa 2 bài nhạc (giây)")]
        private float _musicCrossfadeDuration = 1.5f;

        [Header("=== Cấu hình SFX Pool ===")]
        [SerializeField, Tooltip("Số lượng AudioSource SFX khởi tạo sẵn")]
        private int _sfxPoolInitialSize = 10;

        [SerializeField, Tooltip("Số lượng AudioSource SFX tối đa")]
        private int _sfxPoolMaxSize = 30;

        [Header("=== Audio Mixer (tuỳ chọn) ===")]
        [SerializeField, Tooltip("Audio Mixer nếu sử dụng")]
        private AudioMixer _audioMixer;

        #endregion

        #region Properties

        /// <summary>
        /// Âm lượng tổng (master). Thay đổi sẽ ảnh hưởng tất cả kênh.
        /// </summary>
        public float MasterVolume
        {
            get => _masterVolume;
            set
            {
                _masterVolume = Mathf.Clamp01(value);
                ApplyVolumes();
                PlayerPrefs.SetFloat(PrefKeyMaster, _masterVolume);
            }
        }

        /// <summary>
        /// Âm lượng nhạc nền.
        /// </summary>
        public float MusicVolume
        {
            get => _musicVolume;
            set
            {
                _musicVolume = Mathf.Clamp01(value);
                ApplyVolumes();
                PlayerPrefs.SetFloat(PrefKeyMusic, _musicVolume);
            }
        }

        /// <summary>
        /// Âm lượng hiệu ứng âm thanh.
        /// </summary>
        public float SfxVolume
        {
            get => _sfxVolume;
            set
            {
                _sfxVolume = Mathf.Clamp01(value);
                ApplyVolumes();
                PlayerPrefs.SetFloat(PrefKeySfx, _sfxVolume);
            }
        }

        /// <summary>
        /// Âm lượng âm thanh môi trường.
        /// </summary>
        public float AmbientVolume
        {
            get => _ambientVolume;
            set
            {
                _ambientVolume = Mathf.Clamp01(value);
                ApplyAmbientVolume();
                PlayerPrefs.SetFloat(PrefKeyAmbient, _ambientVolume);
            }
        }

        #endregion

        #region Private Fields

        // PlayerPrefs keys
        private const string PrefKeyMaster = "Audio_MasterVolume";
        private const string PrefKeyMusic = "Audio_MusicVolume";
        private const string PrefKeySfx = "Audio_SfxVolume";
        private const string PrefKeyAmbient = "Audio_AmbientVolume";

        // Nhạc nền - 2 source để crossfade
        private AudioSource _musicSourceA;
        private AudioSource _musicSourceB;
        private bool _isMusicSourceAActive = true;
        private Coroutine _crossfadeCoroutine;

        // Ambient
        private AudioSource _ambientSource;

        // SFX Pool
        private readonly List<AudioSource> _sfxPool = new List<AudioSource>();
        private Transform _sfxPoolParent;

        // Clip đang phát
        private AudioClip _currentMusicClip;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            InitializeAudioSources();
            LoadVolumeSettings();
            ApplyMute(PlayerPrefs.GetInt("Audio_Muted",0)!=0);
            ApplyVolumes();
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        #endregion

        #region Initialization

        /// <summary>
        /// Khởi tạo các AudioSource cho music, ambient, và SFX pool.
        /// </summary>
        private void InitializeAudioSources()
        {
            // --- Music Sources (A & B cho crossfade) ---
            var musicParent = new GameObject("Music").transform;
            musicParent.SetParent(transform);

            _musicSourceA = CreateAudioSource(musicParent, "MusicSource_A", true);
            _musicSourceB = CreateAudioSource(musicParent, "MusicSource_B", true);

            // --- Ambient Source ---
            var ambientParent = new GameObject("Ambient").transform;
            ambientParent.SetParent(transform);
            _ambientSource = CreateAudioSource(ambientParent, "AmbientSource", true);

            // --- SFX Pool ---
            _sfxPoolParent = new GameObject("SFX_Pool").transform;
            _sfxPoolParent.SetParent(transform);

            for (int i = 0; i < _sfxPoolInitialSize; i++)
            {
                CreateSfxSource();
            }
        }

        /// <summary>
        /// Tạo một AudioSource con với cấu hình cơ bản.
        /// </summary>
        private AudioSource CreateAudioSource(Transform parent, string sourceName, bool loop)
        {
            var go = new GameObject(sourceName);
            go.transform.SetParent(parent);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f; // 2D
            return source;
        }

        /// <summary>
        /// Tạo một AudioSource SFX mới trong pool.
        /// </summary>
        private AudioSource CreateSfxSource()
        {
            var source = CreateAudioSource(_sfxPoolParent, $"SFX_{_sfxPool.Count}", false);
            _sfxPool.Add(source);
            return source;
        }

        /// <summary>
        /// Đọc cài đặt âm lượng từ PlayerPrefs.
        /// </summary>
        private void LoadVolumeSettings()
        {
            _masterVolume = PlayerPrefs.GetFloat(PrefKeyMaster, _masterVolume);
            _musicVolume = PlayerPrefs.GetFloat(PrefKeyMusic, _musicVolume);
            _sfxVolume = PlayerPrefs.GetFloat(PrefKeySfx, _sfxVolume);
            _ambientVolume = PlayerPrefs.GetFloat(PrefKeyAmbient, _ambientVolume);
        }

        #endregion

        #region Music

        /// <summary>
        /// Phát nhạc nền mới với crossfade. Nếu clip giống clip đang phát thì bỏ qua.
        /// </summary>
        /// <param name="clip">AudioClip nhạc nền.</param>
        /// <param name="fadeDuration">Thời gian crossfade (tuỳ chọn, mặc định dùng cấu hình).</param>
        public void PlayMusic(AudioClip clip, float fadeDuration = -1f)
        {
            if (clip == null)
            {
                Debug.LogWarning("[AudioManager] PlayMusic: clip null, bỏ qua.");
                return;
            }

            if (_currentMusicClip == clip) return;

            _currentMusicClip = clip;
            float duration = fadeDuration >= 0 ? fadeDuration : _musicCrossfadeDuration;

            if (_crossfadeCoroutine != null)
            {
                StopCoroutine(_crossfadeCoroutine);
            }

            _crossfadeCoroutine = StartCoroutine(CrossfadeMusic(clip, duration));
        }

        /// <summary>
        /// Dừng nhạc nền với fade out.
        /// </summary>
        /// <param name="fadeDuration">Thời gian fade out.</param>
        public void StopMusic(float fadeDuration = -1f)
        {
            float duration = fadeDuration >= 0 ? fadeDuration : _musicCrossfadeDuration;
            _currentMusicClip = null;

            if (_crossfadeCoroutine != null)
            {
                StopCoroutine(_crossfadeCoroutine);
            }

            _crossfadeCoroutine = StartCoroutine(FadeOutActiveMusic(duration));
        }

        /// <summary>
        /// Coroutine crossfade giữa 2 nguồn nhạc.
        /// </summary>
        private IEnumerator CrossfadeMusic(AudioClip newClip, float duration)
        {
            var fadeOut = _isMusicSourceAActive ? _musicSourceA : _musicSourceB;
            var fadeIn = _isMusicSourceAActive ? _musicSourceB : _musicSourceA;

            _isMusicSourceAActive = !_isMusicSourceAActive;

            fadeIn.clip = newClip;
            fadeIn.volume = 0f;
            fadeIn.Play();

            float effectiveVolume = _musicVolume * _masterVolume;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                fadeOut.volume = Mathf.Lerp(effectiveVolume, 0f, t);
                fadeIn.volume = Mathf.Lerp(0f, effectiveVolume, t);

                yield return null;
            }

            fadeOut.Stop();
            fadeOut.clip = null;
            fadeIn.volume = effectiveVolume;

            _crossfadeCoroutine = null;
        }

        /// <summary>
        /// Coroutine fade out nguồn nhạc đang phát.
        /// </summary>
        private IEnumerator FadeOutActiveMusic(float duration)
        {
            var active = _isMusicSourceAActive ? _musicSourceA : _musicSourceB;
            float startVol = active.volume;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                active.volume = Mathf.Lerp(startVol, 0f, t);
                yield return null;
            }

            active.Stop();
            active.clip = null;
            _crossfadeCoroutine = null;
        }

        #endregion

        #region SFX

        /// <summary>
        /// Phát một hiệu ứng âm thanh. Sử dụng pool để tối ưu.
        /// </summary>
        /// <param name="clip">AudioClip SFX cần phát.</param>
        /// <param name="volumeScale">Tỷ lệ âm lượng bổ sung (0-1).</param>
        /// <param name="pitch">Pitch (1 = bình thường).</param>
        public void PlaySFX(AudioClip clip, float volumeScale = 1f, float pitch = 1f)
        {
            if (clip == null) return;

            var source = GetAvailableSfxSource();
            if (source == null)
            {
                Debug.LogWarning("[AudioManager] SFX Pool đã đầy, không thể phát thêm.");
                return;
            }

            source.clip = clip;
            source.volume = _sfxVolume * _masterVolume * volumeScale;
            source.pitch = pitch;
            source.Play();
        }

        /// <summary>
        /// Phát SFX tại vị trí xác định trong không gian 2D (panning).
        /// </summary>
        /// <param name="clip">AudioClip SFX.</param>
        /// <param name="position">Vị trí phát âm thanh.</param>
        /// <param name="volumeScale">Tỷ lệ âm lượng bổ sung.</param>
        public void PlaySFXAtPosition(AudioClip clip, Vector3 position, float volumeScale = 1f)
        {
            if (clip == null) return;

            // Dùng PlayClipAtPoint cho đơn giản khi cần positional audio
            AudioSource.PlayClipAtPoint(clip, position, _sfxVolume * _masterVolume * volumeScale);
        }

        /// <summary>
        /// Phát SFX ngẫu nhiên từ một mảng clip (ví dụ: bước chân, va chạm).
        /// </summary>
        /// <param name="clips">Mảng AudioClip.</param>
        /// <param name="volumeScale">Tỷ lệ âm lượng.</param>
        public void PlayRandomSFX(AudioClip[] clips, float volumeScale = 1f)
        {
            if (clips == null || clips.Length == 0) return;
            var clip = clips[UnityEngine.Random.Range(0, clips.Length)];
            PlaySFX(clip, volumeScale);
        }

        /// <summary>
        /// Lấy một AudioSource rảnh từ pool. Tự mở rộng nếu cần và chưa đạt giới hạn.
        /// </summary>
        private AudioSource GetAvailableSfxSource()
        {
            // Tìm source không đang phát
            foreach (var source in _sfxPool)
            {
                if (!source.isPlaying)
                {
                    return source;
                }
            }

            // Mở rộng pool nếu chưa đạt max
            if (_sfxPool.Count < _sfxPoolMaxSize)
            {
                return CreateSfxSource();
            }

            return null;
        }

        /// <summary>
        /// Dừng tất cả SFX đang phát.
        /// </summary>
        public void StopAllSFX()
        {
            foreach (var source in _sfxPool)
            {
                if (source.isPlaying)
                {
                    source.Stop();
                }
            }
        }

        #endregion

        #region Ambient

        /// <summary>
        /// Phát âm thanh môi trường (loop).
        /// </summary>
        /// <param name="clip">AudioClip ambient.</param>
        /// <param name="fadeDuration">Thời gian fade in.</param>
        public void PlayAmbient(AudioClip clip, float fadeDuration = 1f)
        {
            if (clip == null) return;

            if (_ambientSource.clip == clip && _ambientSource.isPlaying) return;

            StartCoroutine(TransitionAmbient(clip, fadeDuration));
        }

        /// <summary>
        /// Dừng âm thanh môi trường với fade out.
        /// </summary>
        /// <param name="fadeDuration">Thời gian fade out.</param>
        public void StopAmbient(float fadeDuration = 1f)
        {
            StartCoroutine(FadeOutAmbient(fadeDuration));
        }

        /// <summary>
        /// Coroutine chuyển đổi ambient: fade out cũ → đổi clip → fade in mới.
        /// </summary>
        private IEnumerator TransitionAmbient(AudioClip newClip, float duration)
        {
            // Fade out nếu đang phát
            if (_ambientSource.isPlaying)
            {
                yield return StartCoroutine(FadeOutAmbient(duration * 0.5f));
            }

            _ambientSource.clip = newClip;
            _ambientSource.volume = 0f;
            _ambientSource.Play();

            float targetVolume = _ambientVolume * _masterVolume;
            float elapsed = 0f;
            float fadeInDuration = duration * 0.5f;

            while (elapsed < fadeInDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / fadeInDuration);
                _ambientSource.volume = Mathf.Lerp(0f, targetVolume, t);
                yield return null;
            }

            _ambientSource.volume = targetVolume;
        }

        /// <summary>
        /// Coroutine fade out ambient sound.
        /// </summary>
        private IEnumerator FadeOutAmbient(float duration)
        {
            float startVol = _ambientSource.volume;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                _ambientSource.volume = Mathf.Lerp(startVol, 0f, t);
                yield return null;
            }

            _ambientSource.Stop();
            _ambientSource.volume = 0f;
        }

        #endregion

        #region Volume Control

        /// <summary>
        /// Áp dụng âm lượng hiện tại cho tất cả các nguồn âm thanh.
        /// </summary>
        private void ApplyVolumes()
        {
            float effectiveMusic = _musicVolume * _masterVolume;

            // Cập nhật nguồn nhạc đang phát
            var activeMusic = _isMusicSourceAActive ? _musicSourceA : _musicSourceB;
            if (activeMusic != null && activeMusic.isPlaying)
            {
                activeMusic.volume = effectiveMusic;
            }

            ApplyAmbientVolume();

            // Cập nhật AudioMixer nếu có
            if (_audioMixer != null)
            {
                // Chuyển đổi linear → dB (-80 đến 0)
                float masterDb = _masterVolume > 0.0001f
                    ? Mathf.Log10(_masterVolume) * 20f
                    : -80f;
                float musicDb = _musicVolume > 0.0001f
                    ? Mathf.Log10(_musicVolume) * 20f
                    : -80f;
                float sfxDb = _sfxVolume > 0.0001f
                    ? Mathf.Log10(_sfxVolume) * 20f
                    : -80f;

                _audioMixer.SetFloat("MasterVolume", masterDb);
                _audioMixer.SetFloat("MusicVolume", musicDb);
                _audioMixer.SetFloat("SFXVolume", sfxDb);
            }
        }

        /// <summary>
        /// Áp dụng âm lượng cho nguồn ambient.
        /// </summary>
        private void ApplyAmbientVolume()
        {
            if (_ambientSource != null && _ambientSource.isPlaying)
            {
                _ambientSource.volume = _ambientVolume * _masterVolume;
            }
        }

        /// <summary>
        /// Tắt/bật toàn bộ âm thanh.
        /// </summary>
        /// <param name="muted">True để tắt tiếng.</param>
        public bool Muted { get; private set; }

        public void SetMute(bool muted)
        {
            ApplyMute(muted);
            PlayerPrefs.SetInt("Audio_Muted",muted?1:0);
            PlayerPrefs.Save();
        }

        private void ApplyMute(bool muted)
        {
            Muted=muted;
            AudioListener.volume = muted ? 0f : 1f;
        }

        #endregion
    }
}
