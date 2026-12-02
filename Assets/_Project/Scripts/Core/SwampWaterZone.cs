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

        [Tooltip("Batas selatan cekungan rawa (Z < nilai ini dianggap Laut Biru, bukan Rawa!).")]
        [SerializeField] private float minSwampWorldZ = -34.5f;

        private bool IsValidSwampArea(PlayerController player)
        {
            if (player == null) return false;
            Vector3 p = player.transform.position;
            // Validasi ketat: harus di cekungan rawa (Z >= -34.5) & di atas elevasi laut biru (y >= 0.45)
            return p.z >= minSwampWorldZ && p.y >= 0.45f;
        }

        private void Reset()
        {
            Collider col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent<PlayerController>(out PlayerController player))
            {
                if (IsValidSwampArea(player)) player.EnterSwampWater(waterSurfaceY);
                else player.ExitSwampWater();
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (other.TryGetComponent<PlayerController>(out PlayerController player))
            {
                if (IsValidSwampArea(player)) player.EnterSwampWater(waterSurfaceY);
                else player.ExitSwampWater();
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
