using UnityEngine;

namespace PulauKabut.Core
{
    /// <summary>
    /// Animasi kelelawar low-poly yang terbang melingkar di sekitar reruntuhan batu kuno Pulau Rahasia.
    /// Nol alokasi memori per frame.
    /// </summary>
    public class BatSwarmAmbient : MonoBehaviour
    {
        [Header("Orbit Terbang")]
        [SerializeField] private float orbitRadiusX = 5.5f;
        [SerializeField] private float orbitRadiusZ = 4.2f;
        [SerializeField] private float orbitSpeed = 0.85f;
        [SerializeField] private float verticalBobAmp = 0.65f;
        [SerializeField] private float verticalBobFreq = 1.9f;
        [SerializeField] private float phaseOffset = 0f;
        [SerializeField] private bool figureEight = true;

        [Header("Kepak Sayap")]
        [SerializeField] private Transform leftWing;
        [SerializeField] private Transform rightWing;
        [SerializeField] private float flapSpeed = 14f;
        [SerializeField] private float flapAngle = 42f;

        private Vector3 _anchorLocalPos;
        private Vector3 _prevLocalPos;
        private float _t;

        private void Awake()
        {
            _anchorLocalPos = transform.localPosition;
            _prevLocalPos = _anchorLocalPos;
            _t = phaseOffset;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _t += dt * orbitSpeed;

            float x = Mathf.Cos(_t) * orbitRadiusX;
            float z = figureEight
                ? Mathf.Sin(_t * 2f) * orbitRadiusZ * 0.65f
                : Mathf.Sin(_t) * orbitRadiusZ;
            float y = Mathf.Sin(_t * verticalBobFreq + phaseOffset) * verticalBobAmp;

            Vector3 nextPos = _anchorLocalPos + new Vector3(x, y, z);
            Vector3 vel = nextPos - _prevLocalPos;
            transform.localPosition = nextPos;

            if (vel.sqrMagnitude > 0.00001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(vel.normalized, Vector3.up);
                transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRot, dt * 8f);
            }
            _prevLocalPos = nextPos;

            // Kepak sayap kiri & kanan
            float flap = Mathf.Sin(Time.time * flapSpeed + phaseOffset * 3.1f) * flapAngle;
            if (leftWing != null)
            {
                leftWing.localRotation = Quaternion.Euler(0f, 0f, flap);
            }
            if (rightWing != null)
            {
                rightWing.localRotation = Quaternion.Euler(0f, 0f, -flap);
            }
        }
    }
}
