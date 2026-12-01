using PulauKabut.Core;
using PulauKabut.Dialog;
using PulauKabut.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PulauKabut.Player
{
    /// <summary>
    /// Mendeteksi objek IInteractable terdekat di sekitar pemain (tanpa alokasi GC di Update):
    /// - Tombol [E] untuk bicara dengan NPC & interaksi mekanisme (tuas, tungku, katrol, pelampung).
    /// - Tombol [G] khusus untuk mengambil Pecahan Cahaya / Serpihan Ingatan agar tidak bentrok dengan NPC.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        private const int MaxHits = 16;

        [Header("Deteksi Interaksi")]
        [Tooltip("Jarak jangkau interaksi dari posisi pemain (meter).")]
        [Min(0.5f)]
        [SerializeField] private float interactRadius = 2.8f;

        [Tooltip("Layer objek yang bisa diinteraksikan (jangan sertakan layer Player).")]
        [SerializeField] private LayerMask interactMask = ~0;

        private readonly Collider[] _hitBuffer = new Collider[MaxHits];
        private readonly GUIContent _promptContent = new GUIContent();
        private PlayerInputActions _input;
        private IInteractable _currentTarget;
        private LightShardPickup _currentPickupTarget;
        private GUIStyle _pillStyle;
        private GUIStyle _badgeTextStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _shadowLabelStyle;

        /// <summary>Objek interaktif terdekat [E] yang sedang disorot pemain.</summary>
        public IInteractable CurrentTarget => _currentTarget;

        private void Awake()
        {
            _input = new PlayerInputActions();
        }

        private void OnEnable()
        {
            _input ??= new PlayerInputActions();
            _input.Player.Enable();
        }

        private void OnDisable()
        {
            _input?.Player.Disable();
        }

        private void OnDestroy()
        {
            _input?.Dispose();
        }

        private void Update()
        {
            // Jangan deteksi interaksi baru jika game dijeda atau sedang dalam percakapan dialog
            if (Time.timeScale <= 0f || (DialogManager.Instance != null && DialogManager.Instance.IsOpen))
            {
                _currentTarget = null;
                _currentPickupTarget = null;
                return;
            }

            FindNearestInteractables();

            // [E] untuk NPC & interaksi mekanisme (bukan pickup serpihan)
            if (_currentTarget != null && _currentTarget.CanInteract && _input.Player.Interact.WasPressedThisFrame())
            {
                IInteractable target = _currentTarget;
                target.Interact(gameObject);
                if (!target.CanInteract) _currentTarget = null;
            }

            // [G] khusus untuk mengambil Pecahan Cahaya / Serpihan Ingatan (tidak bentrok dengan bicara NPC!)
            bool pickupPressed = Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame;
            if (_currentPickupTarget != null && _currentPickupTarget.CanInteract && pickupPressed)
            {
                LightShardPickup pickup = _currentPickupTarget;
                _currentPickupTarget = null;
                pickup.Interact(gameObject);
            }
        }

        private void FindNearestInteractables()
        {
            Vector3 center = transform.position + Vector3.up * 0.9f;
            int hitCount = Physics.OverlapSphereNonAlloc(center, interactRadius, _hitBuffer, interactMask, QueryTriggerInteraction.Collide);

            IInteractable nearestInteract = null;
            float bestInteractDistSqr = float.MaxValue;

            LightShardPickup nearestPickup = null;
            float bestPickupDistSqr = float.MaxValue;

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _hitBuffer[i];
                if (col == null || !col.gameObject.activeInHierarchy) continue;

                IInteractable interactable = col.GetComponentInParent<IInteractable>();
                if (interactable == null || !interactable.CanInteract) continue;

                float distSqr = (col.transform.position - center).sqrMagnitude;

                if (interactable is LightShardPickup pickup)
                {
                    if (distSqr < bestPickupDistSqr)
                    {
                        bestPickupDistSqr = distSqr;
                        nearestPickup = pickup;
                    }
                }
                else
                {
                    if (distSqr < bestInteractDistSqr)
                    {
                        bestInteractDistSqr = distSqr;
                        nearestInteract = interactable;
                    }
                }
            }

            _currentTarget = nearestInteract;
            _currentPickupTarget = nearestPickup;
        }

        private void OnGUI()
        {
            if (Time.timeScale <= 0f) return;
            if (DialogManager.Instance != null && DialogManager.Instance.IsOpen) return;

            bool showInteract = _currentTarget != null && _currentTarget.CanInteract && !string.IsNullOrEmpty(_currentTarget.PromptText);
            bool showPickup = _currentPickupTarget != null && _currentPickupTarget.CanInteract && !string.IsNullOrEmpty(_currentPickupTarget.PromptText);

            if (!showInteract && !showPickup) return;

            EnsureStyles();

            float baseY = Screen.height - 132f;
            if (showInteract)
            {
                DrawPromptPill("E", _currentTarget.PromptText, baseY);
                baseY -= 52f;
            }

            if (showPickup)
            {
                DrawPromptPill("G", _currentPickupTarget.PromptText, baseY);
            }
        }

        private void DrawPromptPill(string keyLabel, string promptText, float yPos)
        {
            _promptContent.text = promptText;
            Vector2 textSize = _labelStyle.CalcSize(_promptContent);

            const float h = 44f;
            const float badgeSize = 28f;
            const float leftPad = 12f;
            const float gap = 10f;
            const float rightPad = 20f;
            float w = Mathf.Max(180f, leftPad + badgeSize + gap + textSize.x + rightPad);

            Rect pillRect = new Rect((Screen.width - w) * 0.5f, yPos, w, h);
            GUI.Box(pillRect, GUIContent.none, _pillStyle);

            Rect badgeRect = new Rect(pillRect.x + leftPad, pillRect.y + (h - badgeSize) * 0.5f, badgeSize, badgeSize);
            GUI.Box(badgeRect, keyLabel, _badgeTextStyle);

            Rect textRect = new Rect(badgeRect.xMax + gap, pillRect.y, textSize.x + 6f, h);
            GUI.Label(new Rect(textRect.x + 1f, textRect.y + 1f, textRect.width, textRect.height), _promptContent, _shadowLabelStyle);
            GUI.Label(textRect, _promptContent, _labelStyle);
        }

        private void EnsureStyles()
        {
            if (_pillStyle == null)
            {
                _pillStyle = StylizedUITheme.CreatePillStyle(14, TextAnchor.MiddleCenter, 16, 8);
            }

            if (_badgeTextStyle == null)
            {
                _badgeTextStyle = StylizedUITheme.CreateKeycapStyle(14);
            }

            if (_labelStyle == null)
            {
                _labelStyle = StylizedUITheme.CreateBodyLabelStyle(15, StylizedUITheme.CreamText, TextAnchor.MiddleLeft);
            }

            if (_shadowLabelStyle == null)
            {
                _shadowLabelStyle = StylizedUITheme.CreateBodyLabelStyle(15, new Color(0.03f, 0.08f, 0.10f, 0.88f), TextAnchor.MiddleLeft);
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.35f, 1f, 0.65f, 0.4f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.9f, interactRadius);
        }
#endif
    }
}
