using System;
using PulauKabut.Core;
using UnityEngine;

namespace PulauKabut.Quests
{
    /// <summary>
    /// Katrol kayu di Dermaga Nelayan Tua: bisa diputar [E] setelah ketiga simpul jaring dilepas.
    /// </summary>
    public class DockWinchInteractable : MonoBehaviour, IInteractable
    {
        public bool IsActivated { get; private set; }
        public bool IsReady { get; private set; }
        public event Action OnWinchPulled;

        public string PromptText => IsReady
            ? "Putar Katrol Dermaga (Bebaskan Perahu)"
            : "Katrol Macet (Lepas 3 simpul di air dulu)";

        public bool CanInteract => !IsActivated && _questStarted;

        private bool _questStarted;
        private float _spinTimer;

        public void SetQuestStarted(bool started) => _questStarted = started;
        public void SetReady(bool ready) => IsReady = ready;

        public void ForceCompleted()
        {
            IsActivated = true;
            IsReady = false;
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract) return;
            if (!IsReady)
            {
                PlayerEquipmentManager.Instance?.ShowToast(
                    "Katrol Masih Tertahan",
                    "Berenang ke sekitar perahu dan lepas semua simpul jaring terlebih dahulu!",
                    2.6f);
                return;
            }

            IsActivated = true;
            _spinTimer = 1.6f;
            OnWinchPulled?.Invoke();
        }

        private void Update()
        {
            if (_spinTimer > 0f)
            {
                _spinTimer -= Time.deltaTime;
                transform.Rotate(0f, 0f, 180f * Time.deltaTime, Space.Self);
            }
        }
    }
}
