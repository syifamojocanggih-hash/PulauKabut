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

        [MenuItem("Pulau Kabut/Bangun Altar Batu Kuno Berlumut Pulau Rahasia")]
        public static void BuildAncientMossyAltarOnSecretIsland()
        {
            GameObject secretShard = GameObject.Find("Secret_MemoryFragment");
            GameObject peakObj = GameObject.Find("PulauRahasia_Puncak");
            if (peakObj == null)
            {
                Debug.LogWarning($"[{nameof(OrganicIslandUpgrader)}] PulauRahasia_Puncak tidak ditemukan di scene aktif.");
                return;
            }

            // Hapus silinder underhang blocker jika masih menempel di PulauRahasia_Puncak / PulauRahasia_TerasTengah
            string[] upperTerraces = { "PulauRahasia_Puncak", "PulauRahasia_TerasTengah" };
            for (int i = 0; i < upperTerraces.Length; i++)
            {
                GameObject terr = GameObject.Find(upperTerraces[i]);
                if (terr != null)
                {
                    Transform b = terr.transform.Find("Island_UnderhangBlocker");
                    if (b != null) Undo.DestroyObjectImmediate(b.gameObject);
                }
            }

            const string altarName = "Altar_BatuKuno_Berlumut";
            GameObject existing = GameObject.Find(altarName);
            if (existing != null) Undo.DestroyObjectImmediate(existing);

            // Buat material batu kuno berlumut + lumut hijau tua + cincin rune samar
            Material stoneMat = GetOrCreateSimpleMat(
                "Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_AncientStone.mat",
                new Color(0.32f, 0.36f, 0.35f, 1f), 0.14f, false, Color.black);
            Material mossMat = GetOrCreateSimpleMat(
                "Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_AncientMoss.mat",
                new Color(0.24f, 0.44f, 0.21f, 1f), 0.10f, false, Color.black);
            Material runeMat = GetOrCreateSimpleMat(
                "Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_AncientRuneGlow.mat",
                new Color(0.49f, 0.95f, 0.85f, 1f), 0.4f, true, new Color(0.49f, 0.95f, 0.85f, 1f) * 1.4f);

            // Tempatkan altar tepat di puncak PulauRahasia_Puncak (depan Menara Rahasia)
            Vector3 altarPos = secretShard != null
                ? new Vector3(secretShard.transform.position.x, peakObj.transform.position.y - 0.15f, secretShard.transform.position.z)
                : peakObj.transform.position + new Vector3(0.3f, -0.15f, -0.8f);

            GameObject root = new GameObject(altarName);
            root.transform.SetParent(peakObj.transform.parent, true);
            root.transform.position = altarPos;
            Undo.RegisterCreatedObjectUndo(root, "Bangun Altar Batu Kuno Berlumut");

            // Gunakan mesh batu segi-8 berundak (3 tingkat batu kuno berusia ribuan tahun)
            Mesh tier1Mesh = GenerateStonePillarMesh("Mesh_AncientAltar_Tier1", 1.75f, 1.90f, 0.30f, 0.55f);
            Mesh tier2Mesh = GenerateStonePillarMesh("Mesh_AncientAltar_Tier2", 1.25f, 1.38f, 0.26f, 0.50f);
            Mesh plinthMesh = GenerateStonePillarMesh("Mesh_AncientAltar_Plinth", 0.78f, 0.68f, 0.22f, 1.15f);

            SaveOrReplaceMeshAsset(tier1Mesh, $"{MeshFolder}/Mesh_AncientAltar_Tier1.asset");
            SaveOrReplaceMeshAsset(tier2Mesh, $"{MeshFolder}/Mesh_AncientAltar_Tier2.asset");
            SaveOrReplaceMeshAsset(plinthMesh, $"{MeshFolder}/Mesh_AncientAltar_Plinth.asset");

            CreateAltarPiece(root.transform, "Undakan_Kuno_01", tier1Mesh, new Vector3(0f, 0.35f, 0f), 8f, stoneMat, mossMat);
            CreateAltarPiece(root.transform, "Undakan_Kuno_02", tier2Mesh, new Vector3(0f, 0.72f, 0f), -12f, stoneMat, stoneMat);
            CreateAltarPiece(root.transform, "Pedestal_BatuKuno", plinthMesh, new Vector3(0f, 1.65f, 0f), 22f, stoneMat, stoneMat);

            // Cincin ukiran rune kuno bercahaya lembut di leher pedestal
            GameObject runeRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            runeRing.name = "Ukiran_Rune_Kuno";
            runeRing.transform.SetParent(root.transform, false);
            runeRing.transform.localPosition = new Vector3(0f, 1.48f, 0f);
            runeRing.transform.localScale = new Vector3(1.48f, 0.05f, 1.48f);
            Object.DestroyImmediate(runeRing.GetComponent<Collider>());
            runeRing.GetComponent<MeshRenderer>().sharedMaterial = runeMat;

            // Hamparan gumpalan lumut ribuan tahun di sudut-sudut & pinggiran batu kuno
            (Vector3 pos, Vector3 scale, Vector3 rot)[] mossPatches =
            {
                (new Vector3( 0.62f, 1.66f,  0.22f), new Vector3(0.68f, 0.16f, 0.55f), new Vector3(6f, 25f, -10f)),
                (new Vector3(-0.55f, 1.64f, -0.34f), new Vector3(0.62f, 0.14f, 0.52f), new Vector3(-8f, 110f, 8f)),
                (new Vector3( 0.18f, 1.65f, -0.60f), new Vector3(0.58f, 0.13f, 0.44f), new Vector3(10f, -40f, 5f)),
                (new Vector3( 1.05f, 0.74f,  0.45f), new Vector3(0.85f, 0.22f, 0.68f), new Vector3(8f, 40f, -12f)),
                (new Vector3(-1.10f, 0.72f, -0.38f), new Vector3(0.92f, 0.20f, 0.72f), new Vector3(-6f, 15f, 10f)),
                (new Vector3( 0.45f, 0.36f,  1.45f), new Vector3(1.10f, 0.22f, 0.80f), new Vector3(12f, -20f, 0f)),
                (new Vector3(-1.35f, 0.36f,  0.85f), new Vector3(0.95f, 0.24f, 0.78f), new Vector3(5f, 70f, 8f)),
            };
            for (int i = 0; i < mossPatches.Length; i++)
            {
                GameObject moss = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                moss.name = $"Lumut_Kuno_{i + 1:00}";
                moss.transform.SetParent(root.transform, false);
                moss.transform.localPosition = mossPatches[i].pos;
                moss.transform.localScale = mossPatches[i].scale;
                moss.transform.localRotation = Quaternion.Euler(mossPatches[i].rot);
                Object.DestroyImmediate(moss.GetComponent<Collider>());
                moss.GetComponent<MeshRenderer>().sharedMaterial = mossMat;
            }

            // 4 batu monolit miring kuno kecil mengelilingi altar
            GameObject rockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Models/Environment/SM_CozyRock_01.fbx");
            if (rockPrefab != null)
            {
                Vector3[] rockOffsets =
                {
                    new Vector3( 1.85f, 0.10f,  0.95f),
                    new Vector3(-1.85f, 0.10f,  0.85f),
                    new Vector3( 1.65f, 0.10f, -1.25f),
                    new Vector3(-1.70f, 0.10f, -1.15f),
                };
                for (int r = 0; r < rockOffsets.Length; r++)
                {
                    GameObject rock = (GameObject)PrefabUtility.InstantiatePrefab(rockPrefab, root.transform);
                    rock.name = $"BatuReruntuhan_Kuno_{r + 1:00}";
                    rock.transform.localPosition = rockOffsets[r];
                    rock.transform.localRotation = Quaternion.Euler(8f * (r % 2 == 0 ? 1 : -1), r * 85f, 10f);
                    rock.transform.localScale = Vector3.one * 0.75f;
                    foreach (Renderer rend in rock.GetComponentsInChildren<Renderer>()) rend.sharedMaterial = stoneMat;
                }
            }

            // Letakkan Serpihan Ingatan Rahasia mengambang tepat di atas puncak Altar Batu Kuno!
            if (secretShard != null)
            {
                Undo.RecordObject(secretShard.transform, "Pindah Serpihan Ingatan ke Atas Altar Kuno");
                secretShard.transform.position = altarPos + new Vector3(0f, 2.35f, 0f);
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Debug.Log($"[{nameof(OrganicIslandUpgrader)}] Altar Batu Kuno Berlumut berhasil dibangun di Pulau Rahasia & Secret_MemoryFragment ditempatkan di atasnya!");
        }

        private static void SaveOrReplaceMeshAsset(Mesh mesh, string path)
        {
            Mesh old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
        }

        private static void CreateAltarPiece(Transform parent, string name, Mesh mesh, Vector3 localPos, float yaw, Material mat0, Material mat1)
        {
            GameObject piece = new GameObject(name);
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = localPos;
            piece.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            MeshFilter mf = piece.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = piece.AddComponent<MeshRenderer>();
            mr.sharedMaterials = new Material[] { mat0, mat1 };
            MeshCollider mc = piece.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
        }

        private static Material GetOrCreateSimpleMat(string path, Color color, float smoothness, bool emissive, Color emissionColor)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (emissive)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emissionColor);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        [MenuItem("Pulau Kabut/Ganti Batu Pijakan Rawa Jadi Pilar Batu")]
        public static void ReplaceSwampStonesWithStonePillars()
        {
            if (!Directory.Exists(MeshFolder))
            {
                Directory.CreateDirectory(MeshFolder);
                AssetDatabase.Refresh();
            }

            // Buat 1 aset mesh Pilar Batu segi-8 Cozy Low-Poly (puncak datar tepat di Y=0, kolom kokoh menancap ke Y=-3.2)
            string pillarAssetPath = $"{MeshFolder}/Mesh_StonePillar_Swamp.asset";
            Mesh existingPillar = AssetDatabase.LoadAssetAtPath<Mesh>(pillarAssetPath);
            if (existingPillar != null) AssetDatabase.DeleteAsset(pillarAssetPath);
            Mesh pillarMesh = GenerateStonePillarMesh("Mesh_StonePillar_Swamp", topRadius: 1.05f, shaftRadius: 0.88f, capThickness: 0.28f, totalHeight: 3.4f);
            AssetDatabase.CreateAsset(pillarMesh, pillarAssetPath);
            AssetDatabase.SaveAssets();

            Material stoneLitMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_SwampStoneLit.mat")
                ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_CliffRock.mat");
            Material stoneShaftMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_CliffRock.mat")
                ?? stoneLitMat;

            int replaced = 0;

            // 1. Ganti semua FogSteppingCap di 11_Grounded_Swamp_Trails (SwampWest_RootStone_01..04 & SwampEast_RootStone_01..04)
            CrumblingSteppingStone[] crumblingStones = Object.FindObjectsByType<CrumblingSteppingStone>();
            for (int i = 0; i < crumblingStones.Length; i++)
            {
                GameObject cap = crumblingStones[i].gameObject;

                // Nonaktifkan visual lama (StepStone_TopVisual) & hapus collider anak yang tidak perlu
                for (int c = cap.transform.childCount - 1; c >= 0; c--)
                {
                    Undo.DestroyObjectImmediate(cap.transform.GetChild(c).gameObject);
                }

                // Pasang mesh Pilar Batu langsung pada FogSteppingCap dengan puncak rata & 1 MeshCollider presisi
                MeshFilter mf = cap.GetComponent<MeshFilter>();
                if (mf == null) mf = Undo.AddComponent<MeshFilter>(cap);
                mf.sharedMesh = pillarMesh;

                MeshRenderer mr = cap.GetComponent<MeshRenderer>();
                if (mr == null) mr = Undo.AddComponent<MeshRenderer>(cap);
                mr.enabled = true;
                mr.sharedMaterials = new Material[] { stoneLitMat, stoneShaftMat };

                // Normalisasi skala agar proporsi pilar batu seragam & datar sempurna
                cap.transform.localScale = new Vector3(1.15f, 1.0f, 1.15f);

                // Ganti BoxCollider lama dengan 1 MeshCollider tunggal mengikuti Pilar Batu persis
                BoxCollider oldBox = cap.GetComponent<BoxCollider>();
                if (oldBox != null) Undo.DestroyObjectImmediate(oldBox);
                MeshCollider mc = cap.GetComponent<MeshCollider>();
                if (mc == null) mc = Undo.AddComponent<MeshCollider>(cap);
                mc.sharedMesh = pillarMesh;

                // Sambungkan ulang referensi CrumblingSteppingStone & FogRevealable ke collider/renderer pilar baru
                SerializedObject soCrumble = new SerializedObject(crumblingStones[i]);
                soCrumble.FindProperty("standCollider").objectReferenceValue = mc;
                soCrumble.FindProperty("targetRenderer").objectReferenceValue = mr;
                soCrumble.ApplyModifiedPropertiesWithoutUndo();

                FogRevealable reveal = cap.GetComponent<FogRevealable>();
                if (reveal != null)
                {
                    SerializedObject soReveal = new SerializedObject(reveal);
                    soReveal.FindProperty("targetCollider").objectReferenceValue = mc;
                    soReveal.FindProperty("targetRenderer").objectReferenceValue = mr;
                    soReveal.ApplyModifiedPropertiesWithoutUndo();
                }

                replaced++;
            }

            // 2. Ganti juga JejakBatu_01..06 (jalur Pulau Rahasia) menjadi Pilar Batu yang sama
            Transform[] all = Object.FindObjectsByType<Transform>();
            for (int i = 0; i < all.Length; i++)
            {
                Transform t = all[i];
                if (t == null || !t.name.StartsWith("JejakBatu_")) continue;

                // Bersihkan reef base lama agar diganti batang pilar batu menyatu
                Transform oldBase = t.Find("Grounded_ReefBase");
                if (oldBase != null) Undo.DestroyObjectImmediate(oldBase.gameObject);

                MeshFilter mf = t.GetComponent<MeshFilter>();
                if (mf != null) mf.sharedMesh = pillarMesh;

                MeshRenderer mr = t.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterials = new Material[] { stoneLitMat, stoneShaftMat };

                BoxCollider oldBox = t.GetComponent<BoxCollider>();
                if (oldBox != null) Undo.DestroyObjectImmediate(oldBox);
                MeshCollider mc = t.GetComponent<MeshCollider>();
                if (mc == null) mc = Undo.AddComponent<MeshCollider>(t.gameObject);
                mc.sharedMesh = pillarMesh;

                FogRevealable reveal = t.GetComponent<FogRevealable>();
                if (reveal != null)
                {
                    SerializedObject soReveal = new SerializedObject(reveal);
                    soReveal.FindProperty("targetCollider").objectReferenceValue = mc;
                    soReveal.FindProperty("targetRenderer").objectReferenceValue = mr;
                    soReveal.ApplyModifiedPropertiesWithoutUndo();
                }

                replaced++;
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Debug.Log($"[{nameof(OrganicIslandUpgrader)}] Berhasil mengganti {replaced} batu pijakan menjadi Pilar Batu segi-8 kokoh!");
        }

        private static Mesh GenerateStonePillarMesh(string meshName, float topRadius, float shaftRadius, float capThickness, float totalHeight)
        {
            const int sides = 8;
            List<Vector3> verts = new List<Vector3>();
            List<int> capTris = new List<int>();
            List<int> shaftTris = new List<int>();

            Vector2[] capRing = new Vector2[sides];
            Vector2[] shaftRing = new Vector2[sides];
            Vector2[] baseRing = new Vector2[sides];

            for (int i = 0; i < sides; i++)
            {
                float ang = (i / (float)sides) * Mathf.PI * 2f + Mathf.PI / sides;
                float c = Mathf.Cos(ang);
                float s = Mathf.Sin(ang);
                capRing[i] = new Vector2(c * topRadius, s * topRadius);
                shaftRing[i] = new Vector2(c * shaftRadius, s * shaftRadius);
                baseRing[i] = new Vector2(c * (shaftRadius * 1.12f), s * (shaftRadius * 1.12f));
            }

            float yTop = 0f;
            float yCapBot = -capThickness;
            float yBot = -totalHeight;

            // Submesh 0: Permukaan puncak rata & bibir kepala pilar (terang/batu ukir)
            Vector3 centerTop = new Vector3(0f, yTop, 0f);
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                int idx = verts.Count;
                verts.Add(centerTop);
                verts.Add(new Vector3(capRing[next].x, yTop, capRing[next].y));
                verts.Add(new Vector3(capRing[i].x, yTop, capRing[i].y));
                capTris.Add(idx);
                capTris.Add(idx + 1);
                capTris.Add(idx + 2);

                AddFlatQuad(verts, capTris,
                    new Vector3(capRing[i].x, yTop, capRing[i].y),
                    new Vector3(capRing[next].x, yTop, capRing[next].y),
                    new Vector3(capRing[next].x, yCapBot, capRing[next].y),
                    new Vector3(capRing[i].x, yCapBot, capRing[i].y));

                // Lekukan bawah kepala pilar ke batang pilar
                AddFlatQuad(verts, shaftTris,
                    new Vector3(capRing[i].x, yCapBot, capRing[i].y),
                    new Vector3(capRing[next].x, yCapBot, capRing[next].y),
                    new Vector3(shaftRing[next].x, yCapBot - 0.12f, shaftRing[next].y),
                    new Vector3(shaftRing[i].x, yCapBot - 0.12f, shaftRing[i].y));

                // Submesh 1: Batang pilar batu kokoh menancap ke dasar rawa
                AddFlatQuad(verts, shaftTris,
                    new Vector3(shaftRing[i].x, yCapBot - 0.12f, shaftRing[i].y),
                    new Vector3(shaftRing[next].x, yCapBot - 0.12f, shaftRing[next].y),
                    new Vector3(baseRing[next].x, yBot, baseRing[next].y),
                    new Vector3(baseRing[i].x, yBot, baseRing[i].y));
            }

            Mesh mesh = new Mesh
            {
                name = meshName,
                subMeshCount = 2
            };
            mesh.SetVertices(verts);
            mesh.SetTriangles(capTris, 0);
            mesh.SetTriangles(shaftTris, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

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
