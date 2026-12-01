using PulauKabut.Core;
using PulauKabut.Dialog;
using PulauKabut.Player;
using UnityEngine;

namespace PulauKabut.Quests
{
    /// <summary>
    /// Side Quest Timur (Pos Penjaga Pesisir): "Pandu Perahu Tersesat".
    /// 1. Bicara dengan Bang Raka di Pos Penjaga Pesisir (Rawa Timur Jauh).
    /// 2. Telusuri perairan berkabut timur & nyalakan 3 Tiang Pelampung Jalur [E].
    /// 3. Kembali ke Bang Raka untuk menerima hadiah Suar Apung ([2]).
    /// </summary>
    public class GuideBoatSideQuest : MonoBehaviour, IInteractable
    {
        public const string QuestId = "SQ_East_GuideBoat";
        private const string QuestTitle = "Pandu Perahu Tersesat";

        [Header("Referensi Misi")]
        [SerializeField] private ChannelBuoyInteractable[] buoys;
        [SerializeField] private Transform supplyBoat;
        [SerializeField] private Vector3 guidedBoatWorldOffset = new Vector3(-16f, 0f, -6f);

        private enum State
        {
            NotStarted,
            LightingBuoys,
            ReadyToTurnIn,
            Completed
        }

        private State _state = State.NotStarted;
        private int _litCount;
        private Vector3 _boatStartPos;
        private bool _animatingBoat;
        private float _boatAnimT;

        public string PromptText => _state switch
        {
            State.ReadyToTurnIn => "Lapor ke Bang Raka (Ambil Suar Apung)",
            _ => "Bicara dengan Bang Raka"
        };

        public bool CanInteract => DialogManager.Instance == null || !DialogManager.Instance.IsOpen;

        private void Start()
        {
            if (supplyBoat != null)
            {
                _boatStartPos = supplyBoat.position;
            }

            if (buoys != null)
            {
                for (int i = 0; i < buoys.Length; i++)
                {
                    if (buoys[i] != null)
                    {
                        buoys[i].OnBuoyLit += HandleBuoyLit;
                    }
                }
            }

            UI.NpcQuestMarker.EnsureOnNpc(gameObject, UI.NpcMarkerKind.SidePlot);

            if ((SideQuestManager.Instance != null && SideQuestManager.Instance.IsCompleted(QuestId)) ||
                (PlayerEquipmentManager.Instance != null && PlayerEquipmentManager.Instance.HasSuarApung))
            {
                ApplyCompletedStateImmediate();
            }
        }

        private void OnDestroy()
        {
            if (buoys != null)
            {
                for (int i = 0; i < buoys.Length; i++)
                {
                    if (buoys[i] != null) buoys[i].OnBuoyLit -= HandleBuoyLit;
                }
            }
        }

        private void Update()
        {
            if (!_animatingBoat || supplyBoat == null) return;
            _boatAnimT = Mathf.Min(1f, _boatAnimT + Time.deltaTime * 0.25f);
            float ease = Mathf.SmoothStep(0f, 1f, _boatAnimT);
            supplyBoat.position = Vector3.Lerp(_boatStartPos, _boatStartPos + guidedBoatWorldOffset, ease);
            if (_boatAnimT >= 1f) _animatingBoat = false;
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract) return;
            GetComponent<UI.NpcQuestMarker>()?.MarkTalked();
            PlayerController pc = interactor != null ? interactor.GetComponent<PlayerController>() : null;

