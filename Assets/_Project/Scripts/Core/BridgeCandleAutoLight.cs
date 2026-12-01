using PulauKabut.Player;
using UnityEngine;

namespace PulauKabut.Core
{
    /// <summary>
    /// Lilin di sepanjang Jembatan Kayu Tua Berlumut:
    /// awalnya padam, lalu otomatis menyala hangat & berkedip lembut begitu pemain berjalan melewatinya.
    /// </summary>
    public class BridgeCandleAutoLight : MonoBehaviour
    {
        [Header("Referensi Visual")]
        [SerializeField] private GameObject flameVisual;
        [SerializeField] private Light candleLight;

        [Header("Pengaturan Nyala Otomatis")]
        [SerializeField] private float triggerDistance = 3.4f;
        [SerializeField] private float baseIntensity = 2.6f;

        private bool _isLit;
        private float _flickerSeed;
        private Vector3 _baseFlameScale = Vector3.one;
        private static Transform _cachedPlayer;

        public bool IsLit => _isLit;

        private void Awake()
        {
            _flickerSeed = Random.Range(0f, 100f);
            if (flameVisual != null)
            {
                _baseFlameScale = flameVisual.transform.localScale;
                flameVisual.SetActive(false);
            }
            if (candleLight != null)
            {
                candleLight.enabled = false;
                candleLight.shadows = LightShadows.None;
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;

            if (!_isLit)
            {
                if (_cachedPlayer == null)
                {
                    PlayerController pc = FindAnyObjectByType<PlayerController>();
                    if (pc != null) _cachedPlayer = pc.transform;
                    else return;
                }

                Vector3 diff = _cachedPlayer.position - transform.position;
                diff.y *= 0.5f;
                if (diff.sqrMagnitude <= triggerDistance * triggerDistance)
                {
                    Ignite();
                }
                return;
            }

            // Efek kedip api lilin hangat yang lembut
            float pulse = 0.88f + 0.12f * Mathf.Sin(Time.time * 9.5f + _flickerSeed)
                        + 0.06f * Mathf.Sin(Time.time * 17.3f + _flickerSeed * 1.7f);

            if (candleLight != null)
            {
                candleLight.intensity = baseIntensity * pulse;
            }
            if (flameVisual != null)
            {
                flameVisual.transform.localScale = new Vector3(
                    _baseFlameScale.x * (0.94f + 0.08f * pulse),
                    _baseFlameScale.y * pulse,
                    _baseFlameScale.z * (0.94f + 0.08f * pulse));
            }
        }

        private void Ignite()
        {
            _isLit = true;
            if (flameVisual != null) flameVisual.SetActive(true);
            if (candleLight != null)
            {
                candleLight.enabled = true;
                candleLight.intensity = baseIntensity;
            }
        }
    }
}
