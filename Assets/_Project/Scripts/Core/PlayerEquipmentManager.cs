using System;
using System.Collections.Generic;
using PulauKabut.Lantern;
using PulauKabut.Player;
using PulauKabut.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PulauKabut.Core
{
    /// <summary>
    /// Mengelola perlengkapan eksplorasi pemain yang dibuka lewat Side Quest:
    /// - [1] Boot Rawa: menembus Lumpur Bakau tanpa terhambat & memperlambat batu rapuh runtuh.
    /// - [2] Suar Apung: menjatuhkan pelampung cahaya (maks. 3 aktif) untuk menyingkap kabut & menandai jalur.
    /// </summary>
    public class PlayerEquipmentManager : MonoBehaviour
    {
        public static PlayerEquipmentManager Instance { get; private set; }

        [Header("Pengaturan Suar Apung")]
        [Tooltip("Jumlah maksimal Suar Apung yang bisa aktif bersamaan di dunia.")]
        [Range(1, 5)]
        [SerializeField] private int maxActiveFlares = 3;

        [Tooltip("Jarak pelepasan Suar Apung di depan pemain (meter).")]
        [SerializeField] private float flareDeployDistance = 1.85f;

        [Tooltip("Ketinggian permukaan air rawa agar Suar Apung mengapung rapi.")]
        [SerializeField] private float swampWaterSurfaceY = 1.35f;

        /// <summary>True jika pemain sudah membuka Boot Rawa dari Side Quest Barat.</summary>
        public bool HasBootRawa { get; private set; }

        /// <summary>True jika Boot Rawa sedang dipakai (aktif).</summary>
        public bool IsBootRawaActive => HasBootRawa && _bootRawaEquipped;

        /// <summary>True jika pemain sudah membuka Suar Apung dari Side Quest Timur.</summary>
        public bool HasSuarApung { get; private set; }

        /// <summary>Jumlah Suar Apung yang sedang terpasang di dunia.</summary>
        public int ActiveFlareCount => _deployedFlares.Count;

        /// <summary>Sisa Suar Apung yang masih tersimpan di tas pemain.</summary>
        public int AvailableFlareCount => Mathf.Max(0, maxActiveFlares - _deployedFlares.Count);

        public event Action OnEquipmentChanged;

        private readonly List<FloatingFlareBeacon> _deployedFlares = new List<FloatingFlareBeacon>(4);
        private bool _bootRawaEquipped;
        private PlayerController _player;

        private string _toastTitle;
        private string _toastSubtitle;
        private float _toastTimer;
        private float _mudHintCooldown;

        private GUIStyle _slotTitleStyle;
        private GUIStyle _slotSubStyle;
        private GUIStyle _keycapStyle;
        private GUIStyle _toastTitleStyle;
        private GUIStyle _toastSubStyle;
        private GUIStyle _mudWarnStyle;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            _player = FindAnyObjectByType<PlayerController>();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;

            float dt = Time.deltaTime;
            if (_toastTimer > 0f)
            {
                _toastTimer = Mathf.Max(0f, _toastTimer - dt);
            }
            if (_mudHintCooldown > 0f)
            {
                _mudHintCooldown = Mathf.Max(0f, _mudHintCooldown - dt);
            }

            if (_player == null)
            {
                _player = FindAnyObjectByType<PlayerController>();
            }

            // Bersihkan referensi Suar Apung yang sudah diambil kembali atau hancur
            for (int i = _deployedFlares.Count - 1; i >= 0; i--)
            {
                if (_deployedFlares[i] == null)
                {
                    _deployedFlares.RemoveAt(i);
                }
            }

            // Jangan baca tombol slot saat dialog terbuka atau input dikunci
            if (_player != null && _player.InputLocked) return;

            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (HasBootRawa && kb.digit1Key.wasPressedThisFrame)
            {
                ToggleBootRawa();
            }

            if (HasSuarApung && kb.digit2Key.wasPressedThisFrame)
            {
                DeploySuarApung();
            }
        }

        /// <summary>Membuka Boot Rawa sebagai hadiah Side Quest dan langsung memakainya.</summary>
        public void UnlockBootRawa(bool showNotification = true)
        {
            if (HasBootRawa) return;
            HasBootRawa = true;
            _bootRawaEquipped = true;
            OnEquipmentChanged?.Invoke();

            if (showNotification)
            {
                ShowToast("ITEM BARU: BOOT RAWA", "Tekan [1] pasang/lepas. Bebas melintas Lumpur Bakau & pijakan lebih stabil.");
            }

            SaveLoadBridge.Instance?.SaveNow();
        }

        /// <summary>Membuka Suar Apung sebagai hadiah Side Quest.</summary>
        public void UnlockSuarApung(bool showNotification = true)
        {
            if (HasSuarApung) return;
            HasSuarApung = true;
            OnEquipmentChanged?.Invoke();

            if (showNotification)
            {
                ShowToast("ITEM BARU: SUAR APUNG", "Tekan [2] jatuhkan pelampung cahaya (maks. 3) untuk menandai jalur & menyingkap kabut.");
            }

            SaveLoadBridge.Instance?.SaveNow();
        }

        /// <summary>Memulihkan status kepemilikan item dari SaveSystem tanpa memicu popup.</summary>
        public void RestoreFromSave(bool hasBootRawa, bool hasSuarApung)
        {
            HasBootRawa = hasBootRawa;
            _bootRawaEquipped = hasBootRawa;
            HasSuarApung = hasSuarApung;
            OnEquipmentChanged?.Invoke();
        }

        public void ToggleBootRawa()
        {
            if (!HasBootRawa) return;
            _bootRawaEquipped = !_bootRawaEquipped;
            OnEquipmentChanged?.Invoke();
            ShowToast(
                _bootRawaEquipped ? "Boot Rawa Dipakai" : "Boot Rawa Dilepas",
                _bootRawaEquipped ? "Langkah mantap di lumpur bakau." : "Kembali memakai alas kaki biasa.",
                1.8f);
        }

        public void DeploySuarApung()
        {
            if (!HasSuarApung || _player == null) return;

            // Jika sudah mencapai batas maks. 3 suar aktif, daur ulang suar paling lama
            if (_deployedFlares.Count >= maxActiveFlares)
            {
                FloatingFlareBeacon oldest = _deployedFlares[0];
                _deployedFlares.RemoveAt(0);
                if (oldest != null)
                {
                    Destroy(oldest.gameObject);
                }
            }

            Vector3 forward = _player.transform.forward;
            Transform visuals = _player.transform.Find("Visuals");
            if (visuals != null)
            {
                forward = visuals.forward;
            }
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();

            Vector3 spawnPos = _player.transform.position + forward * flareDeployDistance + Vector3.up * 0.6f;

            // Tempelkan ke permukaan tanah atau permukaan air rawa (mana yang lebih tinggi)
            float targetY = swampWaterSurfaceY;
            if (Physics.Raycast(spawnPos + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 12f, ~0, QueryTriggerInteraction.Ignore))
            {
                targetY = Mathf.Max(hit.point.y + 0.12f, swampWaterSurfaceY);
            }
            spawnPos.y = targetY;

            FloatingFlareBeacon beacon = FloatingFlareBeacon.SpawnAt(spawnPos, targetY <= swampWaterSurfaceY + 0.08f, swampWaterSurfaceY);
            _deployedFlares.Add(beacon);
            OnEquipmentChanged?.Invoke();
        }

        public void ReclaimFlare(FloatingFlareBeacon beacon)
        {
            if (beacon == null) return;
            _deployedFlares.Remove(beacon);
            Destroy(beacon.gameObject);
            OnEquipmentChanged?.Invoke();
        }

        public void ShowToast(string title, string subtitle, float duration = 4.2f)
        {
            _toastTitle = title;
            _toastSubtitle = subtitle;
            _toastTimer = duration;
        }

        private void EnsureStyles()
        {
            if (_slotTitleStyle != null) return;

            _slotTitleStyle = new GUIStyle(GUI.skin.label)
            {
                font = StylizedUITheme.HeadingFont,
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            _slotTitleStyle.normal.textColor = StylizedUITheme.CreamText;

            _slotSubStyle = new GUIStyle(GUI.skin.label)
            {
                font = StylizedUITheme.BodyFont,
                fontSize = 11,
                alignment = TextAnchor.MiddleLeft
            };
            _slotSubStyle.normal.textColor = StylizedUITheme.SeafoamText;

            _keycapStyle = new GUIStyle(GUI.skin.label)
            {
                font = StylizedUITheme.HeadingFont,
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _keycapStyle.normal.textColor = StylizedUITheme.KeycapDarkText;

            _toastTitleStyle = new GUIStyle(GUI.skin.label)
            {
                font = StylizedUITheme.HeadingFont,
                fontSize = 17,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _toastTitleStyle.normal.textColor = StylizedUITheme.GoldAccent;

            _toastSubStyle = new GUIStyle(GUI.skin.label)
            {
                font = StylizedUITheme.BodyFont,
                fontSize = 13,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            _toastSubStyle.normal.textColor = StylizedUITheme.CreamText;

            _mudWarnStyle = new GUIStyle(GUI.skin.label)
            {
                font = StylizedUITheme.BodyFont,
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _mudWarnStyle.normal.textColor = StylizedUITheme.GoldAccent;
        }

        private void OnGUI()
        {
            if (Time.timeScale <= 0f) return;
            EnsureStyles();

            // 1. Peringatan halus saat pemain terjebak di Lumpur Bakau tanpa Boot Rawa aktif
            if (_player != null && _player.IsInSwampMud && !IsBootRawaActive)
            {
                float w = 390f;
                float h = 34f;
                Rect warnRect = new Rect((Screen.width - w) * 0.5f, Screen.height - 138f, w, h);
                GUI.DrawTexture(warnRect, StylizedUITheme.GoldPanelTex);
                string msg = HasBootRawa
                    ? "Lumpur Bakau pekat! Tekan [1] untuk memakai Boot Rawa."
                    : "Lumpur Bakau terlalu pekat — cari Boot Rawa di Rawa Barat!";
                GUI.Label(warnRect, msg, _mudWarnStyle);
            }

            // 1b. Bar Stamina / Batas 10 Detik Berenang di Rawa (muncul saat berenang)
            if (_player != null && _player.IsSwimming)
            {
                float stamina = _player.SwimStaminaNormalized;
                float secs = _player.SwimSecondsRemaining;
                float w = 300f;
                float h = 44f;
                Rect swimRect = new Rect((Screen.width - w) * 0.5f, Screen.height - 188f, w, h);
                GUI.DrawTexture(swimRect, StylizedUITheme.MintPanelTex);

                Color prevCol = GUI.color;
                Rect barBg = new Rect(swimRect.x + 14f, swimRect.y + 26f, w - 28f, 10f);
                GUI.color = new Color(0.05f, 0.12f, 0.14f, 0.9f);
                GUI.DrawTexture(barBg, StylizedUITheme.SolidTex);

                GUI.color = stamina > 0.35f
                    ? StylizedUITheme.MintAccent
                    : Color.Lerp(new Color(1f, 0.25f, 0.20f, 1f), StylizedUITheme.GoldAccent, stamina / 0.35f);
                GUI.DrawTexture(new Rect(barBg.x, barBg.y, barBg.width * stamina, barBg.height), StylizedUITheme.SolidTex);
                GUI.color = prevCol;

                string swimLabel = secs <= 3.5f
                    ? $"SEGERA NAIK! Napas Rawa: {secs:0.0} dtk"
                    : $"Berenang di Rawa — {secs:0.0} dtk (Spasi untuk naik)";
                GUI.Label(new Rect(swimRect.x + 10f, swimRect.y + 4f, w - 20f, 20f), swimLabel, _mudWarnStyle);
            }

            // 2. Quick-Slot Perlengkapan di kanan bawah (hanya tampil jika minimal 1 item sudah dibuka)
            if (HasBootRawa || HasSuarApung)
            {
                DrawEquipmentSlots();
            }

            // 3. Banner notifikasi item baru / toggle item di atas tengah
            if (_toastTimer > 0f && !string.IsNullOrEmpty(_toastTitle))
            {
                float alpha = Mathf.Clamp01(_toastTimer * 1.4f);
                Color prev = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, alpha);

                float w = 440f;
                float h = 68f;
                Rect banner = new Rect((Screen.width - w) * 0.5f, 88f, w, h);
                GUI.DrawTexture(banner, StylizedUITheme.GoldPanelTex);
                GUI.Label(new Rect(banner.x + 12f, banner.y + 8f, banner.width - 24f, 24f), _toastTitle, _toastTitleStyle);
                GUI.Label(new Rect(banner.x + 14f, banner.y + 32f, banner.width - 28f, 30f), _toastSubtitle, _toastSubStyle);

                GUI.color = prev;
            }
        }

        private void DrawEquipmentSlots()
        {
            float slotW = 166f;
            float slotH = 48f;
            float gap = 10f;
            int count = (HasBootRawa ? 1 : 0) + (HasSuarApung ? 1 : 0);
            float totalW = count * slotW + (count - 1) * gap;
            float startX = (Screen.width - totalW) * 0.5f;
            float y = Screen.height - 76f;

            float x = startX;
            if (HasBootRawa)
            {
                DrawSlot(
                    new Rect(x, y, slotW, slotH),
                    "1",
                    "Boot Rawa",
                    IsBootRawaActive ? "Aktif" : "Tersimpan",
                    IsBootRawaActive);
                x += slotW + gap;
            }

            if (HasSuarApung)
            {
                DrawSlot(
                    new Rect(x, y, slotW, slotH),
                    "2",
                    "Suar Apung",
                    $"Tersedia {AvailableFlareCount}/{maxActiveFlares}",
                    AvailableFlareCount > 0);
            }
        }

        private void DrawSlot(Rect rect, string keyLabel, string title, string status, bool highlighted)
        {
            GUI.DrawTexture(rect, highlighted ? StylizedUITheme.GoldPanelTex : StylizedUITheme.MintPanelTex);

            Rect keyRect = new Rect(rect.x + 10f, rect.y + 11f, 26f, 26f);
            GUI.DrawTexture(keyRect, StylizedUITheme.GoldKeycapTex);
            GUI.Label(keyRect, keyLabel, _keycapStyle);

            GUI.Label(new Rect(rect.x + 44f, rect.y + 6f, rect.width - 52f, 20f), title, _slotTitleStyle);
            _slotSubStyle.normal.textColor = highlighted ? StylizedUITheme.MintAccent : StylizedUITheme.SeafoamText;
            GUI.Label(new Rect(rect.x + 44f, rect.y + 24f, rect.width - 52f, 18f), status, _slotSubStyle);
        }
    }
}
