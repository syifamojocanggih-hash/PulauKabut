using PulauKabut.Lantern;
using PulauKabut.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PulauKabut.Core.Editor
{
    /// <summary>
    /// Memperbaiki seluruh bug tembus objek (batu, pohon, semak, pilar gerbang, rumah, tiang lampu)
    /// di scene aktif dengan memasang Collider padat pada mesh anak yang valid,
    /// serta menutup celah kosong di tepi Gerbang Utara Desa Pelita menuju pulau tungku pertama.
    /// </summary>
    public static class FixSceneCollidersAndGaps
    {
        [MenuItem("Pulau Kabut/Perbaiki Semua Collider & Celah Gerbang")]
        public static void FixAllInActiveScene()
        {
            int meshCollidersAdded = 0;
            int brokenCollidersRemoved = 0;
            int treeCollidersAdded = 0;
            int bushCollidersAdded = 0;
            int lampCollidersAdded = 0;

            Transform[] allTransforms = Object.FindObjectsByType<Transform>();

            for (int i = 0; i < allTransforms.Length; i++)
            {
                Transform t = allTransforms[i];
                if (t == null) continue;
                GameObject go = t.gameObject;

                // Lewati objek pemain, UI, kamera, trigger zona, atau objek interaktif khusus
                if (IsExcludedHierarchy(t)) continue;

                // 1. Bersihkan MeshCollider rusak (sharedMesh == null pada parent kosong)
                MeshCollider mc = go.GetComponent<MeshCollider>();
                if (mc != null && mc.sharedMesh == null)
                {
                    MeshFilter ownMf = go.GetComponent<MeshFilter>();
                    if (ownMf != null && ownMf.sharedMesh != null)
                    {
                        mc.sharedMesh = ownMf.sharedMesh;
                    }
                    else
                    {
                        Undo.DestroyObjectImmediate(mc);
                        brokenCollidersRemoved++;
                    }
                }

                string lowerName = go.name.ToLowerInvariant();

                // 2. Pohon Pinus / Pohon Bakau -> MeshCollider persis mengikuti batang + seluruh kerucut daun
                if (IsTreeRoot(go, lowerName))
                {
                    // Hapus CapsuleCollider batang lama yang terlalu sempit (bikin kepala masuk ke daun)
                    CapsuleCollider oldTreeCap = go.GetComponent<CapsuleCollider>();
                    if (oldTreeCap != null) Undo.DestroyObjectImmediate(oldTreeCap);

                    MeshFilter[] treeFilters = go.GetComponentsInChildren<MeshFilter>(false);
                    for (int f = 0; f < treeFilters.Length; f++)
                    {
                        MeshFilter mf = treeFilters[f];
                        if (mf == null || mf.sharedMesh == null) continue;
                        if (!HasOwnSolidCollider(mf.gameObject))
                        {
                            MeshCollider newMc = Undo.AddComponent<MeshCollider>(mf.gameObject);
                            newMc.sharedMesh = mf.sharedMesh;
                            treeCollidersAdded++;
                        }
                    }
                    continue;
                }

                // 3. Semak low-poly besar -> SphereCollider halus di inti semak agar tidak tembus
                if (IsBushRoot(go, lowerName))
                {
                    if (!HasSolidColliderInHierarchy(go))
                    {
                        SphereCollider sc = Undo.AddComponent<SphereCollider>(go);
                        Bounds b = CalculateRendererBounds(go);
                        if (b.size.sqrMagnitude > 0.01f)
                        {
                            Vector3 localCenter = go.transform.InverseTransformPoint(b.center);
                            float avgScale = (Mathf.Abs(go.transform.lossyScale.x) + Mathf.Abs(go.transform.lossyScale.z)) * 0.5f;
                            float worldRadius = Mathf.Max(b.size.x, b.size.z) * 0.36f;
                            sc.center = localCenter;
                            sc.radius = Mathf.Clamp(worldRadius / Mathf.Max(0.01f, avgScale), 0.25f, 1.2f);
                        }
                        else
                        {
                            sc.center = new Vector3(0f, 0.5f, 0f);
                            sc.radius = 0.55f;
                        }
                        bushCollidersAdded++;
                    }
                    continue;
                }

                // 4. Tiang Lampu -> CapsuleCollider ramping pada tiang
                if (IsLampPostRoot(go, lowerName))
                {
                    if (!HasSolidColliderInHierarchy(go))
                    {
                        CapsuleCollider cc = Undo.AddComponent<CapsuleCollider>(go);
                        cc.center = new Vector3(0f, 1.5f, 0f);
                        cc.height = 3.2f;
                        cc.radius = 0.22f;
                        lampCollidersAdded++;
                    }
                    continue;
                }

                // 5. Batu, Gerbang/Pilar, Rumah/Gubuk, Dermaga, Perahu, Menara, Pagar -> MeshCollider di tiap child mesh
                if (IsSolidMeshProp(go, lowerName))
                {
                    MeshFilter[] filters = go.GetComponentsInChildren<MeshFilter>(false);
                    for (int f = 0; f < filters.Length; f++)
                    {
                        MeshFilter mf = filters[f];
                        if (mf == null || mf.sharedMesh == null) continue;
                        if (mf.GetComponent<FogRevealable>() != null) continue;

                        string childLower = mf.gameObject.name.ToLowerInvariant();
                        if (childLower.Contains("grass") || childLower.Contains("rumput") || childLower.Contains("flower") || childLower.Contains("bunga"))
                            continue;

                        if (!HasOwnSolidCollider(mf.gameObject))
                        {
                            MeshCollider newMc = Undo.AddComponent<MeshCollider>(mf.gameObject);
                            newMc.sharedMesh = mf.sharedMesh;
                            meshCollidersAdded++;
                        }
                    }
                }
            }

            // 6. Bersihkan double-collider pada batu pijakan (StepStone_TopVisual) & batu setapak dekoratif (Entrance_StepStone)
            int dupStepRemoved = CleanupDuplicateSteppingStoneColliders();

            // 6b. Haluskan pinggir kiri-kanan tanjakan pintu masuk Desa Pelita (Entrance_EarthRampCore) agar tidak ada dinding vertikal
            bool entranceRampFixed = SmoothEntranceEarthRamp();

            // 7. Tutup kolong bawah pulau SM_CozyIsland agar pemain tidak bisa berenang masuk/nyangkut di bawah pulau
            int underhangFixed = EnsureIslandUnderhangBlockers();

            // 8. Hapus jembatan kayu/ramp kotak lama, ganti dengan tepian pulau alami & pastikan material air rawa benar
            CleanupOldArtificialBridges();
            int naturalShores = EnsureNaturalSwampShores();
            string waterMatName = EnsureSwampWaterMaterialAssigned();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

            Debug.Log($"[{nameof(FixSceneCollidersAndGaps)}] Selesai! " +
                      $"MeshCollider +{meshCollidersAdded}, BrokenRemoved -{brokenCollidersRemoved}, DupStepRemoved -{dupStepRemoved}, EntranceRampFixed={entranceRampFixed}, UnderhangFixed={underhangFixed}, " +
                      $"TreeCollider +{treeCollidersAdded}, BushCollider +{bushCollidersAdded}, " +
                      $"LampCollider +{lampCollidersAdded}, NaturalShores={naturalShores}, SwampWaterMat={waterMatName}");
        }

        private static int CleanupDuplicateSteppingStoneColliders()
        {
            int fixedCount = 0;
            Transform[] all = Object.FindObjectsByType<Transform>();
            for (int i = 0; i < all.Length; i++)
            {
                Transform t = all[i];
                if (t == null) continue;
                string lower = t.name.ToLowerInvariant();

                // 1. Hapus MeshCollider ganda pada StepStone_TopVisual & batu setapak dekoratif Entrance_StepStone_01..07
                if (lower == "stepstone_topvisual" || lower.StartsWith("entrance_stepstone"))
                {
                    Collider[] cols = t.GetComponents<Collider>();
                    for (int c = 0; c < cols.Length; c++)
                    {
                        Undo.DestroyObjectImmediate(cols[c]);
                        fixedCount++;
                    }
                    continue;
                }
            }
            return fixedCount;
        }

        private static bool SmoothEntranceEarthRamp()
        {
            GameObject rampObj = GameObject.Find("Entrance_EarthRampCore");
            if (rampObj == null) return false;

            MeshFilter mf = rampObj.GetComponent<MeshFilter>();
            if (mf == null) return false;

            // Buat mesh trapesium landai di kiri-kanan (x: -0.5..+0.5 di atas, melebar jadi -0.82..+0.82 di bawah)
            // sehingga tidak ada sudut vertikal 90 derajat yang menghalangi langkah menyamping!
            const string meshPath = "Assets/_Project/Art/Models/Environment/OrganicIslands/Mesh_BeveledEntranceRamp.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing != null) AssetDatabase.DeleteAsset(meshPath);

            Mesh m = new Mesh { name = "Mesh_BeveledEntranceRamp" };
            Vector3[] v =
            {
                // Atas (rata y = +0.5, lebar -0.5..+0.5)
                new Vector3(-0.50f,  0.50f, -0.50f), // 0
                new Vector3( 0.50f,  0.50f, -0.50f), // 1
                new Vector3( 0.50f,  0.50f,  0.50f), // 2
                new Vector3(-0.50f,  0.50f,  0.50f), // 3
                // Bawah (lebar melebar ke samping & depan-belakang supaya sisi kiri/kanan miring landai!)
                new Vector3(-0.92f, -0.50f, -0.62f), // 4
                new Vector3( 0.92f, -0.50f, -0.62f), // 5
                new Vector3( 0.92f, -0.50f,  0.62f), // 6
                new Vector3(-0.92f, -0.50f,  0.62f), // 7
            };
            int[] tris =
            {
                // Atas
                0, 3, 2,  0, 2, 1,
                // Kiri (landai)
                0, 4, 7,  0, 7, 3,
                // Kanan (landai)
                1, 2, 6,  1, 6, 5,
                // Depan (-Z)
                0, 1, 5,  0, 5, 4,
                // Belakang (+Z)
                3, 7, 6,  3, 6, 2,
                // Bawah
                4, 5, 6,  4, 6, 7
            };
            m.vertices = v;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();

            AssetDatabase.CreateAsset(m, meshPath);
            AssetDatabase.SaveAssets();

            Undo.RecordObject(mf, "Haluskan Tanjakan Pintu Masuk");
            mf.sharedMesh = m;

            MeshCollider mc = rampObj.GetComponent<MeshCollider>();
            if (mc == null) mc = Undo.AddComponent<MeshCollider>(rampObj);
            mc.sharedMesh = m;

            return true;
        }

        private static int EnsureIslandUnderhangBlockers()
        {
            int count = 0;
            Material mudMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_SwampMud.mat")
                ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_CliffRock.mat");

            Transform[] all = Object.FindObjectsByType<Transform>();
            for (int i = 0; i < all.Length; i++)
            {
                Transform t = all[i];
                if (t == null) continue;

                // Deteksi instance SM_CozyIsland_Small / SM_CozyIsland_Large (berdasar nama atau prefab source)
                string lower = t.name.ToLowerInvariant();
                bool isCozyIsland =
                    lower.Contains("cozyisland") || lower.Contains("cozy_island") ||
                    lower.Contains("pulaupenghubung") || lower.Contains("pulau_dermaga") ||
                    lower.Contains("pulau_pos") || lower.Contains("pulau_reruntuhan") ||
                    lower.Contains("pulau_rahasia") || lower.Contains("w1_swampisland") ||
                    lower.Contains("island_");

                if (!isCozyIsland) continue;
                // Hindari memproses anak dari pulau yang sudah diproses
                if (t.parent != null && (t.parent.name.ToLowerInvariant().Contains("island") || t.parent.name.ToLowerInvariant().Contains("pulau_")))
                    continue;

                Bounds b = CalculateRendererBounds(t.gameObject);
                if (b.size.x < 3f || b.size.z < 3f) continue;

                const string blockerName = "Island_UnderhangBlocker";
                Transform oldBlocker = t.Find(blockerName);
                if (oldBlocker != null) Undo.DestroyObjectImmediate(oldBlocker.gameObject);

                // Hanya pasang penutup kolong pada pulau yang benar-benar berada di permukaan air (bukan teras bukit tinggi seperti PulauRahasia_Puncak!)
                if (b.min.y > 2.2f || lower.Contains("puncak") || lower.Contains("terastengah")) continue;

                // Pasang fondasi silinder padat tepat di bawah bibir rumput hingga dasar air
                // supaya bagian kolong yang mengerucut tertutup rapat (pemain tidak bisa nyelip ke bawah pulau!)
                GameObject blocker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                blocker.name = blockerName;
                blocker.transform.SetParent(t, true);

                float topY = b.max.y - 0.35f;
                float bottomY = Mathf.Min(b.min.y - 1.2f, -1.5f);
                float height = Mathf.Max(2.0f, topY - bottomY);
                float diamX = b.size.x * 0.88f;
                float diamZ = b.size.z * 0.88f;

                blocker.transform.position = new Vector3(b.center.x, bottomY + height * 0.5f, b.center.z);
                blocker.transform.rotation = Quaternion.identity;
                // Set world-equivalent scale
                Vector3 parentLossy = t.lossyScale;
                blocker.transform.localScale = new Vector3(
                    diamX / Mathf.Max(0.01f, Mathf.Abs(parentLossy.x)),
                    (height * 0.5f) / Mathf.Max(0.01f, Mathf.Abs(parentLossy.y)),
                    diamZ / Mathf.Max(0.01f, Mathf.Abs(parentLossy.z)));

                // Ganti CapsuleCollider bawaan silinder dengan MeshCollider silinder yang presisi
                Collider oldCol = blocker.GetComponent<Collider>();
                if (oldCol != null) Object.DestroyImmediate(oldCol);
                blocker.AddComponent<MeshCollider>();

                if (mudMat != null)
                {
                    blocker.GetComponent<MeshRenderer>().sharedMaterial = mudMat;
                }

                Undo.RegisterCreatedObjectUndo(blocker, "Tambah Fondasi Kolong Pulau");
                count++;
            }

            return count;
        }

        private static void CleanupOldArtificialBridges()
        {
            string[] toRemove = { "Bridge_GerbangUtara_DesaPelita", "Swamp_Shore_ExitRamps" };
            for (int i = 0; i < toRemove.Length; i++)
            {
                GameObject oldObj = GameObject.Find(toRemove[i]);
                if (oldObj != null) Undo.DestroyObjectImmediate(oldObj);
            }
        }

        private static int EnsureNaturalSwampShores()
        {
            const string rootName = "Swamp_Natural_ShoreShelves";
            GameObject existing = GameObject.Find(rootName);
            if (existing != null) Undo.DestroyObjectImmediate(existing);

            GameObject root = new GameObject(rootName);
            Undo.RegisterCreatedObjectUndo(root, "Bangun Tepian Pulau Alami Rawa");

            GameObject smallIslandPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Models/Environment/SM_CozyIsland_Small.fbx");
            GameObject stonePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Models/Environment/SM_CozySteppingStone.fbx");
            Material rootMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_MangroveRoot.mat");

            int count = 0;

            // 1. 2 tepian pulau dangkal alami di kiri & kanan tepi utara Desa Pelita (terbenam sebagian di air rawa)
            // Pemain yang berenang bisa naik mulus ke bibir pulau ini tanpa ramp kotak buatan
            (string name, Vector3 pos, float yaw, Vector3 scale)[] shoreIslets =
            {
                ("TepianPulau_DesaUtara_Barat", new Vector3(-9.5f, -0.35f, -31.8f), 25f, new Vector3(0.68f, 0.72f, 0.58f)),
                ("TepianPulau_DesaUtara_Timur", new Vector3( 9.5f, -0.35f, -31.8f), -35f, new Vector3(0.68f, 0.72f, 0.58f)),
            };

            if (smallIslandPrefab != null)
            {
                for (int i = 0; i < shoreIslets.Length; i++)
                {
                    var s = shoreIslets[i];
                    GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(smallIslandPrefab, root.transform);
                    inst.name = s.name;
                    inst.transform.position = s.pos;
                    inst.transform.rotation = Quaternion.Euler(0f, s.yaw, 0f);
                    inst.transform.localScale = s.scale;
                    AddChildMeshColliders(inst);
                    count++;
                }
            }

            // 2. 1 batu pijakan alami rendah di tepi celah Gerbang Utara (tetap perlu lompat, bukan jembatan rata)
            if (stonePrefab != null)
            {
                GameObject stone = (GameObject)PrefabUtility.InstantiatePrefab(stonePrefab, root.transform);
                stone.name = "BatuPijakan_GerbangUtara";
                stone.transform.position = new Vector3(-0.8f, 1.55f, -30.5f);
                stone.transform.rotation = Quaternion.Euler(0f, 18f, 0f);
                stone.transform.localScale = new Vector3(1.45f, 1.0f, 1.45f);
                AddChildMeshColliders(stone);

                GameObject baseCyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                baseCyl.name = "GroundedBase";
                baseCyl.transform.SetParent(stone.transform, false);
                baseCyl.transform.localPosition = new Vector3(0f, -0.85f, 0f);
                baseCyl.transform.localScale = new Vector3(0.65f, 0.85f, 0.65f);
                Object.DestroyImmediate(baseCyl.GetComponent<Collider>());
                if (rootMat != null) baseCyl.GetComponent<MeshRenderer>().sharedMaterial = rootMat;
                count++;
            }

            return count;
        }

        private static string EnsureSwampWaterMaterialAssigned()
        {
            GameObject waterObj = GameObject.Find("Rawa_WaterSurface");
            Material swampMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_SwampWater.mat");
            if (waterObj == null || swampMat == null)
            {
                return "not_found";
            }

            Renderer rend = waterObj.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.sharedMaterial = swampMat;
                return rend.sharedMaterial.name;
            }
            return "no_renderer";
        }

        private static void AddChildMeshColliders(GameObject root)
        {
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                if (filters[i].sharedMesh != null && filters[i].GetComponent<Collider>() == null)
                {
                    filters[i].gameObject.AddComponent<MeshCollider>();
                }
            }
        }

        private static bool IsExcludedHierarchy(Transform t)
        {
            Transform cur = t;
            while (cur != null)
            {
                if (cur.GetComponent<PlayerController>() != null) return true;
                if (cur.GetComponent<IInteractable>() != null) return true;
                if (cur.GetComponent<LightShardPickup>() != null) return true;
                if (cur.GetComponent<SwampWaterZone>() != null) return true;
                if (cur.GetComponent<SwampMudZone>() != null) return true;
                if (cur.GetComponent<CheckpointZone>() != null) return true;
                if (cur.GetComponent<FallRespawnZone>() != null) return true;
                if (cur.GetComponent<FireflyAmbient>() != null) return true;

                string n = cur.name.ToLowerInvariant();
                if (n.Contains("player") || n.Contains("kunang") || n.Contains("water") || n.Contains("cloud") ||
                    n.Contains("grass") || n.Contains("rumput") || n.Contains("mushroom") || n.Contains("jamur") ||
                    n.Contains("banner") || n.Contains("canvas") || n.Contains("camera"))
                {
                    return true;
                }
                cur = cur.parent;
            }
            return false;
        }

        private static bool IsTreeRoot(GameObject go, string lowerName)
        {
            if (go.transform.parent != null && IsTreeRoot(go.transform.parent.gameObject, go.transform.parent.name.ToLowerInvariant()))
                return false;
            return lowerName.Contains("pinetree") || lowerName.Contains("pohon") || lowerName.StartsWith("tree_") || lowerName.Contains("mangrovetree");
        }

        private static bool IsBushRoot(GameObject go, string lowerName)
        {
            if (go.transform.parent != null && IsBushRoot(go.transform.parent.gameObject, go.transform.parent.name.ToLowerInvariant()))
                return false;
            return lowerName.Contains("bush") || lowerName.Contains("semak");
        }

        private static bool IsLampPostRoot(GameObject go, string lowerName)
        {
            if (go.transform.parent != null && IsLampPostRoot(go.transform.parent.gameObject, go.transform.parent.name.ToLowerInvariant()))
                return false;
            return lowerName.Contains("lamppost") || lowerName.Contains("lampu_");
        }

        private static bool IsSolidMeshProp(GameObject go, string lowerName)
        {
            // Hindari menjalankan ganda pada child yang parent-nya sudah diproses sebagai prop solid
            if (go.transform.parent != null && IsSolidMeshProp(go.transform.parent.gameObject, go.transform.parent.name.ToLowerInvariant()))
                return false;

            // Jangan tambah MeshCollider anak pada StepStone_TopVisual, batu setapak dekoratif Entrance_StepStone, atau batu pijakan yang sudah punya BoxCollider/FogRevealable
            if (lowerName == "stepstone_topvisual" || lowerName.StartsWith("entrance_stepstone") || lowerName.Contains("fogsteppingcap") ||
                ((lowerName.Contains("jejakbatu") || lowerName.Contains("stepstone") || lowerName.Contains("steppingstone")) &&
                go.GetComponent<BoxCollider>() != null))
            {
                return false;
            }

            return lowerName.Contains("rock") || lowerName.Contains("karang") || lowerName.Contains("batu") ||
                   lowerName.Contains("arch") || lowerName.Contains("gerbang") || lowerName.Contains("pillar") ||
                   lowerName.Contains("hut") || lowerName.Contains("house") || lowerName.Contains("rumah") || lowerName.Contains("gubuk") ||
                   lowerName.Contains("pier") || lowerName.Contains("dermaga") || lowerName.Contains("boat") || lowerName.Contains("perahu") ||
                   lowerName.Contains("tower") || lowerName.Contains("altar") || lowerName.Contains("fence") || lowerName.Contains("pagar") ||
                   lowerName.Contains("stone") || lowerName.Contains("cliff") || lowerName.Contains("tebing");
        }

        private static bool HasSolidColliderInHierarchy(GameObject go)
        {
            Collider[] cols = go.GetComponentsInChildren<Collider>(false);
            for (int i = 0; i < cols.Length; i++)
            {
                if (!cols[i].isTrigger)
                {
                    if (cols[i] is MeshCollider mc && mc.sharedMesh == null) continue;
                    return true;
                }
            }
            return false;
        }

        private static bool HasOwnSolidCollider(GameObject go)
        {
            Collider[] cols = go.GetComponents<Collider>();
            for (int i = 0; i < cols.Length; i++)
            {
                if (!cols[i].isTrigger)
                {
                    if (cols[i] is MeshCollider mc && mc.sharedMesh == null) continue;
                    return true;
                }
            }
            return false;
        }

        private static Bounds CalculateRendererBounds(GameObject go)
        {
            Renderer[] rends = go.GetComponentsInChildren<Renderer>(false);
            if (rends.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++)
            {
                b.Encapsulate(rends[i].bounds);
            }
            return b;
        }
    }
}
