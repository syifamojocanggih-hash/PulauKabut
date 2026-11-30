using PulauKabut.Player;
using UnityEngine;

namespace PulauKabut.Core
{
    /// <summary>
    /// Zona air rawa yang bisa direnangi (tidak langsung membuat tenggelam/respawn seperti laut dalam).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class SwampWaterZone : MonoBehaviour
    {
        [Tooltip("Ketinggian permukaan air rawa (meter).")]
        [SerializeField] private float waterSurfaceY = 1.38f;

        private void Reset()
        {
            Collider col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent<PlayerController>(out PlayerController player))
            {
                player.EnterSwampWater(waterSurfaceY);
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (other.TryGetComponent<PlayerController>(out PlayerController player))
            {
                player.EnterSwampWater(waterSurfaceY);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent<PlayerController>(out PlayerController player))
            {
                player.ExitSwampWater();
            }
        }
    }
}
