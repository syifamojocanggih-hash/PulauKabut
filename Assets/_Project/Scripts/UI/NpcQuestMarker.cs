using PulauKabut.Dialog;
using PulauKabut.Player;
using UnityEngine;

namespace PulauKabut.UI
{
    public enum NpcMarkerKind
    {
        /// <summary>NPC alur utama (contoh: Mbah Sauh) -> Tanda Tanya Kuning (?).</summary>
        MainPlot,

        /// <summary>NPC alur sampingan / side quest (contoh: Mbah Ujang, Pak Jala, Bang Raka, Ki Penjaga) -> Tanda Tanya Biru (?).</summary>
        SidePlot,

        /// <summary>NPC warga biasa tanpa pengaruh plot -> Tanda Seru Kuning (!).</summary>
        AmbientNpc
    }

    /// <summary>
    /// Menampilkan tanda melayang di atas kepala NPC yang belum pernah diajak ngobrol:
    /// - Main Plot: Tanda Tanya Kuning (?)
    /// - Side Plot / Side Quest: Tanda Tanya Biru (?)
    /// - NPC Biasa: Tanda Seru Kuning (!)
    /// Hanya muncul halus saat pemain mendekat (tidak tembus kabut dari jauh) dan hilang setelah diajak bicara.
    /// </summary>
    public class NpcQuestMarker : MonoBehaviour
    {
        [SerializeField] private NpcMarkerKind markerKind = NpcMarkerKind.AmbientNpc;
        [SerializeField] private float heightOffset = 2.45f;
        [SerializeField] private float fadeStartDistance = 10.5f;
        [SerializeField] private float fullVisibleDistance = 7.5f;

        private bool _hasTalked;
        private Camera _cam;
        private static Transform _cachedPlayer;
        private GUIStyle _symbolStyle;
        private GUIStyle _shadowStyle;

        public bool HasTalked => _hasTalked;

        public void Configure(NpcMarkerKind kind)
        {
            markerKind = kind;
        }

        public void MarkTalked()
        {
            _hasTalked = true;
        }

        /// <summary>Helper untuk memasang & mengklasifikasi NpcQuestMarker otomatis pada NPC.</summary>
        public static NpcQuestMarker EnsureOnNpc(GameObject npcObj, NpcMarkerKind kind)
        {
            if (npcObj == null) return null;
            NpcQuestMarker marker = npcObj.GetComponent<NpcQuestMarker>();
            if (marker == null)
            {
                marker = npcObj.AddComponent<NpcQuestMarker>();
            }
            marker.Configure(kind);
            return marker;
        }

        private void OnGUI()
        {
            if (_hasTalked || Time.timeScale <= 0f) return;
            if (DialogManager.Instance != null && DialogManager.Instance.IsOpen) return;

            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            if (_cachedPlayer == null)
            {
                PlayerController pc = FindAnyObjectByType<PlayerController>();
                if (pc != null) _cachedPlayer = pc.transform;
            }
            if (_cachedPlayer == null) return;

            float playerDist = Vector3.Distance(_cachedPlayer.position, transform.position);
            if (playerDist >= fadeStartDistance) return;

            float alpha = Mathf.Clamp01(Mathf.InverseLerp(fadeStartDistance, fullVisibleDistance, playerDist));
            if (alpha <= 0.02f) return;

            float bob = Mathf.Sin(Time.time * 3.2f + transform.position.x) * 0.10f;
            Vector3 worldPos = transform.position + Vector3.up * (heightOffset + bob);

            Vector3 screenPos = _cam.WorldToScreenPoint(worldPos);
            if (screenPos.z <= 0.1f) return;

            EnsureStyles();

            float guiX = screenPos.x;
            float guiY = Screen.height - screenPos.y;

            string symbol = markerKind == NpcMarkerKind.AmbientNpc ? "!" : "?";
            Color col = markerKind == NpcMarkerKind.SidePlot
                ? new Color(0.28f, 0.76f, 1.00f, alpha)  // Biru cerah untuk Side Alur / Side Quest
                : new Color(1.00f, 0.84f, 0.20f, alpha); // Kuning emas untuk Main Alur (?) & NPC Biasa (!)

            const float boxSize = 42f;
            Rect r = new Rect(guiX - boxSize * 0.5f, guiY - boxSize * 0.5f, boxSize, boxSize);

            // Outline gelap tebal supaya tajam & mudah terlihat saat sudah dekat
            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), symbol, _shadowStyle);
            GUI.Label(new Rect(r.x - 1.5f, r.y + 1.5f, r.width, r.height), symbol, _shadowStyle);
            GUI.Label(new Rect(r.x + 1.5f, r.y - 1.5f, r.width, r.height), symbol, _shadowStyle);

            GUI.color = col;
            GUI.Label(r, symbol, _symbolStyle);
            GUI.color = prev;
        }

        private void EnsureStyles()
        {
            if (_symbolStyle != null) return;

            _symbolStyle = new GUIStyle(GUI.skin.label)
            {
                font = StylizedUITheme.HeadingFont,
                fontSize = 30,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _symbolStyle.normal.textColor = Color.white;

            _shadowStyle = new GUIStyle(_symbolStyle);
            _shadowStyle.normal.textColor = new Color(0.04f, 0.08f, 0.10f, 0.92f);
        }
    }
}
