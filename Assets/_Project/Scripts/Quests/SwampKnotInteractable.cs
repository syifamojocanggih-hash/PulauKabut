using System;
using PulauKabut.Core;
using UnityEngine;

namespace PulauKabut.Quests
{
    /// <summary>
    /// Simpul akar/jaring penahan perahu di air rawa keruh (Side Quest Barat: Bebaskan Perahu Nelayan).
    /// Pemain berenang mendekat lalu menekan [E] untuk melepas ikatannya.
    /// </summary>
    public class SwampKnotInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string knotLabel = "Simpul Akar & Jaring";
        [SerializeField] private GameObject visualRoot;

        public bool IsUntied { get; private set; }
        public event Action<SwampKnotInteractable> OnUntied;

        public string PromptText => $"Lepas {knotLabel}";
        public bool CanInteract => !IsUntied && _questStarted;

        private bool _questStarted;

        public void SetQuestStarted(bool started)
        {
            _questStarted = started;
        }

        public void ForceUntiedVisual()
        {
            IsUntied = true;
            if (visualRoot != null) visualRoot.SetActive(false);
            else gameObject.SetActive(false);
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract) return;
            IsUntied = true;
            if (visualRoot != null) visualRoot.SetActive(false);
            else gameObject.SetActive(false);

            OnUntied?.Invoke(this);
        }
    }
}
