using UnityEngine;

namespace Adventurer2D
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        public enum MusicTrack { None, Adventure, Boss, SadRetry, Victory }

        [Header("Music Clips")]
        public AudioClip adventureBgm;
        public AudioClip bossBgm;
        public AudioClip sadRetryBgm;
        public AudioClip victoryJingle;

        [Header("SFX Clips")]
        public AudioClip coinSfx;
        public AudioClip jumpSfx;
        public AudioClip dashSfx;
        public AudioClip shootSfx;
        public AudioClip whooshSfx;
        public AudioClip impactSfx;
        public AudioClip hitSfx;
        public AudioClip hurtSfx;
        public AudioClip checkpointSfx;
        public AudioClip parrySfx;
        public AudioClip buttonSfx;

        private AudioSource _musicSource;
        private AudioSource _sfxSource;

        public float MasterVolume { get; private set; } = 0.8f;
        public float MusicVolume { get; private set; } = 0.7f;
        public float SfxVolume { get; private set; } = 0.9f;

        private MusicTrack _currentTrack = MusicTrack.None;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.loop = true;
            _musicSource.playOnAwake = false;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;

            ApplyVolumes();
        }

        public void SetMasterVolume(float val)
        {
            MasterVolume = Mathf.Clamp01(val);
            ApplyVolumes();
        }

        public void SetMusicVolume(float val)
        {
            MusicVolume = Mathf.Clamp01(val);
            ApplyVolumes();
        }

        public void SetSfxVolume(float val)
        {
            SfxVolume = Mathf.Clamp01(val);
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            if (_musicSource != null) _musicSource.volume = MasterVolume * MusicVolume;
            if (_sfxSource != null) _sfxSource.volume = MasterVolume * SfxVolume;
        }

        public void PlayMusic(MusicTrack track)
        {
            if (_currentTrack == track && _musicSource.isPlaying) return;
            _currentTrack = track;

            AudioClip clip = track switch
            {
                MusicTrack.Adventure => adventureBgm,
                MusicTrack.Boss => bossBgm,
                MusicTrack.SadRetry => sadRetryBgm,
                MusicTrack.Victory => victoryJingle,
                _ => null
            };

            if (clip == null)
            {
                _musicSource.Stop();
                return;
            }

            _musicSource.clip = clip;
            _musicSource.loop = true;
            _musicSource.Play();
        }

        public void PlaySfx(AudioClip clip, float volumeScale = 1f)
        {
            if (clip != null && _sfxSource != null)
            {
                _sfxSource.PlayOneShot(clip, volumeScale);
            }
        }

        public void PlayCoin() => PlaySfx(coinSfx);
        public void PlayJump() => PlaySfx(jumpSfx);
        public void PlayDash() => PlaySfx(dashSfx);
        public void PlayShoot() => PlaySfx(shootSfx, 0.75f);
        public void PlayWhoosh() => PlaySfx(whooshSfx != null ? whooshSfx : shootSfx, 0.65f);
        public void PlayImpact() => PlaySfx(impactSfx != null ? impactSfx : hitSfx, 0.7f);
        public void PlayHit() => PlaySfx(hitSfx);
        public void PlayHurt() => PlaySfx(hurtSfx);
        public void PlayCheckpoint() => PlaySfx(checkpointSfx);
        public void PlayParry() => PlaySfx(parrySfx);
        public void PlayButton() => PlaySfx(buttonSfx);
    }
}
