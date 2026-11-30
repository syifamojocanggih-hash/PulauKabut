using System;
using PulauKabut.Core;
using UnityEngine;

namespace PulauKabut.Quests
{
    /// <summary>
    /// Tiang Pelampung Jalur di kanal rawa berkabut (Side Quest Timur: Pandu Perahu Tersesat).
    /// Tekan [E] untuk menyalakan lentera pelampung sebagai penanda jalur kapal.
    /// </summary>
    public class ChannelBuoyInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private Light beaconLight;
        [SerializeField] private Renderer lanternCoreRenderer;
        [SerializeField] private string buoyLabel = "Pelampung Jalur";

        public bool IsLit { get; private set; }
        public event Action<ChannelBuoyInteractable> OnBuoyLit;

        public string PromptText => $"Nyalakan {buoyLabel}";
        public bool CanInteract => !IsLit && _questStarted;

        private bool _questStarted;

        public void SetQuestStarted(bool started) => _questStarted = started;

        private void Awake()
        {
            ApplyVisualState(false);
        }

        public void ForceLit()
        {
            IsLit = true;
            ApplyVisualState(true);
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract) return;
            IsLit = true;
            ApplyVisualState(true);
            OnBuoyLit?.Invoke(this);
        }

        private void ApplyVisualState(bool lit)
        {
            if (beaconLight != null)
            {
                beaconLight.enabled = lit;
            }

            if (lanternCoreRenderer != null)
            {
                Material mat = lanternCoreRenderer.material;
                Color c = lit ? new Color(1.0f, 0.82f, 0.36f, 1f) : new Color(0.24f, 0.30f, 0.32f, 1f);
                mat.color = c;
                if (lit)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", c * 2.5f);
                }
                else
                {
                    mat.DisableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", Color.black);
                }
            }
        }
    }
}