            switch (_state)
            {
                case State.NotStarted:
                    ShowDialog(pc, () =>
                    {
                        _state = State.LightingBuoys;
                        EnableBuoys(true);
                        UpdateTracker();
                    },
                    "Hei, pas sekali kamu lewat pos timur ini!",
                    "Kabut sore tadi memadamkan 3 Tiang Pelampung Jalur di perairan timur. Perahu pemasok tidak berani merapat karena jalurnya gelap.",
                    "Tolong bantu nyalakan ketiga pelampung jalur di kanal berkabut timur dengan [E].",
                    "Sebagai balasannya, kuberi Suar Apung cadangan pos — bisa kamu jatuhkan kapan saja buat menandai jalan & menyingkap kabut!");
                    break;

                case State.LightingBuoys:
                    int total = buoys != null ? buoys.Length : 3;
                    ShowDialog(pc, null,
                        $"Masih ada {total - _litCount} Tiang Pelampung Jalur yang padam di perairan timur.",
                        "Nyalakan lenteramu [F] untuk menembus kabut, lalu dekati tiang pelampung dan tekan [E].");
                    break;

                case State.ReadyToTurnIn:
                    ShowDialog(pc, () =>
                    {
                        _state = State.Completed;
                        SideQuestManager.Instance?.CompleteQuest(QuestId);
                        PlayerEquipmentManager.Instance?.UnlockSuarApung(showNotification: true);
                    },
                    "Luar biasa! Ketiga pelampung jalur terlihat jelas dari pos — perahu pemasok sudah berani merapat!",
                    "Ambil Suar Apung ini. Tekan [2] untuk melepas hingga 3 pelampung cahaya di air atau tanah, dan [E] untuk mengambilnya kembali.");
                    break;

                case State.Completed:
                    ShowDialog(pc, null,
                        "Jalur pesisir timur aman sekarang. Jangan ragu jatuhkan Suar Apung [2] di persimpangan rawa supaya tidak tersesat di kabut!");
                    break;
            }
        }

        private void HandleBuoyLit(ChannelBuoyInteractable buoy)
        {
            if (_state != State.LightingBuoys) return;
            _litCount++;
            int total = buoys != null ? buoys.Length : 3;

            if (_litCount >= total)
            {
                _state = State.ReadyToTurnIn;
                _animatingBoat = true;
                _boatAnimT = 0f;
                PlayerEquipmentManager.Instance?.ShowToast(
                    "Jalur Pesisir Menyala (3/3)!",
                    "Kembali ke Pos Penjaga Pesisir & lapor ke Bang Raka untuk menerima Suar Apung.",
                    3.6f);
            }
            else
            {
                PlayerEquipmentManager.Instance?.ShowToast(
                    $"Pelampung Dinyalakan ({_litCount}/{total})",
                    "Cari sisa tiang pelampung jalur di perairan berkabut timur.",
                    2.2f);
            }

            UpdateTracker();
        }

        private void EnableBuoys(bool started)
        {
            if (buoys == null) return;
            for (int i = 0; i < buoys.Length; i++)
            {
                if (buoys[i] != null) buoys[i].SetQuestStarted(started);
            }
        }

        private void UpdateTracker()
        {
            if (SideQuestManager.Instance == null) return;
            int total = buoys != null ? buoys.Length : 3;
            string obj = _state switch
            {
                State.LightingBuoys => $"Nyalakan Tiang Pelampung Jalur ({_litCount}/{total})",
                State.ReadyToTurnIn => "Lapor kembali ke Bang Raka di Pos Timur",
                _ => string.Empty
            };

            if (!string.IsNullOrEmpty(obj))
            {
                SideQuestManager.Instance.SetActiveQuest(QuestId, QuestTitle, obj);
            }
        }

        private void ApplyCompletedStateImmediate()
        {
            _state = State.Completed;
            if (buoys != null)
            {
                for (int i = 0; i < buoys.Length; i++)
                {
                    if (buoys[i] != null) buoys[i].ForceLit();
                }
            }
            if (supplyBoat != null)
            {
                supplyBoat.position = _boatStartPos + guidedBoatWorldOffset;
            }
        }

        private static void ShowDialog(PlayerController pc, System.Action onComplete, params string[] lines)
        {
            if (DialogManager.Instance != null)
            {
                DialogData data = DialogData.CreateRuntime("Bang Raka", lines);
                DialogManager.Instance.StartDialog(data, pc, onComplete);
            }
            else
            {
                onComplete?.Invoke();
            }
        }
    }
}
