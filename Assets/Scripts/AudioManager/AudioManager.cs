using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KidGame.Audio
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Sources")]
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Audio Clips")]
        [Tooltip("BGM played during the Splash and Registration screen.")]
        [SerializeField] private AudioClip registrationBgm;
        
        [Tooltip("BGM played in the Main Menu / Level Selection screen.")]
        [SerializeField] private AudioClip mainMenuBgm;

        [Tooltip("A list of gameplay BGM tracks. One will be chosen at random when a level gameplay starts.")]
        [SerializeField] private List<AudioClip> gameplayPlaylist = new List<AudioClip>();

        [Header("SFX Clips")]
        [SerializeField] private AudioClip dialoguePopSfx;
        [SerializeField] private AudioClip countObjectSfx;
        [SerializeField] private AudioClip buttonClickSfx;
        [SerializeField] private AudioClip answerDropSfx;

        [Header("Victory & End Game SFX Clips")]
        [Tooltip("Victory sound played when player earns 1 star.")]
        [SerializeField] private AudioClip victory1StarSfx;
        [Tooltip("Victory sound played when player earns 2 stars.")]
        [SerializeField] private AudioClip victory2StarSfx;
        [Tooltip("Victory sound played when player earns 3 stars.")]
        [SerializeField] private AudioClip victory3StarSfx;

        [Tooltip("SFX played for each star pop/collected on the end panel.")]
        [SerializeField] private AudioClip starEarnedSfx;

        [Tooltip("Confetti pop SFX played when confetti triggers.")]
        [SerializeField] private AudioClip confettiPopSfx;

        [Tooltip("Kid yay / cheer SFX played when confetti pops at 3 stars.")]
        [SerializeField] private AudioClip kidYaySfx;


        [Header("Volume Configuration")]
        [Range(0f, 1f)] [SerializeField] private float registrationVolume = 0.12f;
        [Range(0f, 1f)] [SerializeField] private float mainMenuVolume = 0.25f;
        [Range(0f, 1f)] [SerializeField] private float gameplayVolume = 0.08f; // Reduced from 0.25f to be much softer
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.8f;

        [Header("End Game SFX Volume Balancers")]
        [Range(0f, 1f)] [SerializeField] private float victoryVolume = 0.9f;
        [Range(0f, 1f)] [SerializeField] private float starEarnedVolume = 0.30f;   // Softened so star SFX doesn't overpower victory BGM
        [Range(0f, 1f)] [SerializeField] private float confettiPopVolume = 0.40f;  // Softened pop sound
        [Range(0f, 1f)] [SerializeField] private float kidYayVolume = 0.35f;      // Softened yay sound so victory BGM stays prominent

        [Header("Fade Settings")]
        [SerializeField] private float transitionFadeDuration = 1.0f;

        private Coroutine _fadeCoroutine;
        private AudioClip _lastGameBgmPlayed;



        // Settings Settings (Range 0 - 10)
        public int MusicVolumeSetting { get; private set; }
        public int SfxVolumeSetting { get; private set; }
        public int VibrationSetting { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Load Settings (Range 0-10, Default to 8 for good preset)
            MusicVolumeSetting = PlayerPrefs.GetInt("Setting_MusicVolume", 8);
            SfxVolumeSetting = PlayerPrefs.GetInt("Setting_SfxVolume", 8);
            VibrationSetting = PlayerPrefs.GetInt("Setting_Vibration", 5); // Default vibration in middle

            if (bgmSource == null)
            {
                bgmSource = GetComponent<AudioSource>();
                if (bgmSource == null)
                {
                    bgmSource = gameObject.AddComponent<AudioSource>();
                }
            }

            if (sfxSource == null)
            {
                var sources = GetComponents<AudioSource>();
                if (sources.Length > 1)
                {
                    sfxSource = sources[1];
                }
                else
                {
                    sfxSource = gameObject.AddComponent<AudioSource>();
                }
            }

            bgmSource.loop = true;
            bgmSource.playOnAwake = false;
            
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;

            // Apply initial BGM volume if a clip is already playing or pre-set
            UpdateActiveBgmVolume();
        }

        private void OnEnable()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (scene.name == "Level")
            {
                // In Level scene, ensure Menu BGM is playing
                if (PlayerPrefs.GetInt("HasCompletedProfile", 0) == 1)
                {
                    PlayMainMenuBgm();
                }
            }
            // For "Main" scene, MenuScreenManager controls playing BGM precisely when splash curtains finish opening
        }

        // ── Settings API ──────────────────────────────────────────────────────────

        public void SetMusicVolumeSetting(int val)
        {
            if (_duckCoroutine != null)
            {
                StopCoroutine(_duckCoroutine);
                _duckCoroutine = null;
            }
            MusicVolumeSetting = Mathf.Clamp(val, 0, 10);
            PlayerPrefs.SetInt("Setting_MusicVolume", MusicVolumeSetting);
            PlayerPrefs.Save();
            UpdateActiveBgmVolume();
        }

        public void SetSfxVolumeSetting(int val)
        {
            SfxVolumeSetting = Mathf.Clamp(val, 0, 10);
            PlayerPrefs.SetInt("Setting_SfxVolume", SfxVolumeSetting);
            PlayerPrefs.Save();
        }

        public void SetVibrationSetting(int val)
        {
            VibrationSetting = Mathf.Clamp(val, 0, 10);
            PlayerPrefs.SetInt("Setting_Vibration", VibrationSetting);
            PlayerPrefs.Save();
        }

        private void UpdateActiveBgmVolume()
        {
            if (bgmSource == null) return;
            
            // Scaled BGM volume based on active track preset and global slider Setting
            float currentPresetVolume = GetCurrentBgmPresetVolume();
            bgmSource.volume = currentPresetVolume * (MusicVolumeSetting / 10f);
        }

        private float GetCurrentBgmPresetVolume()
        {
            if (bgmSource.clip == registrationBgm) return registrationVolume;
            if (bgmSource.clip == mainMenuBgm) return mainMenuVolume;
            return gameplayVolume;
        }

        /// <summary>
        /// Triggers device vibration scaled by intensity setting.
        /// </summary>
        public void Vibrate()
        {
            if (VibrationSetting <= 0) return;

            // Only trigger vibration if on mobile platform
#if UNITY_ANDROID || UNITY_IOS
            // Handheld.Vibrate() is a standard Unity call.
            // On some platforms we can customize it or trigger it directly.
            // If the vibration setting is low, we might skip or do normal vibration depending on device capabilities.
            if (Application.isPlaying)
            {
                Handheld.Vibrate();
            }
#else
            Debug.Log($"[AudioManager] Vibrate triggered (Intensity: {VibrationSetting}/10)");
#endif
        }



        /// <summary>
        /// Plays the registration screen BGM at low volume.
        /// </summary>
        public void PlayRegistrationBgm()
        {
            TransitionBgm(registrationBgm, registrationVolume);
        }

        /// <summary>
        /// Transition BGM to main menu volume. If it's a different track, it will crossfade.
        /// </summary>
        public void PlayMainMenuBgm()
        {
            TransitionBgm(mainMenuBgm, mainMenuVolume);
        }

        /// <summary>
        /// Transitions to a random BGM from the gameplay playlist.
        /// </summary>
        public void PlayRandomGameplayBgm()
        {
            if (gameplayPlaylist == null || gameplayPlaylist.Count == 0)
            {
                Debug.LogWarning("[AudioManager] Gameplay playlist is empty. Cannot transition BGM.");
                return;
            }

            AudioClip selectedClip = null;
            if (gameplayPlaylist.Count == 1)
            {
                selectedClip = gameplayPlaylist[0];
            }
            else
            {
                // Select a random track, ensuring it's not the same as the last played one if possible
                List<AudioClip> options = new List<AudioClip>(gameplayPlaylist);
                if (_lastGameBgmPlayed != null && options.Contains(_lastGameBgmPlayed))
                {
                    options.Remove(_lastGameBgmPlayed);
                }
                selectedClip = options[Random.Range(0, options.Count)];
            }

            Debug.Log($"[AudioManager] Transitioning to gameplay BGM: {selectedClip.name} at volume {gameplayVolume}");
            _lastGameBgmPlayed = selectedClip;
            TransitionBgm(selectedClip, gameplayVolume);
        }


        /// <summary>
        /// Handles smooth transition (fade-out/fade-in or volume adjustments) of background music.
        /// </summary>
        public void TransitionBgm(AudioClip newClip, float targetVolume)
        {
            if (_fadeCoroutine != null)
            {
                StopCoroutine(_fadeCoroutine);
            }

            _fadeCoroutine = StartCoroutine(FadeToBgmRoutine(newClip, targetVolume));
        }

        private IEnumerator FadeToBgmRoutine(AudioClip newClip, float targetVolume)
        {
            float musicScalar = MusicVolumeSetting / 10f;
            float finalTargetVolume = targetVolume * musicScalar;

            // If the clip is the same and already playing, just smoothly adjust the volume
            if (bgmSource.clip == newClip && bgmSource.isPlaying)
            {
                float startVol = bgmSource.volume;
                float elapsed = 0f;
                while (elapsed < transitionFadeDuration)
                {
                    elapsed += Time.deltaTime;
                    bgmSource.volume = Mathf.Lerp(startVol, finalTargetVolume, elapsed / transitionFadeDuration);
                    yield return null;
                }
                bgmSource.volume = finalTargetVolume;
                yield break;
            }

            // Fade out current BGM if playing
            if (bgmSource.isPlaying && bgmSource.volume > 0)
            {
                float startVol = bgmSource.volume;
                float elapsed = 0f;
                while (elapsed < transitionFadeDuration)
                {
                    elapsed += Time.deltaTime;
                    bgmSource.volume = Mathf.Lerp(startVol, 0f, elapsed / transitionFadeDuration);
                    yield return null;
                }
            }

            bgmSource.Stop();
            bgmSource.clip = newClip;
            bgmSource.volume = 0f;

            if (newClip != null)
            {
                bgmSource.Play();

                // Fade in new BGM
                float elapsed = 0f;
                while (elapsed < transitionFadeDuration)
                {
                    elapsed += Time.deltaTime;
                    bgmSource.volume = Mathf.Lerp(0f, finalTargetVolume, elapsed / transitionFadeDuration);
                    yield return null;
                }
                bgmSource.volume = finalTargetVolume;
            }
        }

        /// <summary>
        /// Plays the dialogue popup SFX once.
        /// </summary>
        public void PlayDialoguePopSfx()
        {
            if (sfxSource != null && dialoguePopSfx != null)
            {
                float finalVol = sfxVolume * (SfxVolumeSetting / 10f);
                sfxSource.PlayOneShot(dialoguePopSfx, finalVol);
            }
        }

        /// <summary>
        /// Plays the count object tap SFX once.
        /// </summary>
        public void PlayCountObjectSfx()
        {
            if (sfxSource != null && countObjectSfx != null)
            {
                float finalVol = sfxVolume * (SfxVolumeSetting / 10f);
                sfxSource.PlayOneShot(countObjectSfx, finalVol);
            }
        }

        /// <summary>
        /// Plays the generic button click SFX once.
        /// </summary>
        public void PlayButtonClickSfx()
        {
            if (sfxSource != null && buttonClickSfx != null)
            {
                float finalVol = sfxVolume * (SfxVolumeSetting / 10f);
                sfxSource.PlayOneShot(buttonClickSfx, finalVol);
            }
        }

        /// <summary>
        /// Plays the card/object drop success SFX once.
        /// </summary>
        public void PlayAnswerDropSfx()
        {
            if (sfxSource != null && answerDropSfx != null)
            {
                float finalVol = sfxVolume * (SfxVolumeSetting / 10f);
                sfxSource.PlayOneShot(answerDropSfx, finalVol);
            }
        }

        private float _voiceEndTime;

        /// <summary>
        /// Returns true if a number or letter voice audio clip is currently playing.
        /// </summary>
        public bool IsVoicePlaying => Time.time < _voiceEndTime;

        /// <summary>
        /// Returns the remaining duration (in seconds) of the currently playing voice clip.
        /// </summary>
        public float RemainingVoiceTime => Mathf.Max(0f, _voiceEndTime - Time.time);

        /// <summary>
        /// Plays the voice audio clip corresponding to a number string (e.g. "1".."50") or letter string (e.g. "A".."Z").
        /// </summary>
        public void PlayNumberVoice(string numberStr, AudioSource customSource = null)
        {
            if (string.IsNullOrEmpty(numberStr)) return;
            string cleanNum = numberStr.Trim().Trim('\'', '"');

            if (!int.TryParse(cleanNum, out _))
            {
                PlayLetterVoice(cleanNum, customSource);
                return;
            }

            AudioClip voiceClip = Resources.Load<AudioClip>($"Audio/Numbers/{cleanNum}");
            if (voiceClip == null)
            {
                PlayLetterVoice(cleanNum, customSource);
                return;
            }

            _voiceEndTime = Time.time + voiceClip.length;

            float finalVol = sfxVolume * (SfxVolumeSetting / 10f);
            AudioSource src = customSource != null ? customSource : sfxSource;
            if (src != null)
            {
                src.PlayOneShot(voiceClip, finalVol);
            }
        }

        /// <summary>
        /// Plays the voice audio clip corresponding to a letter string (e.g. "A".."Z" or "a".."z").
        /// </summary>
        public void PlayLetterVoice(string letterStr, AudioSource customSource = null)
        {
            if (string.IsNullOrEmpty(letterStr)) return;
            string cleanLetter = letterStr.Trim().Trim('\'', '"');

            AudioClip voiceClip = Resources.Load<AudioClip>($"Audio/A - Z/{cleanLetter.ToLower()}");
            if (voiceClip == null) voiceClip = Resources.Load<AudioClip>($"Audio/A - Z/{cleanLetter.ToUpper()}");
            if (voiceClip == null) voiceClip = Resources.Load<AudioClip>($"Audio/A - Z/{cleanLetter}");

            if (voiceClip == null)
            {
                Debug.LogWarning($"[AudioManager] Voice audio clip for letter '{cleanLetter}' not found at Resources/Audio/A - Z/{cleanLetter}.");
                return;
            }

            _voiceEndTime = Time.time + voiceClip.length;

            float finalVol = sfxVolume * (SfxVolumeSetting / 10f);
            AudioSource src = customSource != null ? customSource : sfxSource;
            if (src != null)
            {
                src.PlayOneShot(voiceClip, finalVol);
            }
        }

        /// <summary>
        /// Pauses/stops background music and any active SFX when the end game panel shows up.
        /// </summary>
        public void PauseAllSounds()
        {
            if (bgmSource != null && bgmSource.isPlaying)
            {
                bgmSource.Pause();
            }
            if (sfxSource != null && sfxSource.isPlaying)
            {
                sfxSource.Stop();
            }
            _voiceEndTime = 0f;
        }

        private Coroutine _duckCoroutine;

        /// <summary>
        /// Plays victory sound based on stars won (1, 2, or 3 stars).
        /// </summary>
        public void PlayVictorySfx(int stars)
        {
            AudioClip clipToPlay = null;
            if (stars == 1) clipToPlay = victory1StarSfx;
            else if (stars == 2) clipToPlay = victory2StarSfx;
            else if (stars >= 3) clipToPlay = victory3StarSfx;

            if (clipToPlay == null)
            {
                clipToPlay = victory3StarSfx != null ? victory3StarSfx : (victory2StarSfx != null ? victory2StarSfx : victory1StarSfx);
            }

            if (sfxSource != null && clipToPlay != null)
            {
                float finalVol = sfxVolume * victoryVolume * (SfxVolumeSetting / 10f);
                sfxSource.PlayOneShot(clipToPlay, finalVol);
            }
        }

        /// <summary>
        /// Plays Victory 1 SFX and ducks the BGM volume to setting level 1 for the duration of the clip,
        /// then smoothly restores it back to initial volume.
        /// </summary>
        public void PlayVictory1Sfx(bool duckBgm = true)
        {
            AudioClip clipToPlay = victory1StarSfx;
            if (clipToPlay == null) clipToPlay = victory2StarSfx != null ? victory2StarSfx : victory3StarSfx;

            if (sfxSource != null && clipToPlay != null)
            {
                float finalVol = sfxVolume * victoryVolume * (SfxVolumeSetting / 10f);
                sfxSource.PlayOneShot(clipToPlay, finalVol);

                if (duckBgm && bgmSource != null && bgmSource.isPlaying)
                {
                    if (_duckCoroutine != null) StopCoroutine(_duckCoroutine);
                    _duckCoroutine = StartCoroutine(DuckBgmForClipRoutine(clipToPlay.length, 1f));
                }
            }
        }

        /// <summary>
        /// Plays the Victory 2 SFX (used for Day Streak VFX / rewards).
        /// </summary>
        public void PlayVictory2Sfx()
        {
            PlayVictorySfx(2);
        }

        private IEnumerator DuckBgmForClipRoutine(float clipDuration, float duckedSettingLevel = 1f)
        {
            float currentPresetVolume = GetCurrentBgmPresetVolume();
            float normalTargetVolume = currentPresetVolume * (MusicVolumeSetting / 10f);
            float duckedTargetVolume = currentPresetVolume * (Mathf.Min(duckedSettingLevel, MusicVolumeSetting) / 10f);

            // If music is completely muted in settings, stay at 0
            if (MusicVolumeSetting <= 0)
            {
                _duckCoroutine = null;
                yield break;
            }

            // Fast fade down to ducked level (0.2s)
            float fadeDownDuration = 0.2f;
            float startVol = bgmSource.volume;
            float elapsed = 0f;
            while (elapsed < fadeDownDuration)
            {
                elapsed += Time.deltaTime;
                bgmSource.volume = Mathf.Lerp(startVol, duckedTargetVolume, elapsed / fadeDownDuration);
                yield return null;
            }
            bgmSource.volume = duckedTargetVolume;

            // Wait for SFX clip to finish playing (leaving room for smooth fade-in at the end)
            float waitTime = Mathf.Max(0f, clipDuration - fadeDownDuration - 0.3f);
            if (waitTime > 0f)
            {
                yield return new WaitForSeconds(waitTime);
            }

            // Smooth fade back up to initial/normal volume (0.4s)
            float fadeUpDuration = 0.4f;
            startVol = bgmSource.volume;
            elapsed = 0f;
            while (elapsed < fadeUpDuration)
            {
                elapsed += Time.deltaTime;
                normalTargetVolume = GetCurrentBgmPresetVolume() * (MusicVolumeSetting / 10f);
                bgmSource.volume = Mathf.Lerp(startVol, normalTargetVolume, elapsed / fadeUpDuration);
                yield return null;
            }
            bgmSource.volume = GetCurrentBgmPresetVolume() * (MusicVolumeSetting / 10f);
            _duckCoroutine = null;
        }

        /// <summary>
        /// Plays the star earned SFX for each star collected on the end game panel.
        /// </summary>
        public void PlayStarEarnedSfx()
        {
            if (sfxSource != null && starEarnedSfx != null)
            {
                float finalVol = sfxVolume * starEarnedVolume * (SfxVolumeSetting / 10f);
                sfxSource.PlayOneShot(starEarnedSfx, finalVol);
            }
        }

        /// <summary>
        /// Plays the confetti pop SFX when confetti triggers.
        /// </summary>
        public void PlayConfettiPopSfx()
        {
            if (sfxSource != null && confettiPopSfx != null)
            {
                float finalVol = sfxVolume * confettiPopVolume * (SfxVolumeSetting / 10f);
                sfxSource.PlayOneShot(confettiPopSfx, finalVol);
            }
        }

        /// <summary>
        /// Plays the kid yay / cheer SFX when 3-star confetti pops.
        /// </summary>
        public void PlayKidYaySfx()
        {
            if (sfxSource != null && kidYaySfx != null)
            {
                float finalVol = sfxVolume * kidYayVolume * (SfxVolumeSetting / 10f);
                sfxSource.PlayOneShot(kidYaySfx, finalVol);
            }
        }
    }
}

