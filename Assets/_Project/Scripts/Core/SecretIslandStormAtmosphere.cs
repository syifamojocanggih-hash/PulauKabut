using PulauKabut.Player;
using UnityEngine;

namespace PulauKabut.Core
{
    /// <summary>
    /// Atmosfer badai mencekam lokal di sekitar Pulau Rahasia:
    /// - Meredupkan pencahayaan & mewarnai kabut menjadi gelap badai saat pemain mendekati pulau
    ///   (Desa Pelita tetap cerah/cozy saat pemain jauh).
    /// - Hujan badai miring ringan (ParticleSystem) + kilatan petir berkala.
    /// </summary>
    public class SecretIslandStormAtmosphere : MonoBehaviour
    {
        [Header("Radius Zona Badai")]
        [SerializeField] private float fullStormRadius = 26f;
        [SerializeField] private float outerFadeRadius = 46f;

        [Header("Warna & Cahaya Badai")]
        [SerializeField] private Color stormFogColor = new Color(0.11f, 0.16f, 0.20f, 1f);
        [SerializeField] private Color stormAmbientColor = new Color(0.14f, 0.19f, 0.24f, 1f);
        [SerializeField] private float stormSunMultiplier = 0.36f;

        [Header("Petir & Hujan")]
        [SerializeField] private ParticleSystem rainParticles;
        [SerializeField] private Light lightningLight;
        [SerializeField] private float minLightningInterval = 5.0f;
        [SerializeField] private float maxLightningInterval = 11.0f;

        private Transform _player;
        private Light _sunLight;
        private float _baseSunIntensity = 1f;
        private Color _baseFogColor;
        private Color _baseAmbientColor;
        private bool _capturedBase;

        private float _stormBlend;
        private float _lightningTimer;
        private float _lightningFlash;
        private int _lightningBurstRemaining;
        private float _burstDelay;

        private void Start()
        {
            PlayerController pc = FindAnyObjectByType<PlayerController>();
            if (pc != null) _player = pc.transform;

            // Cari Directional Light utama di scene
            Light[] lights = FindObjectsByType<Light>();
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional && lights[i] != lightningLight)
                {
                    _sunLight = lights[i];
                    _baseSunIntensity = _sunLight.intensity;
                    break;
                }
            }

            _baseFogColor = RenderSettings.fogColor;
            _baseAmbientColor = RenderSettings.ambientLight;
            _capturedBase = true;
            _lightningTimer = Random.Range(2.5f, 5.5f);

            if (lightningLight != null)
            {
                lightningLight.enabled = false;
            }
            if (rainParticles != null)
            {
                rainParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void OnDisable()
        {
            if (!_capturedBase) return;
            RenderSettings.fogColor = _baseFogColor;
            RenderSettings.ambientLight = _baseAmbientColor;
            if (_sunLight != null) _sunLight.intensity = _baseSunIntensity;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f || !_capturedBase) return;

            if (_player == null)
            {
                PlayerController pc = FindAnyObjectByType<PlayerController>();
                if (pc != null) _player = pc.transform;
                else return;
            }

            Vector3 diff = _player.position - transform.position;
            diff.y = 0f;
            float dist = diff.magnitude;

            float targetBlend = 1f - Mathf.InverseLerp(fullStormRadius, outerFadeRadius, dist);
            _stormBlend = Mathf.MoveTowards(_stormBlend, targetBlend, Time.deltaTime * 0.9f);

            // Aktifkan / hentikan partikel hujan sesuai keberadaan pemain di area Pulau Rahasia
            if (rainParticles != null)
            {
                if (_stormBlend > 0.15f && !rainParticles.isPlaying)
                {
                    rainParticles.Play();
                }
                else if (_stormBlend <= 0.10f && rainParticles.isPlaying)
                {
                    rainParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }

            // Kilatan petir berkala saat pemain berada di dalam zona badai
            UpdateLightning(Time.deltaTime);

            // Terapkan atmosfer badai hanya jika ada pengaruh (_stormBlend > 0)
            if (_stormBlend > 0.001f)
            {
                Color flashTint = new Color(0.75f, 0.88f, 1.0f, 1f);
                Color curFog = Color.Lerp(_baseFogColor, stormFogColor, _stormBlend);
                Color curAmb = Color.Lerp(_baseAmbientColor, stormAmbientColor, _stormBlend);

                if (_lightningFlash > 0.01f)
                {
                    curFog = Color.Lerp(curFog, flashTint, _lightningFlash * 0.55f);
                    curAmb = Color.Lerp(curAmb, flashTint, _lightningFlash * 0.65f);
                }

                RenderSettings.fogColor = curFog;
                RenderSettings.ambientLight = curAmb;

                if (_sunLight != null)
                {
                    float sunTarget = Mathf.Lerp(_baseSunIntensity, _baseSunIntensity * stormSunMultiplier, _stormBlend);
                    _sunLight.intensity = sunTarget + _lightningFlash * 1.4f;
                }
            }
        }

        private void UpdateLightning(float dt)
        {
            if (_stormBlend < 0.25f)
            {
                _lightningFlash = 0f;
                if (lightningLight != null) lightningLight.enabled = false;
                return;
            }

            if (_lightningFlash > 0f)
            {
                _lightningFlash = Mathf.Max(0f, _lightningFlash - dt * 6.5f);
                if (lightningLight != null)
                {
                    lightningLight.enabled = _lightningFlash > 0.02f;
                    lightningLight.intensity = _lightningFlash * 7.5f;
                }
            }

            if (_lightningBurstRemaining > 0)
            {
                _burstDelay -= dt;
                if (_burstDelay <= 0f)
                {
                    _lightningFlash = 0.85f;
                    _lightningBurstRemaining--;
                    _burstDelay = 0.16f;
                }
                return;
            }

            _lightningTimer -= dt;
            if (_lightningTimer <= 0f)
            {
                _lightningFlash = 1.0f;
                _lightningBurstRemaining = Random.value > 0.45f ? 1 : 0; // kilat ganda dramatis
                _burstDelay = 0.14f;
                _lightningTimer = Random.Range(minLightningInterval, maxLightningInterval);
            }
        }
    }
}
