using PulauKabut.Core;
using PulauKabut.Dialog;
using PulauKabut.Player;
using UnityEngine;

namespace PulauKabut.Quests
{
    /// <summary>
    /// Side Quest Barat (Dermaga Nelayan Tua): "Bebaskan Perahu Nelayan".
    /// 1. Bicara dengan Pak Jala di Dermaga Nelayan Tua.
    /// 2. Berenang di rawa keruh untuk melepas 3 simpul jaring/akar di sekitar perahu.
    /// 3. Putar katrol dermaga agar perahu bebas, lalu terima hadiah Boot Rawa ([1]).
    /// </summary>
    public class FreeBoatSideQuest : MonoBehaviour, IInteractable
    {
        public const string QuestId = "SQ_West_FreeBoat";
        private const string QuestTitle = "Bebaskan Perahu Nelayan";

        [Header("Referensi Misi")]
        [SerializeField] private SwampKnotInteractable[] knots;
        [SerializeField] private DockWinchInteractable winch;
        [SerializeField] private Transform trappedBoat;
        [SerializeField] private Vector3 freedBoatWorldOffset = new Vector3(-6.5f, 0.15f, 4.5f);

        private enum State
        {
            NotStarted,
            UntyingKnots,
            ReadyForWinch,
            ReadyToTurnIn,
            Completed
        }

        private State _state = State.NotStarted;
        private int _untiedCount;
        private Vector3 _boatStartPos;
        private Quaternion _boatStartRot;
        private bool _animatingBoat;
        private float _boatAnimT;

        public string PromptText => _state switch
        {
            State.NotStarted => "Bicara dengan Pak Jala",
            State.ReadyToTurnIn => "Lapor ke Pak Jala (Ambil Boot Rawa)",
            _ => "Bicara dengan Pak Jala"
        };

        public bool CanInteract => DialogManager.Instance == null || !DialogManager.Instance.IsOpen;

        private void Start()
        {
            if (trappedBoat != null)
            {
                _boatStartPos = trappedBoat.position;
                _boatStartRot = trappedBoat.rotation;
            }

            if (knots != null)
            {
                for (int i = 0; i < knots.Length; i++)
                {
                    if (knots[i] != null)
                    {
                        knots[i].OnUntied += HandleKnotUntied;
                    }
                }
            }

            if (winch != null)
            {
                winch.OnWinchPulled += HandleWinchPulled;
            }

            UI.NpcQuestMarker.EnsureOnNpc(gameObject, UI.NpcMarkerKind.SidePlot);

            // Jika sudah selesai dari SaveSystem, sinkronkan tampilan dunia
            if ((SideQuestManager.Instance != null && SideQuestManager.Instance.IsCompleted(QuestId)) ||
                (PlayerEquipmentManager.Instance != null && PlayerEquipmentManager.Instance.HasBootRawa))
            {
                ApplyCompletedStateImmediate();
            }
        }

        private void OnDestroy()
        {
            if (knots != null)
            {
                for (int i = 0; i < knots.Length; i++)
                {
                    if (knots[i] != null) knots[i].OnUntied -= HandleKnotUntied;
                }
            }

            if (winch != null)
            {
                winch.OnWinchPulled -= HandleWinchPulled;
            }
        }

        private void Update()
        {
            if (!_animatingBoat || trappedBoat == null) return;

            _boatAnimT = Mathf.Min(1f, _boatAnimT + Time.deltaTime * 0.45f);
            float ease = Mathf.SmoothStep(0f, 1f, _boatAnimT);
            trappedBoat.position = Vector3.Lerp(_boatStartPos, _boatStartPos + freedBoatWorldOffset, ease);
            trappedBoat.rotation = Quaternion.Slerp(_boatStartRot, Quaternion.Euler(0f, -35f, 0f), ease);

            if (_boatAnimT >= 1f)
            {
                _animatingBoat = false;
            }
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
                        _state = State.UntyingKnots;
                        EnableQuestInteractables(true);
                        UpdateTracker();
                    },
                    "Syukurlah ada yang mampir sampai ke dermaga barat ini, Nak.",
                    "Perahuku nyangkut akar bakau dan jaring tua di air rawa sana. Katrol dermaga macet tidak kuat narik.",
                    "Tolong bantu berenang lepas 3 simpul jaring di sekitar perahu, lalu putar katrol di ujung dermaga ini.",
                    "Kalau perahuku bebas, kuberikan Boot Rawa cadanganku — sangat berguna buat melintas Lumpur Bakau di utara!");
                    break;

