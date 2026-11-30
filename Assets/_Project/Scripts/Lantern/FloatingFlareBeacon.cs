using System.Collections.Generic;
using PulauKabut.Core;
using UnityEngine;

namespace PulauKabut.Lantern
{
    /// <summary>
    /// Pelampung cahaya yang dilepas pemain dengan tombol [2] (Suar Apung).
    /// Mengapung lembut di air rawa atau duduk di tanah, menyingkap objek FogRevealable di sekitarnya,
    /// dan dapat diambil kembali dengan menekan [E].
    /// </summary>
    public class FloatingFlareBeacon : MonoBehaviour, IInteractable
    {
        private static readonly List<FloatingFlareBeacon> _activeBeacons = new List<FloatingFlareBeacon>(8);
        public static IReadOnlyList<FloatingFlareBeacon> ActiveBeacons => _activeBeacons;

        [SerializeField] private float revealRadius = 11.5f;
        [SerializeField] private float lightRange = 12f;
        [SerializeField] private float lightIntensity = 3.2f;
        [SerializeField] private float bobAmplitude = 0.08f;
        [SerializeField] private float bobFrequency = 2.1f;

        private bool _isFloating;
        private float _baseY;
        private float _phase;
        private Light _pointLight;

        public float RevealRadius => revealRadius;
        public string PromptText => "Ambil Suar Apung";
        public bool CanInteract => true;

        private void OnEnable()
        {
            if (!_activeBeacons.Contains(this))
            {
                _activeBeacons.Add(this);
            }
        }

        private void OnDisable()
        {
            _activeBeacons.Remove(this);
        }

        private void Update()
        {
            if (!_isFloating) return;
            _phase += Time.deltaTime * bobFrequency;
            Vector3 p = transform.position;
            p.y = _baseY + Mathf.Sin(_phase) * bobAmplitude;
            transform.position = p;
        }

        public void Interact(GameObject interactor)
        {
            if (PlayerEquipmentManager.Instance != null)
            {
                PlayerEquipmentManager.Instance.ReclaimFlare(this);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        /// <summary>Membuat instance Suar Apung prosedural ringan (tanpa prefab wajib, 0 shadow light).</summary>
        public static FloatingFlareBeacon SpawnAt(Vector3 position, bool floatingOnWater, float waterSurfaceY)
        {
            GameObject root = new GameObject("SuarApung_Deployed");
            root.transform.position = position;

            // Collider trigger interaksi agar pemain bisa mengambil kembali dengan [E]
            SphereCollider col = root.AddComponent<SphereCollider>();
            col.radius = 0.65f;
            col.isTrigger = true;

            // Pelampung kayu bawah
            GameObject buoyBase = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            buoyBase.name = "Buoy_WoodRing";
            buoyBase.transform.SetParent(root.transform, false);
            buoyBase.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            buoyBase.transform.localScale = new Vector3(0.52f, 0.10f, 0.52f);
            Destroy(buoyBase.GetComponent<Collider>());
            Renderer baseRend = buoyBase.GetComponent<Renderer>();
            if (baseRend != null)
            {
                Material woodMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                woodMat.color = new Color(0.36f, 0.24f, 0.14f, 1f);
                baseRend.sharedMaterial = woodMat;
            }

            // Inti kaca menyala
            GameObject lanternCore = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lanternCore.name = "Buoy_GlowCore";
            lanternCore.transform.SetParent(root.transform, false);
            lanternCore.transform.localPosition = new Vector3(0f, 0.34f, 0f);
            lanternCore.transform.localScale = new Vector3(0.28f, 0.36f, 0.28f);
            Destroy(lanternCore.GetComponent<Collider>());
            Renderer coreRend = lanternCore.GetComponent<Renderer>();
            if (coreRend != null)
            {
                Material glowMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                Color warmMint = new Color(1.0f, 0.84f, 0.38f, 1f);
                glowMat.color = warmMint;
                glowMat.EnableKeyword("_EMISSION");
                glowMat.SetColor("_EmissionColor", warmMint * 2.4f);
                coreRend.sharedMaterial = glowMat;
            }

            // Tutup kecil di atas lentera
            GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cap.name = "Buoy_Cap";
            cap.transform.SetParent(root.transform, false);
            cap.transform.localPosition = new Vector3(0f, 0.54f, 0f);
            cap.transform.localScale = new Vector3(0.32f, 0.05f, 0.32f);
            Destroy(cap.GetComponent<Collider>());
            Renderer capRend = cap.GetComponent<Renderer>();
            if (capRend != null)
            {
                Material capMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                capMat.color = new Color(0.18f, 0.24f, 0.24f, 1f);
                capRend.sharedMaterial = capMat;
            }

            FloatingFlareBeacon beacon = root.AddComponent<FloatingFlareBeacon>();
            beacon._isFloating = floatingOnWater;
            beacon._baseY = floatingOnWater ? waterSurfaceY + 0.02f : position.y;
            beacon._phase = Random.Range(0f, Mathf.PI * 2f);

            GameObject lightObj = new GameObject("SuarApung_Light");
            lightObj.transform.SetParent(root.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            Light light = lightObj.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1.0f, 0.82f, 0.42f, 1f);
            light.range = beacon.lightRange;
            light.intensity = beacon.lightIntensity;
            light.shadows = LightShadows.None;
            beacon._pointLight = light;

            return beacon;
        }
    }
}
