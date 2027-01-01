using UnityEngine;

namespace Harameya.Cast
{
    /// <summary>
    /// Plays Cast-owned contact Foley (cassette click, cloth rustle, glass wipe, 3 glass knocks,
    /// cuff clink, payroll case slam) with deterministic cue deduplication so seeking never spams audio,
    /// and strict pause handling on FilmLink.Paused.
    /// </summary>
    public class CastFoleyPlayer : MonoBehaviour
    {
        public AudioClip CassetteClick;
        public AudioClip ClothRustle;
        public AudioClip GlassWipe;
        public AudioClip GlassKnock;
        public AudioClip CuffClink;
        public AudioClip CaseSlam;

        private AudioSource _source;
        private float _lastIntroTime = -1f;
        private float _lastFinaleTime = -1f;
        private bool _wasPaused;

        private void Awake()
        {
            _source = gameObject.GetComponent<AudioSource>();
            if (!_source) _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0.0f; // Crisp film-mix contact Foley with dialogue headroom
            _source.volume = 0.65f;
        }

        public void ResetCueTrackers()
        {
            _lastIntroTime = -1f;
            _lastFinaleTime = -1f;
            if (_source) _source.Stop();
        }

        public void SyncPause()
        {
            if (!_source) return;
            if (FilmLink.Paused && !_wasPaused)
            {
                _source.Pause();
                _wasPaused = true;
            }
            else if (!FilmLink.Paused && _wasPaused)
            {
                _source.UnPause();
                _wasPaused = false;
            }
        }

        public void PlayCue(AudioClip clip, float volumeScale = 1f)
        {
            if (!clip || !_source || FilmLink.Paused) return;
            _source.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
        }

        public void UpdateIntroCues(float t)
        {
            SyncPause();
            if (FilmLink.Paused) return;

            // Detect large seek jump -> reset tracker silently without firing skipped cues
            if (_lastIntroTime < 0f || t < _lastIntroTime - 0.1f || t - _lastIntroTime > 1.2f)
            {
                _lastIntroTime = t;
                return;
            }

            TriggerBetween(_lastIntroTime, t, 0.05f, CassetteClick, 0.72f);
            TriggerBetween(_lastIntroTime, t, 6.20f, CuffClink, 0.48f);
            TriggerBetween(_lastIntroTime, t, 12.60f, CassetteClick, 0.75f);
            TriggerBetween(_lastIntroTime, t, 16.50f, ClothRustle, 0.40f);
            TriggerBetween(_lastIntroTime, t, 26.20f, ClothRustle, 0.55f);
            TriggerBetween(_lastIntroTime, t, 36.60f, GlassWipe, 0.65f);
            TriggerBetween(_lastIntroTime, t, 39.00f, GlassKnock, 0.85f);
            TriggerBetween(_lastIntroTime, t, 39.80f, GlassKnock, 0.90f);
            TriggerBetween(_lastIntroTime, t, 40.60f, GlassKnock, 0.95f);
            TriggerBetween(_lastIntroTime, t, 56.80f, ClothRustle, 0.45f);

            _lastIntroTime = t;
        }

        public void UpdateFinaleCues(float t, bool caseTaken)
        {
            SyncPause();
            if (FilmLink.Paused) return;

            if (_lastFinaleTime < 0f || t < _lastFinaleTime - 0.1f || t - _lastFinaleTime > 1.2f)
            {
                _lastFinaleTime = t;
                return;
            }

            if (caseTaken)
                TriggerBetween(_lastFinaleTime, t, 6.10f, CaseSlam, 0.88f);
            else
                TriggerBetween(_lastFinaleTime, t, 6.20f, ClothRustle, 0.42f);

            TriggerBetween(_lastFinaleTime, t, 12.85f, CassetteClick, 0.80f);

            _lastFinaleTime = t;
        }

        private void TriggerBetween(float prevT, float curT, float cueT, AudioClip clip, float vol)
        {
            if (prevT < cueT && curT >= cueT)
            {
                PlayCue(clip, vol);
            }
        }
    }
}