                case State.UntyingKnots:
                    int total = knots != null ? knots.Length : 3;
                    ShowDialog(pc, null,
                        $"Masih ada {total - _untiedCount} simpul jaring di air rawa sekitar perahuku, Nak.",
                        "Coba berenang mendekat ke titik merah/tali di air lalu tekan [E] untuk melepasnya.");
                    break;

                case State.ReadyForWinch:
                    ShowDialog(pc, null,
                        "Semua simpulnya sudah lepas! Sekarang putar katrol kayu di ujung dermaga pakai [E] supaya perahuku meluncur bebas.");
                    break;

                case State.ReadyToTurnIn:
                    ShowDialog(pc, () =>
                    {
                        _state = State.Completed;
                        SideQuestManager.Instance?.CompleteQuest(QuestId);
                        PlayerEquipmentManager.Instance?.UnlockBootRawa(showNotification: true);
                    },
                    "Mantap! Perahuku akhirnya lepas dari lilitan akar bakau.",
                    "Ini Boot Rawa yang kujanjikan. Tekan [1] untuk memakainya — langkahmu takkan lagi terhisap Lumpur Bakau dan pijakan batu jadi lebih stabil!");
                    break;

                case State.Completed:
                    ShowDialog(pc, null,
                        "Terima kasih sudah membantu, Nak. Dengan Boot Rawa itu, dataran Lumpur Bakau di utara rawa sekarang bisa kamu jelajahi!");
                    break;
            }
        }

        private void HandleKnotUntied(SwampKnotInteractable knot)
        {
            if (_state != State.UntyingKnots) return;
            _untiedCount++;
            int total = knots != null ? knots.Length : 3;

            if (_untiedCount >= total)
            {
                _state = State.ReadyForWinch;
                if (winch != null) winch.SetReady(true);
                PlayerEquipmentManager.Instance?.ShowToast(
                    "Semua Simpul Terlepas!",
                    "Kembali ke Dermaga Nelayan dan putar Katrol kayu [E].",
                    3.2f);
            }
            else
            {
                PlayerEquipmentManager.Instance?.ShowToast(
                    $"Simpul Dilepas ({_untiedCount}/{total})",
                    "Cari sisa simpul jaring di sekitar perahu nelayan.",
                    2.0f);
            }

            UpdateTracker();
        }

        private void HandleWinchPulled()
        {
            if (_state != State.ReadyForWinch) return;
            _state = State.ReadyToTurnIn;
            _animatingBoat = true;
            _boatAnimT = 0f;

            PlayerEquipmentManager.Instance?.ShowToast(
                "Perahu Nelayan Bebas!",
                "Bicara kembali dengan Pak Jala untuk menerima Boot Rawa.",
                3.4f);

            UpdateTracker();
        }

        private void EnableQuestInteractables(bool started)
        {
            if (knots != null)
            {
                for (int i = 0; i < knots.Length; i++)
                {
                    if (knots[i] != null) knots[i].SetQuestStarted(started);
                }
            }
            if (winch != null) winch.SetQuestStarted(started);
        }

        private void UpdateTracker()
        {
            if (SideQuestManager.Instance == null) return;
            int total = knots != null ? knots.Length : 3;
            string obj = _state switch
            {
                State.UntyingKnots => $"Berenang & lepas simpul jaring ({_untiedCount}/{total})",
                State.ReadyForWinch => "Putar katrol kayu di Dermaga Nelayan Tua",
                State.ReadyToTurnIn => "Lapor kembali ke Pak Jala",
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
            if (knots != null)
            {
                for (int i = 0; i < knots.Length; i++)
                {
                    if (knots[i] != null) knots[i].ForceUntiedVisual();
                }
            }
            if (winch != null) winch.ForceCompleted();
            if (trappedBoat != null)
            {
                trappedBoat.position = _boatStartPos + freedBoatWorldOffset;
                trappedBoat.rotation = Quaternion.Euler(0f, -35f, 0f);
            }
        }

        private static void ShowDialog(PlayerController pc, System.Action onComplete, params string[] lines)
        {
            if (DialogManager.Instance != null)
            {
                DialogData data = DialogData.CreateRuntime("Pak Jala", lines);
                DialogManager.Instance.StartDialog(data, pc, onComplete);
            }
            else
            {
                onComplete?.Invoke();
            }
        }
    }
}
