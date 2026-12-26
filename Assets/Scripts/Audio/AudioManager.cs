using System.Collections.Generic;
using UnityEngine;
using RoyalSheru.Save;

namespace RoyalSheru.Audio
{
    /// <summary>Loads the original WAV assets and supplies a procedural fallback for stripped builds.</summary>
    public class AudioManager : MonoBehaviour
    {
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private AudioSource musicSource;
        private AudioSource rainSource;
        private SaveSystem save;

        private void Awake()
        {
            save = GetComponent<SaveSystem>();
            LoadClip("Engine");
            LoadClip("Horn");
            LoadClip("Siren");
            LoadClip("Footstep");
            LoadClip("Lion");
            LoadClip("UI");
            LoadClip("Helicopter");
            LoadClip("Rain");
            LoadClip("RoyalTheme");
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.volume = save != null ? save.Data.musicVolume * 0.55f : 0.35f;
            musicSource.clip = GetClip("RoyalTheme");
            rainSource = gameObject.AddComponent<AudioSource>();
            rainSource.loop = true;
            rainSource.clip = GetClip("Rain");
            rainSource.volume = 0.35f;
        }

        private void LoadClip(string name)
        {
            AudioClip clip = Resources.Load<AudioClip>("Audio/" + name);
            if (clip == null) clip = MakeFallback(name);
            clips[name] = clip;
        }

        private AudioClip GetClip(string name)
        {
            if (!clips.ContainsKey(name)) LoadClip(name);
            return clips[name];
        }

        private AudioClip MakeFallback(string name)
        {
            const int rate = 22050;
            int length = name == "RoyalTheme" ? rate * 4 : rate;
            float[] data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / rate;
                float frequency = name == "Horn" ? 360f : name == "Siren" ? 700f : name == "Engine" ? 85f : 440f;
                data[i] = 0.12f * Mathf.Sin(t * frequency * Mathf.PI * 2f) * Mathf.Exp(-t * (name == "UI" ? 18f : 0.3f));
            }
            AudioClip clip = AudioClip.Create(name + "Fallback", length, 1, rate, false);
            if (clip != null) clip.SetData(data, 0);
            return clip;
        }

        public void PlayMusic()
        {
            if (musicSource != null && musicSource.clip != null && !musicSource.isPlaying) musicSource.Play();
        }

        public void StopMusic()
        {
            if (musicSource != null) musicSource.Stop();
        }

        public void SetRain(bool enabled)
        {
            if (rainSource == null) return;
            rainSource.volume = 0.35f;
            if (enabled && !rainSource.isPlaying) rainSource.Play();
            if (!enabled) rainSource.Stop();
        }

        public void SetVolumes(float music, float effects)
        {
            if (musicSource != null) musicSource.volume = Mathf.Clamp01(music) * 0.55f;
            if (rainSource != null) rainSource.volume = Mathf.Clamp01(effects) * 0.35f;
        }

        public void PlayUI()
        {
            PlayOneShot("UI", 0.45f);
        }

        public void PlayFootstep()
        {
            PlayOneShot("Footstep", 0.35f);
        }

        public void PlayLion()
        {
            PlayOneShot("Lion", 0.65f);
        }

        public void PlayHorn(Vector3 position)
        {
            PlayOneShot("Horn", 0.65f, position);
        }

        public void PlaySiren(Vector3 position)
        {
            PlayOneShot("Siren", 0.45f, position);
        }

        public AudioSource AttachLoop(string clipName, Vector3 position, float volume = 0.5f)
        {
            GameObject holder = new GameObject(clipName + "Audio");
            holder.transform.position = position;
            AudioSource source = holder.AddComponent<AudioSource>();
            source.clip = GetClip(clipName);
            source.loop = true;
            source.volume = volume;
            source.spatialBlend = 1f;
            source.Play();
            return source;
        }

        public void PlayOneShot(string clipName, float volume = 0.5f, Vector3? position = null)
        {
            AudioClip clip = GetClip(clipName);
            if (clip == null) return;
            GameObject holder = new GameObject(clipName + "OneShot");
            if (position.HasValue) holder.transform.position = position.Value;
            AudioSource source = holder.AddComponent<AudioSource>();
            source.clip = clip;
            source.volume = Mathf.Clamp01(volume) * (save != null ? save.Data.sfxVolume : 1f);
            source.spatialBlend = position.HasValue ? 1f : 0f;
            source.Play();
            Object.Destroy(holder, clip.length + 0.25f);
        }
    }
}
