using System.Collections.Generic;
using System.IO;
using PulauKabut.Lantern;
using PulauKabut.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PulauKabut.Core.Editor
{
    /// <summary>
    /// Mengubah pulau/daratan bekas greybox yang masih berbentuk Cube kaku di Zone_Mangrove
    /// menjadi mesh pulau low-poly organik bergaya Cozy (garis pantai bergelombang alami,
    /// bibir pantai/lumpur landai masuk ke air agar bisa dinaiki saat berenang, dan dasar menancap ke bawah).
    /// </summary>
    public static class OrganicIslandUpgrader
    {
        private const string MeshFolder = "Assets/_Project/Art/Models/Environment/OrganicIslands";

        [MenuItem("Pulau Kabut/Ubah Pulau Kotak Jadi Pulau Organik Cozy")]
        public static void UpgradeBoxyIslandsInActiveScene()
        {
            if (!Directory.Exists(MeshFolder))
            {
                Directory.CreateDirectory(MeshFolder);
                AssetDatabase.Refresh();
            }

            Material grassMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_SwampGrass.mat")
                ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_Grass.mat");
            Material shoreMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_Sand.mat")
                ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_SwampMud.mat");
            Material mudShoreMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_SwampMud.mat")
                ?? shoreMat;

            MeshFilter[] allFilters = Object.FindObjectsByType<MeshFilter>();
            int converted = 0;
            List<string> convertedNames = new List<string>();

            for (int i = 0; i < allFilters.Length; i++)
            {
                MeshFilter mf = allFilters[i];
                if (mf == null || mf.sharedMesh == null) continue;
                GameObject go = mf.gameObject;

                // Hanya targetkan objek yang masih memakai mesh primitif "Cube"
                if (mf.sharedMesh.name != "Cube") continue;
                if (!IsBoxyIslandCandidate(go)) continue;

                MeshRenderer mr = go.GetComponent<MeshRenderer>();
                if (mr == null || !mr.enabled) continue;

                // Hitung dimensi lokal/dunia Cube agar elevasi atas (topY) tetap 100% sama!
                Vector3 scale = go.transform.lossyScale;
                float seed = Mathf.Abs(go.transform.position.x * 13.7f + go.transform.position.z * 7.3f);
                bool isSwampArea = go.transform.position.z > -32f;

                Mesh organicMesh = GenerateOrganicIslandMesh(
                    $"Mesh_Organic_{SanitizeName(go.name)}",
                    Mathf.Abs(scale.x),
                    Mathf.Abs(scale.y),
                    Mathf.Abs(scale.z),
                    seed);

                string assetPath = $"{MeshFolder}/{organicMesh.name}.asset";
                Mesh existingAsset = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
                if (existingAsset != null)
                {
                    AssetDatabase.DeleteAsset(assetPath);
                }
                AssetDatabase.CreateAsset(organicMesh, assetPath);

                Undo.RecordObject(mf, "Ubah ke Pulau Organik");
                mf.sharedMesh = organicMesh;

                // Pasang 2 material: submesh 0 = rumput atas (pertahankan material asli jika sudah rumput), submesh 1 = bibir pantai/lumpur
                Material topMat = mr.sharedMaterial != null ? mr.sharedMaterial : grassMat;
                Material rimMat = isSwampArea ? mudShoreMat : shoreMat;
                Undo.RecordObject(mr, "Pasang Material Pulau Organik");
                mr.sharedMaterials = new Material[] { topMat, rimMat };

                // Ganti BoxCollider kaku dengan MeshCollider organik agar tepian landai benar-benar bisa dinaiki!
                BoxCollider oldBox = go.GetComponent<BoxCollider>();
                if (oldBox != null && !oldBox.isTrigger)
                {
                    Undo.DestroyObjectImmediate(oldBox);
                }
                MeshCollider mc = go.GetComponent<MeshCollider>();
                if (mc == null) mc = Undo.AddComponent<MeshCollider>(go);
                mc.sharedMesh = organicMesh;

                converted++;
                convertedNames.Add($"{go.name} ({scale.x:F1}x{scale.z:F1})");
            }

            // Hapus tepian tempelan sementara jika pulau-pulau utama sudah punya bibir landai organik sendiri
            GameObject tempShelves = GameObject.Find("Swamp_Natural_ShoreShelves");
            if (tempShelves != null)
            {
                // Pertahankan hanya BatuPijakan_GerbangUtara, hapus 2 tempelan pulau kecil jika Desa sudah landai
                Transform b1 = tempShelves.transform.Find("TepianPulau_DesaUtara_Barat");
                Transform b2 = tempShelves.transform.Find("TepianPulau_DesaUtara_Timur");
                if (b1 != null) Undo.DestroyObjectImmediate(b1.gameObject);
                if (b2 != null) Undo.DestroyObjectImmediate(b2.gameObject);
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

            Debug.Log($"[{nameof(OrganicIslandUpgrader)}] Berhasil mengubah {converted} pulau kotak menjadi pulau organik Cozy: {string.Join(", ", convertedNames)}");
        }

        private static bool IsBoxyIslandCandidate(GameObject go)
        {
            // Lewati trigger, pemain, jembatan, papan kayu, bangunan, pagar, air, pintu, dan objek FogRevealable
            if (go.GetComponent<FogRevealable>() != null) return false;
            if (go.GetComponent<PlayerController>() != null) return false;
            if (go.GetComponent<SwampWaterZone>() != null) return false;
            if (go.GetComponent<SwampMudZone>() != null) return false;
            if (go.GetComponent<IInteractable>() != null) return false;

            Collider col = go.GetComponent<Collider>();
            if (col != null && col.isTrigger) return false;

            string n = go.name.ToLowerInvariant();
            if (n.Contains("bridge") || n.Contains("jembatan") || n.Contains("plank") || n.Contains("papan") ||
                n.Contains("pier") || n.Contains("dermaga") || n.Contains("dock") || n.Contains("wood") ||
                n.Contains("fence") || n.Contains("pagar") || n.Contains("wall") || n.Contains("roof") ||
                n.Contains("gate") || n.Contains("pillar") || n.Contains("beam") || n.Contains("post") ||
                n.Contains("lamp") || n.Contains("hut") || n.Contains("house") || n.Contains("water") ||
                n.Contains("stair") || n.Contains("tangga") ||
                n.Contains("altar") || n.Contains("pedestal") || n.Contains("trigger") || n.Contains("zone"))
            {
                return false;
            }

            // Harus berupa hamparan tanah/pulau/ledge yang cukup lebar (minimal 3.5m x 3.5m) dan tidak jauh lebih tinggi dari lebarnya
            Vector3 s = go.transform.lossyScale;
            float sx = Mathf.Abs(s.x);
            float sy = Mathf.Abs(s.y);
            float sz = Mathf.Abs(s.z);
            if (sx < 3.5f || sz < 3.5f) return false;
            if (sy > Mathf.Min(sx, sz) * 1.1f) return false;

            // Cek apakah material/namanya bernuansa daratan/pulau/rumput/tanah
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            string matName = (mr != null && mr.sharedMaterial != null) ? mr.sharedMaterial.name.ToLowerInvariant() : "";
            bool looksLikeTerrain =
                n.Contains("island") || n.Contains("pulau") || n.Contains("ground") || n.Contains("terrain") ||
                n.Contains("ledge") || n.Contains("platform") || n.Contains("bank") || n.Contains("shore") ||
                n.Contains("base") || n.Contains("hub") || n.Contains("desa") || n.Contains("rawa") ||
                n.Contains("cliff") || n.Contains("peak") || n.Contains("isle") || n.Contains("land") ||
                n.Contains("pad") || n.Contains("entry") || n.Contains("clearing") ||
                matName.Contains("grass") || matName.Contains("sand") || matName.Contains("mud") || matName.Contains("cliff");

            return looksLikeTerrain;
        }

        /// <summary>
        /// Menghasilkan mesh pulau organik dalam ruang lokal Cube (-0.5..+0.5):
        /// - Top plateau rata di Y = +0.5 agar semua objek di atasnya tetap menapak sempurna.
        /// - Garis pantai 20 sisi bergelombang organik (bukan persegi 4 sudut).
        /// - Bibir pantai/lumpur landai keluar (+16% radius) turun ke bawah permukaan air agar pemain bisa berenang naik!
        /// - Dasar meruncing turun ke Y = -1.2 agar tidak pernah melayang.
        /// </summary>
        private static Mesh GenerateOrganicIslandMesh(string meshName, float worldX, float worldY, float worldZ, float seed)
        {
            const int segments = 20;

            List<Vector3> verts = new List<Vector3>();
            List<int> topTris = new List<int>();
            List<int> rimTris = new List<int>();

            Vector2[] topRing = new Vector2[segments];
            Vector2[] shoreRing = new Vector2[segments];
            Vector2[] bottomRing = new Vector2[segments];

            // Hitung proporsi perpanjangan bibir landai yang wajar (~1.4m di ruang dunia)
            float shoreExpandX = Mathf.Clamp(1.45f / Mathf.Max(2f, worldX * 0.5f), 0.12f, 0.42f);
            float shoreExpandZ = Mathf.Clamp(1.45f / Mathf.Max(2f, worldZ * 0.5f), 0.12f, 0.42f);

            for (int i = 0; i < segments; i++)
            {
                float ang = (i / (float)segments) * Mathf.PI * 2f;
                float cos = Mathf.Cos(ang);
                float sin = Mathf.Sin(ang);

                // Bentuk superellipse lembut (antara oval & persegi tumpul) + gelombang organik deterministik
                float superR = 1f / Mathf.Pow(Mathf.Pow(Mathf.Abs(cos), 2.4f) + Mathf.Pow(Mathf.Abs(sin), 2.4f), 1f / 2.4f);
                float wobble = 1.0f
                    + 0.085f * Mathf.Sin(ang * 3f + seed)
                    + 0.055f * Mathf.Cos(ang * 5f - seed * 1.3f)
                    + 0.030f * Mathf.Sin(ang * 7f + seed * 0.7f);

                float rx = 0.50f * superR * wobble;
                float rz = 0.50f * superR * wobble;

                topRing[i] = new Vector2(cos * rx, sin * rz);
                shoreRing[i] = new Vector2(cos * rx * (1f + shoreExpandX), sin * rz * (1f + shoreExpandZ));
                bottomRing[i] = new Vector2(cos * rx * 0.88f, sin * rz * 0.88f);
            }

            // Ketinggian lokal: atas tetap +0.50, bibir landai turun ~1.35m ke air, dasar turun lebih dalam
            float topY = 0.50f;
            float shoreY = topY - Mathf.Clamp(1.35f / Mathf.Max(0.4f, worldY), 0.55f, 2.2f);
            float bottomY = shoreY - Mathf.Clamp(1.8f / Mathf.Max(0.4f, worldY), 0.6f, 2.5f);

            // 1. Submesh 0: Permukaan atas rumput (flat-shaded low-poly fan)
            Vector3 centerTop = new Vector3(0f, topY, 0f);
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                Vector3 a = new Vector3(topRing[i].x, topY, topRing[i].y);
                Vector3 b = new Vector3(topRing[next].x, topY, topRing[next].y);

                int idx = verts.Count;
                verts.Add(centerTop);
                verts.Add(b);
                verts.Add(a);
                topTris.Add(idx);
                topTris.Add(idx + 1);
                topTris.Add(idx + 2);
            }

            // 2. Submesh 1: Lereng bibir pantai/lumpur landai (topRing -> shoreRing) + tebing bawah air (shoreRing -> bottomRing)
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;

                Vector3 t0 = new Vector3(topRing[i].x, topY, topRing[i].y);
                Vector3 t1 = new Vector3(topRing[next].x, topY, topRing[next].y);
                Vector3 s0 = new Vector3(shoreRing[i].x, shoreY, shoreRing[i].y);
                Vector3 s1 = new Vector3(shoreRing[next].x, shoreY, shoreRing[next].y);
                Vector3 b0 = new Vector3(bottomRing[i].x, bottomY, bottomRing[i].y);
                Vector3 b1 = new Vector3(bottomRing[next].x, bottomY, bottomRing[next].y);

                AddFlatQuad(verts, rimTris, t0, t1, s1, s0);
                AddFlatQuad(verts, rimTris, s0, s1, b1, b0);
            }

            Mesh mesh = new Mesh
            {
                name = meshName,
                subMeshCount = 2
            };
            mesh.SetVertices(verts);
            mesh.SetTriangles(topTris, 0);
            mesh.SetTriangles(rimTris, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddFlatQuad(List<Vector3> verts, List<int> tris, Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3)
        {
            int idx = verts.Count;
            verts.Add(v0);
            verts.Add(v1);
            verts.Add(v2);
            verts.Add(v3);

            tris.Add(idx);
            tris.Add(idx + 1);
            tris.Add(idx + 2);

            tris.Add(idx);
            tris.Add(idx + 2);
            tris.Add(idx + 3);
        }

        private static string SanitizeName(string raw)
        {
            char[] arr = raw.ToCharArray();
            for (int i = 0; i < arr.Length; i++)
            {
                if (!char.IsLetterOrDigit(arr[i]) && arr[i] != '_') arr[i] = '_';
            }
            return new string(arr);
        }
    }
}
