using PulauKabut.Player;
using UnityEngine;

namespace PulauKabut.Core
{
    /// <summary>
    /// Zona lumpur bakau pekat: memperlambat gerak dan menahan lompatan pemain
    /// kecuali pemain sedang memakai Boot Rawa ([1]).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class SwampMudZone : MonoBehaviour
    {
        [Tooltip("Pengali kecepatan jalan di lumpur saat tidak memakai Boot Rawa.")]
        [Range(0.15f, 0.8f)]
        [SerializeField] private float slowSpeedMultiplier = 0.36f;

        [Tooltip("Pengali tinggi lompat di lumpur saat tidak memakai Boot Rawa.")]
        [Range(0.1f, 0.7f)]
        [SerializeField] private float slowJumpMultiplier = 0.32f;

        private void Reset()
        {
            Collider col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent<PlayerController>(out PlayerController player))
            {
                player.EnterSwampMud(slowSpeedMultiplier, slowJumpMultiplier);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent<PlayerController>(out PlayerController player))
            {
                player.ExitSwampMud();
            }
        }
    }
}
