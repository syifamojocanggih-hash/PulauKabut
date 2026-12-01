using PulauKabut.Dialog;
using UnityEngine;

namespace PulauKabut.Core
{
    /// <summary>
    /// Mengubah NPC Ki Penjaga di Pulau Rahasia menjadi roh bercahaya biru-mint transparan,
    /// lalu terbang perlahan ke langit badai dan menghilang setelah Serpihan Ingatan Rahasia diambil.
    /// </summary>
    public class SpiritGuardianAscension : MonoBehaviour
    {
        [SerializeField] private string targetMemoryId = "W1_Memory_SecretIsland";
        [SerializeField] private float ascendDuration = 4.6f;
        [SerializeField] private float ascendHeight = 14.0f;

        private bool _isAscending;
        private float _timer;
        private Vector3 _startPos;
        private Vector3 _startScale;
        private Renderer[] _renderers;
        private Material _spiritMat;
        private Light _spiritLight;

        private void Start()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            _startPos = transform.position;
            _startScale = transform.localScale;

            if (ShardManager.Instance != null)
            {
                // Jika serpihan sudah pernah diambil sebelumnya (dari Save), Ki Penjaga sudah pergi
                if (ShardManager.Instance.HasCollectedMemory(targetMemoryId))
                {
                    gameObject.SetActive(false);
                    return;
                }

                ShardManager.Instance.OnMemoryFragmentCollected += HandleMemoryCollected;
            }
        }

        private void OnDestroy()
        {
            if (ShardManager.Instance != null)
            {
                ShardManager.Instance.OnMemoryFragmentCollected -= HandleMemoryCollected;
            }
            if (_spiritMat != null)
            {
                Destroy(_spiritMat);
            }
        }

        private void HandleMemoryCollected(int count, int total, string id)
        {
            if (_isAscending) return;
            if (!string.Equals(id, targetMemoryId, System.StringComparison.OrdinalIgnoreCase)) return;

            BeginAscension();
        }

        public void BeginAscension()
        {
            if (_isAscending) return;
            _isAscending = true;
            _timer = 0f;
            _startPos = transform.position;
            _startScale = transform.localScale;

            // Matikan interaksi & collider saat berubah menjadi roh
            NpcInteractable npc = GetComponent<NpcInteractable>();
            if (npc != null) npc.enabled = false;
            Collider[] cols = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) cols[i].enabled = false;

            // Buat material roh bercahaya biru-mint etereal transparan
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _spiritMat = new Material(shader);
            Color spiritCol = new Color(0.52f, 0.96f, 0.92f, 0.68f);
            _spiritMat.color = spiritCol;
            if (_spiritMat.HasProperty("_BaseColor")) _spiritMat.SetColor("_BaseColor", spiritCol);
            if (_spiritMat.HasProperty("_Surface")) _spiritMat.SetFloat("_Surface", 1f); // Transparent URP
            _spiritMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _spiritMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _spiritMat.SetInt("_ZWrite", 0);
            _spiritMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _spiritMat.EnableKeyword("_EMISSION");
            _spiritMat.SetColor("_EmissionColor", new Color(0.45f, 0.95f, 0.90f, 1f) * 2.8f);
            _spiritMat.renderQueue = 3000;

            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null) _renderers[i].sharedMaterial = _spiritMat;
            }

            // Tambah cahaya aura roh lembut
            GameObject lightObj = new GameObject("SpiritAuraLight");
            lightObj.transform.SetParent(transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            _spiritLight = lightObj.AddComponent<Light>();
            _spiritLight.type = LightType.Point;
            _spiritLight.color = new Color(0.55f, 0.98f, 0.92f, 1f);
            _spiritLight.range = 10f;
            _spiritLight.intensity = 4.5f;
            _spiritLight.shadows = LightShadows.None;

            GameAudioManager.Instance?.PlayBrazierLit();
            PlayerEquipmentManager.Instance?.ShowToast(
                "Roh Ki Penjaga Terbebas",
                "\"Terima kasih, Nak... akhirnya tugasku menjaga kuil ini selesai.\"",
                4.4f);
        }

        private void Update()
        {
            if (!_isAscending) return;

            _timer += Time.deltaTime;
            float t = Mathf.Clamp01(_timer / Mathf.Max(0.5f, ascendDuration));

            // Terbang naik perlahan melayang ke langit dengan ayunan lembut & putaran tenang
            float easedRise = t * t * (3f - 2f * t);
            float swayX = Mathf.Sin(_timer * 2.2f) * 0.45f * (1f - t * 0.4f);
            float swayZ = Mathf.Cos(_timer * 1.8f) * 0.45f * (1f - t * 0.4f);
            transform.position = _startPos + new Vector3(swayX, easedRise * ascendHeight, swayZ);
            transform.Rotate(0f, 55f * Time.deltaTime, 0f, Space.World);

            // Perlahan memudar & menyusut menjadi berkas cahaya sebelum menghilang
            float fade = 1f - Mathf.SmoothStep(0.45f, 1f, t);
            transform.localScale = _startScale * Mathf.Lerp(1.06f, 0.08f, Mathf.SmoothStep(0.55f, 1f, t));

            if (_spiritMat != null)
            {
                Color c = new Color(0.52f, 0.96f, 0.92f, 0.68f * fade);
                _spiritMat.color = c;
                if (_spiritMat.HasProperty("_BaseColor")) _spiritMat.SetColor("_BaseColor", c);
                _spiritMat.SetColor("_EmissionColor", new Color(0.45f, 0.95f, 0.90f, 1f) * (2.8f * fade));
            }
            if (_spiritLight != null)
            {
                _spiritLight.intensity = 4.5f * fade;
            }

            if (t >= 1f)
            {
                gameObject.SetActive(false);
            }
        }
    }
}
