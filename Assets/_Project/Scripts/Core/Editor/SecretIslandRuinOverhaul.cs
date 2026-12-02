using PulauKabut.Dialog;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PulauKabut.Core.Editor
{
    /// <summary>
    /// Overhaul lengkap Pulau Rahasia di Zone_Mangrove:
    /// 1. Menghapus seluruh Island_UnderhangBlocker silinder coklat yang menutupi pulau.
    /// 2. Menambahkan reruntuhan jembatan batu putus (tampil dari awal sebelum tuas ditarik).
    /// 3. Mengubah jembatan di dalam Jembatan_Rahasia_Pivot menjadi Jembatan Kayu Tua Berlumut
    ///    dengan 12 lilin padam yang otomatis menyala saat pemain melintasinya (BridgeCandleAutoLight).
    /// 4. Memecah siluet bulat pulau dengan karang & membangun Reruntuhan Kuil Batu Kuno Berlumut
    ///    melingkari altar (inspirasi konsep kuil kuno) + 8 kelelawar terbang (BatSwarmAmbient).
    /// </summary>
    public static class SecretIslandRuinOverhaul
    {
        [MenuItem("Pulau Kabut/Overhaul Pulau Rahasia (Reruntuhan Kuno, Kelelawar, Jembatan Kayu Berlumut & Lilin)")]
        public static void RunOverhaulInActiveScene()
        {
            // 1. Bersihkan SEMUA Island_UnderhangBlocker yang bikin silinder coklat raksasa
            int removedBlockers = RemoveAllUnderhangBlockers();

            GameObject secretRoot = GameObject.Find("--- PULAU RAHASIA & SHORTCUT ---");
            if (secretRoot == null)
            {
                Debug.LogWarning($"[{nameof(SecretIslandRuinOverhaul)}] '--- PULAU RAHASIA & SHORTCUT ---' tidak ditemukan di scene aktif.");
                return;
            }

            Material ancientStoneMat = GetOrCreateMat(
                "Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_AncientStone.mat",
                new Color(0.30f, 0.34f, 0.34f, 1f), 0.14f, false, Color.black);
            Material mossMat = GetOrCreateMat(
                "Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_AncientMoss.mat",
                new Color(0.22f, 0.42f, 0.19f, 1f), 0.10f, false, Color.black);
            Material weatheredWoodMat = GetOrCreateMat(
                "Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_WeatheredWood.mat",
                new Color(0.22f, 0.21f, 0.17f, 1f), 0.12f, false, Color.black);
            Material batMat = GetOrCreateMat(
                "Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_BatDark.mat",
                new Color(0.11f, 0.11f, 0.13f, 1f), 0.18f, false, Color.black);
            Material candleWaxMat = GetOrCreateMat(
                "Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_CandleWax.mat",
                new Color(0.82f, 0.77f, 0.64f, 1f), 0.22f, false, Color.black);
            Material candleFlameMat = GetOrCreateMat(
                "Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_CandleFlame.mat",
                new Color(1.0f, 0.78f, 0.30f, 1f), 0.5f, true, new Color(1.0f, 0.68f, 0.20f, 1f) * 3.0f);

            // 1b. Sembunyikan 01B_TapakBatu_PulauRahasia agar jalur penyeberangan benar-benar kosong sebelum tuas ditarik!
            Transform oldTapak = secretRoot.transform.Find("01B_TapakBatu_PulauRahasia");
            if (oldTapak != null)
            {
                Undo.RecordObject(oldTapak.gameObject, "Sembunyikan Tapak Batu Lama Pulau Rahasia");
                oldTapak.gameObject.SetActive(false);
            }

            // 2. Bangun Jembatan Batu Rusak (terlihat dari awal) & Jembatan Kayu Tua Berlumut + 12 Lilin (muncul saat tuas ditarik)
            int candleCount = BuildRuinedStoneAndMossyWoodBridge(
                secretRoot.transform, ancientStoneMat, mossMat, weatheredWoodMat, candleWaxMat, candleFlameMat);

            // 2b. Perjelas visual Tuas_Jembatan_Rahasia agar mencolok & langsung terlihat di dermaga
            EnhanceBridgeLeverVisual(secretRoot.transform, ancientStoneMat, weatheredWoodMat, candleFlameMat);

            // 2c. Geser batu karang & pohon yang menembus papan kayu Dermaga_Tuas_Rahasia ke tepi rumput kiri/kanan
            ClearObstructionsOnSecretPier(secretRoot.transform);

            // 3. Pecah bentuk bulat pulau & bangun Reruntuhan Kuil Batu Kuno Berlumut + 8 Kelelawar
            int batCount = BuildAncientRuinColonnadeAndBats(secretRoot.transform, ancientStoneMat, mossMat, batMat);

            // 4. Tambah NPC Penjaga di pinggir Altar Rahasia (otomatis jadi roh & terbang saat Serpihan diambil) + pastikan Serpihan di tengah altar
            EnsureSecretAltarNpcAndShard(secretRoot.transform);

            // 5. Tambah Zona Badai Mencekam (hujan miring, langit gelap, & kilatan petir) khusus sekitar Pulau Rahasia
            BuildSecretIslandStorm(secretRoot.transform);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

            Debug.Log($"[{nameof(SecretIslandRuinOverhaul)}] Selesai! UnderhangBlockers dihapus={removedBlockers}, Lilin Jembatan={candleCount}, Kelelawar={batCount}.");
        }

        private static int RemoveAllUnderhangBlockers()
        {
            int count = 0;
            Transform[] all = Object.FindObjectsByType<Transform>();
            for (int i = all.Length - 1; i >= 0; i--)
            {
                if (all[i] != null && all[i].name == "Island_UnderhangBlocker")
                {
                    Undo.DestroyObjectImmediate(all[i].gameObject);
                    count++;
                }
            }
            return count;
        }

        private static int BuildRuinedStoneAndMossyWoodBridge(
            Transform secretRoot,
            Material stoneMat,
            Material mossMat,
            Material woodMat,
            Material waxMat,
            Material flameMat)
        {
            Transform bridgeSection = secretRoot.Find("01_Petunjuk_Dan_Jembatan_Tuas");
            if (bridgeSection == null) return 0;

            Transform pivot = bridgeSection.Find("Jembatan_Rahasia_Pivot");
            if (pivot == null) return 0;

            // Estimasi panjang jembatan dari collider atau skala jembatan yang ada (default ~44m lokal +Z)
            float bridgeLength = 42f;
            Transform existingBridge = pivot.Find("Jembatan_Menuju_PulauRahasia");
            BoxCollider walkCol = null;
            if (existingBridge != null)
            {
                walkCol = existingBridge.GetComponent<BoxCollider>();
                if (walkCol != null && walkCol.size.z > 5f)
                {
                    bridgeLength = walkCol.size.z * Mathf.Abs(existingBridge.localScale.z);
                }
                else if (existingBridge.localScale.z > 5f)
                {
                    bridgeLength = existingBridge.localScale.z;
                }
            }

            // A. Jembatan Batu Rusak (selalu terlihat sebelum tuas ditarik — di luar pivot!)
            const string ruinedName = "JembatanBatu_Rusak_Reruntuhan";
            Transform oldRuined = bridgeSection.Find(ruinedName);
            if (oldRuined != null) Undo.DestroyObjectImmediate(oldRuined.gameObject);

            GameObject ruinedRoot = new GameObject(ruinedName);
            ruinedRoot.transform.SetParent(bridgeSection, false);
            ruinedRoot.transform.localPosition = pivot.localPosition;
            ruinedRoot.transform.localRotation = pivot.localRotation;
            Undo.RegisterCreatedObjectUndo(ruinedRoot, "Bangun Jembatan Batu Rusak");

            // Pangkal batu rusak di ujung luar dermaga (tidak menutupi tuas) & di ujung Pulau Rahasia
            BuildBrokenStoneAbutment(ruinedRoot.transform, "PangkalBatu_Rusak_Awal", 2.4f, stoneMat, mossMat);
            BuildBrokenStoneAbutment(ruinedRoot.transform, "PangkalBatu_Rusak_Ujung", bridgeLength - 1.0f, stoneMat, mossMat);

            // 3 sisa pilar batu patah berlumut menyembul dari air di tengah jalur jembatan
            float[] brokenPillarZs = { bridgeLength * 0.25f, bridgeLength * 0.52f, bridgeLength * 0.77f };
            for (int i = 0; i < brokenPillarZs.Length; i++)
            {
                float z = brokenPillarZs[i];
                for (int side = -1; side <= 1; side += 2)
                {
                    GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    pillar.name = $"PilarBatu_Patah_{i + 1}_{side}";
                    pillar.transform.SetParent(ruinedRoot.transform, false);
                    float h = 1.6f + ((i + (side > 0 ? 1 : 0)) % 3) * 0.35f;
                    pillar.transform.localPosition = new Vector3(side * 1.95f, -1.1f + h * 0.35f, z);
                    pillar.transform.localRotation = Quaternion.Euler(side * 6f, i * 25f, side * -5f);
                    pillar.transform.localScale = new Vector3(0.68f, h, 0.68f);
                    pillar.GetComponent<MeshRenderer>().sharedMaterial = stoneMat;
                    Object.DestroyImmediate(pillar.GetComponent<Collider>());

                    GameObject moss = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    moss.transform.SetParent(pillar.transform, false);
                    moss.transform.localPosition = new Vector3(0f, 0.85f, 0f);
                    moss.transform.localScale = new Vector3(1.1f, 0.28f, 1.1f);
                    moss.GetComponent<MeshRenderer>().sharedMaterial = mossMat;
                    Object.DestroyImmediate(moss.GetComponent<Collider>());
                }
            }

            // B. Jembatan Kayu Tua Berlumut + 12 Lilin Mati Otomatis Menyala (di dalam Jembatan_Rahasia_Pivot!)
            // Sembunyikan visual lama di dalam Jembatan_Menuju_PulauRahasia tanpa menghapus walkCol-nya
            if (existingBridge != null)
            {
                for (int c = existingBridge.childCount - 1; c >= 0; c--)
                {
                    Undo.DestroyObjectImmediate(existingBridge.GetChild(c).gameObject);
                }
                MeshRenderer oldMr = existingBridge.GetComponent<MeshRenderer>();
                if (oldMr != null) oldMr.enabled = false;
            }

            const string mossyBridgeName = "Jembatan_KayuTua_Berlumut";
            Transform oldMossy = pivot.Find(mossyBridgeName);
            if (oldMossy != null) Undo.DestroyObjectImmediate(oldMossy.gameObject);

            GameObject mossyRoot = new GameObject(mossyBridgeName);
            mossyRoot.transform.SetParent(pivot, false);
            mossyRoot.transform.localPosition = Vector3.zero;
            // Miringkan menanjak halus ke atas (-1.45 derajat di sumbu X lokal agar ujung +Z naik ~1.05m mendarat rata di atas rumput Pulau Rahasia!)
            float slopePitchDeg = -1.45f;
            mossyRoot.transform.localRotation = Quaternion.Euler(slopePitchDeg, 0f, 0f);
            Undo.RegisterCreatedObjectUndo(mossyRoot, "Bangun Jembatan Kayu Tua Berlumut");

            // Nonaktifkan BoxCollider lama (yang posisinya lebih rendah dari papan baru) & buat BoxCollider presisi sejajar atas papan!
            if (walkCol != null)
            {
                walkCol.enabled = false;
                Undo.DestroyObjectImmediate(walkCol);
            }

            BoxCollider exactWalkCol = mossyRoot.AddComponent<BoxCollider>();
            // Papan kayu berada di y=0 dengan ketebalan 0.14 (puncak atas di y = +0.07f),
            // jadi center.y = -0.075 + halfHeight(0.15) = +0.075f -> kaki menapak persis di atas papan!
            exactWalkCol.center = new Vector3(0f, -0.075f, bridgeLength * 0.5f);
            exactWalkCol.size = new Vector3(3.2f, 0.30f, bridgeLength);

            // Sambungkan exactWalkCol ke ShortcutBridge.bridgeWalkCollider
            Transform leverT = bridgeSection.Find("Tuas_Jembatan_Rahasia");
            if (leverT != null)
            {
                ShortcutBridge sb = leverT.GetComponent<ShortcutBridge>();
                if (sb != null)
                {
                    SerializedObject sbSo = new SerializedObject(sb);
                    SerializedProperty colProp = sbSo.FindProperty("bridgeWalkCollider");
                    if (colProp != null)
                    {
                        colProp.objectReferenceValue = exactWalkCol;
                        sbSo.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
            }

            // 2 Balok gelagar besar di bawah papan memanjang dari awal sampai ujung jembatan
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject girder = GameObject.CreatePrimitive(PrimitiveType.Cube);
                girder.name = side < 0 ? "BalokGelagar_Kiri" : "BalokGelagar_Kanan";
                girder.transform.SetParent(mossyRoot.transform, false);
                girder.transform.localPosition = new Vector3(side * 1.18f, -0.14f, bridgeLength * 0.5f);
                girder.transform.localScale = new Vector3(0.28f, 0.28f, bridgeLength);
                girder.GetComponent<MeshRenderer>().sharedMaterial = woodMat;
                Object.DestroyImmediate(girder.GetComponent<Collider>());
            }

            // Papan-papan kayu tua berlumut RAPAT (celah tipis ~5 cm saja, kokoh & estetik!)
            float plankSpacing = 0.58f;
            int plankCount = Mathf.Max(24, Mathf.RoundToInt(bridgeLength / plankSpacing));
            float stepZ = bridgeLength / plankCount;
            float plankDepth = stepZ * 0.91f;

            for (int i = 0; i < plankCount; i++)
            {
                float z = (i + 0.5f) * stepZ;
                float tiltZ = Mathf.Sin(i * 1.9f) * 1.1f;
                float yaw = Mathf.Cos(i * 2.3f) * 1.2f;
                float widthVar = 3.25f + (i % 3) * 0.10f;

                GameObject plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plank.name = $"PapanKayuTua_{i + 1:00}";
                plank.transform.SetParent(mossyRoot.transform, false);
                plank.transform.localPosition = new Vector3(Mathf.Sin(i * 1.1f) * 0.03f, (i % 2) * 0.015f, z);
                plank.transform.localRotation = Quaternion.Euler(0f, yaw, tiltZ);
                plank.transform.localScale = new Vector3(widthVar, 0.14f, plankDepth);
                plank.GetComponent<MeshRenderer>().sharedMaterial = woodMat;
                Object.DestroyImmediate(plank.GetComponent<Collider>());

                // Tambah lumut hijau tua di tepi sebagian papan kayu
                if (i % 4 == 0 || i % 7 == 0)
                {
                    GameObject moss = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    moss.name = "LumutPapan";
                    moss.transform.SetParent(plank.transform, false);
                    float side = (i % 2 == 0) ? 0.40f : -0.40f;
                    moss.transform.localPosition = new Vector3(side, 0.42f, 0f);
                    moss.transform.localScale = new Vector3(0.22f, 0.65f, 0.78f);
                    moss.GetComponent<MeshRenderer>().sharedMaterial = mossMat;
                    Object.DestroyImmediate(moss.GetComponent<Collider>());
                }
            }

            // Tiang pancang menancap ke air + 12 Lilin Mati (6 kiri, 6 kanan) tanpa pagar atas agar bersih & tidak bablas ke halaman pulau
            int postPairs = Mathf.Max(7, Mathf.RoundToInt(bridgeLength / 5.5f));
            int candlesBuilt = 0;
            for (int p = 0; p < postPairs; p++)
            {
                float t = (p + 0.5f) / postPairs;
                float z = t * bridgeLength;

                for (int side = -1; side <= 1; side += 2)
                {
                    // Tiang pancang tebal menancap jauh ke bawah air (jembatan terlihat kokoh berdiri di laut)
                    GameObject piling = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    piling.name = $"TiangPancangAir_{p + 1}_{side}";
                    piling.transform.SetParent(mossyRoot.transform, false);
                    piling.transform.localPosition = new Vector3(side * 1.50f, -1.55f, z);
                    piling.transform.localScale = new Vector3(0.24f, 1.50f, 0.24f);
                    piling.GetComponent<MeshRenderer>().sharedMaterial = woodMat;
                    Object.DestroyImmediate(piling.GetComponent<Collider>());

                    // Pasang Lilin Mati di pinggir papan kayu (maks. 12 lilin merata, berhenti sebelum halaman rumput pulau)
                    if (candlesBuilt < 12 && t < 0.86f && (postPairs <= 6 || p % Mathf.Max(1, postPairs / 6) == 0))
                    {
                        candlesBuilt++;
                        CreateBridgeCandle(
                            mossyRoot.transform,
                            $"Lilin_Jembatan_{candlesBuilt:00}",
                            new Vector3(side * 1.38f, 0.08f, z),
                            waxMat,
                            flameMat);
                    }
                }
            }

            // Lis pinggir dek rendah (tanpa pagar tinggi)
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject curb = GameObject.CreatePrimitive(PrimitiveType.Cube);
                curb.name = side < 0 ? "LisDek_Kiri" : "LisDek_Kanan";
                curb.transform.SetParent(mossyRoot.transform, false);
                curb.transform.localPosition = new Vector3(side * 1.54f, 0.08f, bridgeLength * 0.5f);
                curb.transform.localScale = new Vector3(0.14f, 0.12f, bridgeLength);
                curb.GetComponent<MeshRenderer>().sharedMaterial = woodMat;
                Object.DestroyImmediate(curb.GetComponent<Collider>());
            }

            return candlesBuilt;
        }

        private static void EnhanceBridgeLeverVisual(Transform secretRoot, Material stoneMat, Material woodMat, Material glowMat)
        {
            Transform bridgeSection = secretRoot.Find("01_Petunjuk_Dan_Jembatan_Tuas");
            if (bridgeSection == null) return;
            Transform lever = bridgeSection.Find("Tuas_Jembatan_Rahasia");
            if (lever == null) return;

            // Sembunyikan mesh primitif lama di objek Tuas_Jembatan_Rahasia agar tidak tumpang tindih
            MeshRenderer parentMr = lever.GetComponent<MeshRenderer>();
            if (parentMr != null) parentMr.enabled = false;

            const string visualName = "Visual_TuasJelas";
            Transform oldVis = lever.Find(visualName);
            if (oldVis != null) Undo.DestroyObjectImmediate(oldVis.gameObject);

            GameObject visRoot = new GameObject(visualName);
            visRoot.transform.SetParent(lever, false);
            visRoot.transform.localPosition = new Vector3(0f, -0.35f, 0f);
            // Kompensasi lossyScale induk supaya ukuran tuas 1:1 dunia nyata (setinggi pinggang ~0.95m, bukan tiang bendera!)
            Vector3 ls = lever.lossyScale;
            visRoot.transform.localScale = new Vector3(
                1f / Mathf.Max(0.05f, Mathf.Abs(ls.x)),
                1f / Mathf.Max(0.05f, Mathf.Abs(ls.y)),
                1f / Mathf.Max(0.05f, Mathf.Abs(ls.z)));
            Undo.RegisterCreatedObjectUndo(visRoot, "Perjelas Visual Tuas Jembatan");

            // Alas batu kuno kokoh rendah di lantai dermaga
            GameObject pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "AlasBatu_Tuas";
            pedestal.transform.SetParent(visRoot.transform, false);
            pedestal.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            pedestal.transform.localScale = new Vector3(0.68f, 0.22f, 0.68f);
            pedestal.GetComponent<MeshRenderer>().sharedMaterial = stoneMat;
            Object.DestroyImmediate(pedestal.GetComponent<Collider>());

            // Pivot gagang tuas di atas alas (ikut berputar turun saat QTE!)
            GameObject handlePivot = new GameObject("Gagang_Tuas_Pivot");
            handlePivot.transform.SetParent(visRoot.transform, false);
            handlePivot.transform.localPosition = new Vector3(0f, 0.36f, 0f);
            handlePivot.transform.localRotation = Quaternion.Euler(-24f, 0f, 0f);

            GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            handle.name = "Gagang_Tuas";
            handle.transform.SetParent(handlePivot.transform, false);
            handle.transform.localPosition = new Vector3(0f, 0.36f, 0f);
            handle.transform.localScale = new Vector3(0.09f, 0.36f, 0.09f);
            handle.GetComponent<MeshRenderer>().sharedMaterial = woodMat;
            Object.DestroyImmediate(handle.GetComponent<Collider>());

            // Bola kristal emas kompak di ujung gagang (setinggi pinggang karakter ~1.05m)
            GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "Kristal_UjungTuas";
            orb.transform.SetParent(handlePivot.transform, false);
            orb.transform.localPosition = new Vector3(0f, 0.74f, 0f);
            orb.transform.localScale = new Vector3(0.22f, 0.22f, 0.22f);
            orb.GetComponent<MeshRenderer>().sharedMaterial = glowMat;
            Object.DestroyImmediate(orb.GetComponent<Collider>());

            GameObject lightObj = new GameObject("LeverBeaconLight");
            lightObj.transform.SetParent(handlePivot.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0.84f, 0f);
            Light l = lightObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1.0f, 0.80f, 0.35f, 1f);
            l.range = 7.5f;
            l.intensity = 3.2f;
            l.shadows = LightShadows.None;

            // Sambungkan leverHandlePivot & set QTE 2 tahap (E -> W -> S lalu mash [A]!) di ShortcutBridge
            ShortcutBridge sb = lever.GetComponent<ShortcutBridge>();
            if (sb != null)
            {
                SerializedObject so = new SerializedObject(sb);
                SerializedProperty pivotProp = so.FindProperty("leverHandlePivot");
                if (pivotProp != null) pivotProp.objectReferenceValue = handlePivot.transform;
                SerializedProperty seqProp = so.FindProperty("keySequence");
                if (seqProp != null)
                {
                    seqProp.arraySize = 3;
                    seqProp.GetArrayElementAtIndex(0).intValue = (int)UnityEngine.InputSystem.Key.E;
                    seqProp.GetArrayElementAtIndex(1).intValue = (int)UnityEngine.InputSystem.Key.W;
                    seqProp.GetArrayElementAtIndex(2).intValue = (int)UnityEngine.InputSystem.Key.S;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void ClearObstructionsOnSecretPier(Transform secretRoot)
        {
            Transform bridgeSection = secretRoot.Find("01_Petunjuk_Dan_Jembatan_Tuas");
            if (bridgeSection == null) return;

            Transform pier = bridgeSection.Find("Dermaga_Tuas_Rahasia");
            if (pier == null) return;

            // Hitung bounds dunia dermaga (diperlebar sedikit agar batu/pohon benar-benar keluar dari papan kayu)
            Bounds pierBounds = new Bounds(pier.position, new Vector3(6.2f, 4.0f, 5.2f));
            Renderer[] pierRends = pier.GetComponentsInChildren<Renderer>(false);
            if (pierRends.Length > 0)
            {
                pierBounds = pierRends[0].bounds;
                for (int i = 1; i < pierRends.Length; i++) pierBounds.Encapsulate(pierRends[i].bounds);
                pierBounds.Expand(new Vector3(0.6f, 2.5f, 0.6f));
            }

            // Geser setiap batu atau pohon yang menembus papan dermaga ke samping utara/selatan (sumbu Z dunia) menjauh dari dermaga
            Transform[] all = Object.FindObjectsByType<Transform>();
            int moved = 0;
            for (int i = 0; i < all.Length; i++)
            {
                Transform t = all[i];
                if (t == null || t == pier || t.IsChildOf(pier)) continue;

                string lower = t.name.ToLowerInvariant();
                bool isRockOrTree =
                    lower.Contains("karang_penyamaran") || lower.Contains("pohon_penyamaran") ||
                    lower.StartsWith("sm_cozyrock") || lower.StartsWith("sm_cozypinetree") ||
                    lower.Contains("desa_rock") || lower.Contains("desa_tree") || lower.Contains("desa_pine") ||
                    (lower.Contains("rock") && !lower.Contains("cliff")) || lower.Contains("pinetree");

                if (!isRockOrTree) continue;
                // Hanya proses root objek prop (bukan child submesh-nya)
                if (t.parent != null && (t.parent.name.ToLowerInvariant().Contains("rock") || t.parent.name.ToLowerInvariant().Contains("tree") || t.parent.name.ToLowerInvariant().Contains("karang") || t.parent.name.ToLowerInvariant().Contains("pohon")))
                    continue;

                Renderer[] objRends = t.GetComponentsInChildren<Renderer>(false);
                if (objRends.Length == 0) continue;
                Bounds objBounds = objRends[0].bounds;
                for (int r = 1; r < objRends.Length; r++) objBounds.Encapsulate(objRends[r].bounds);

                if (pierBounds.Intersects(objBounds))
                {
                    Undo.RecordObject(t, "Geser Batu/Pohon dari Dermaga Rahasia");
                    // Dorong keluar ke sisi utara atau selatan dermaga agar mesh-nya benar-benar tidak menyentuh papan kayu
                    float dirZ = (objBounds.center.z >= pierBounds.center.z) ? 1f : -1f;
                    float targetZ = pierBounds.center.z + dirZ * (pierBounds.extents.z + objBounds.extents.z + 0.8f);
                    t.position = new Vector3(t.position.x, t.position.y, targetZ);
                    moved++;
                }
            }

            if (moved > 0)
            {
                Debug.Log($"[{nameof(SecretIslandRuinOverhaul)}] Menggeser {moved} batu/pohon yang menembus papan Dermaga_Tuas_Rahasia.");
            }
        }

        private static void BuildBrokenStoneAbutment(Transform parent, string name, float localZ, Material stoneMat, Material mossMat)
        {
            GameObject group = new GameObject(name);
            group.transform.SetParent(parent, false);
            group.transform.localPosition = new Vector3(0f, 0f, localZ);

            // Bongkahan batu jembatan patah
            GameObject slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.transform.SetParent(group.transform, false);
            slab.transform.localPosition = new Vector3(0f, -0.18f, 0f);
            slab.transform.localScale = new Vector3(3.6f, 0.65f, 2.2f);
            slab.GetComponent<MeshRenderer>().sharedMaterial = stoneMat;

            // 2 pilar gerbang batu patah di kiri & kanan pangkal jembatan
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                post.transform.SetParent(group.transform, false);
                post.transform.localPosition = new Vector3(side * 1.85f, 0.75f, 0f);
                post.transform.localRotation = Quaternion.Euler(side * 4f, 0f, side * -7f);
                post.transform.localScale = new Vector3(0.75f, side > 0 ? 1.15f : 0.85f, 0.75f);
                post.GetComponent<MeshRenderer>().sharedMaterial = stoneMat;

                GameObject moss = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                moss.transform.SetParent(post.transform, false);
                moss.transform.localPosition = new Vector3(0f, 0.92f, 0f);
                moss.transform.localScale = new Vector3(1.1f, 0.3f, 1.1f);
                moss.GetComponent<MeshRenderer>().sharedMaterial = mossMat;
                Object.DestroyImmediate(moss.GetComponent<Collider>());
            }
        }

        private static void CreateBridgeCandle(Transform parent, string name, Vector3 localPos, Material waxMat, Material flameMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            // Batang lilin utama + lilin kecil pendamping
            GameObject wax = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wax.name = "BatangLilin";
            wax.transform.SetParent(root.transform, false);
            wax.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            wax.transform.localScale = new Vector3(0.16f, 0.22f, 0.16f);
            wax.GetComponent<MeshRenderer>().sharedMaterial = waxMat;
            Object.DestroyImmediate(wax.GetComponent<Collider>());

            GameObject waxSmall = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            waxSmall.name = "BatangLilinKecil";
            waxSmall.transform.SetParent(root.transform, false);
            waxSmall.transform.localPosition = new Vector3(0.13f, 0.13f, -0.06f);
            waxSmall.transform.localScale = new Vector3(0.11f, 0.13f, 0.11f);
            waxSmall.GetComponent<MeshRenderer>().sharedMaterial = waxMat;
            Object.DestroyImmediate(waxSmall.GetComponent<Collider>());

            // Api lilin (awalnya mati, dinyalakan otomatis oleh BridgeCandleAutoLight)
            GameObject flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flame.name = "ApiLilin";
            flame.transform.SetParent(root.transform, false);
            flame.transform.localPosition = new Vector3(0f, 0.48f, 0f);
            flame.transform.localScale = new Vector3(0.10f, 0.18f, 0.10f);
            flame.GetComponent<MeshRenderer>().sharedMaterial = flameMat;
            Object.DestroyImmediate(flame.GetComponent<Collider>());

            GameObject lightObj = new GameObject("CandleLight");
            lightObj.transform.SetParent(root.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            Light l = lightObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1.0f, 0.72f, 0.30f, 1f);
            l.range = 7.5f;
            l.intensity = 2.6f;
            l.shadows = LightShadows.None;
            l.enabled = false;

            BridgeCandleAutoLight comp = root.AddComponent<BridgeCandleAutoLight>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("flameVisual").objectReferenceValue = flame;
            so.FindProperty("candleLight").objectReferenceValue = l;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static int BuildAncientRuinColonnadeAndBats(Transform secretRoot, Material stoneMat, Material mossMat, Material batMat)
        {
            Transform islandRoot = secretRoot.Find("02_Pulau_Rahasia");
            if (islandRoot == null) return 0;

            // A. Pecah siluet bulat pulau dengan batu karang kuno di keliling pinggir pulau
            const string rockRingName = "Karang_PecahSiluet_PulauRahasia";
            Transform oldRockRing = islandRoot.Find(rockRingName);
            if (oldRockRing != null) Undo.DestroyObjectImmediate(oldRockRing.gameObject);

            GameObject rockRing = new GameObject(rockRingName);
            rockRing.transform.SetParent(islandRoot, false);
            Undo.RegisterCreatedObjectUndo(rockRing, "Pecah Siluet Bulat Pulau Rahasia");

            GameObject rock01 = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Models/Environment/SM_CozyRock_01.fbx");
            GameObject rock02 = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Models/Environment/SM_CozyRock_02.fbx");
            if (rock01 != null && rock02 != null)
            {
                for (int i = 0; i < 10; i++)
                {
                    float ang = (i / 10f) * Mathf.PI * 2f + 0.35f;
                    // Sisakan celah jalan masuk jembatan di sisi selatan-timur
                    if (Mathf.Abs(Mathf.Sin(ang) + 1f) < 0.25f) continue;

                    float rad = 14.2f + (i % 3) * 1.4f;
                    GameObject prefab = (i % 2 == 0) ? rock01 : rock02;
                    GameObject r = (GameObject)PrefabUtility.InstantiatePrefab(prefab, rockRing.transform);
                    r.name = $"Karang_TepiRahasia_{i + 1:00}";
                    r.transform.localPosition = new Vector3(Mathf.Cos(ang) * rad, 1.4f + (i % 2) * 0.5f, Mathf.Sin(ang) * rad);
                    r.transform.localRotation = Quaternion.Euler(0f, i * 47f, (i % 2 == 0 ? 1 : -1) * 8f);
                    r.transform.localScale = Vector3.one * (2.6f + (i % 3) * 0.9f);
                    foreach (Renderer rend in r.GetComponentsInChildren<Renderer>()) rend.sharedMaterial = stoneMat;
                }
            }

            // B. Reruntuhan Kuil Batu Kuno Berlumut melingkari Altar di Puncak Pulau Rahasia (inspirasi gambar 1)
            Transform altar = islandRoot.Find("Altar_BatuKuno_Berlumut");
            Transform peak = islandRoot.Find("PulauRahasia_Puncak");
            Vector3 ruinCenter = altar != null
                ? altar.localPosition
                : (peak != null ? peak.localPosition + new Vector3(0.3f, 0.2f, -0.8f) : new Vector3(-4.2f, 6.6f, 12.6f));

            const string ruinName = "Reruntuhan_KuilBatu_Kuno";
            Transform oldRuin = islandRoot.Find(ruinName);
            if (oldRuin != null) Undo.DestroyObjectImmediate(oldRuin.gameObject);

            GameObject ruinRoot = new GameObject(ruinName);
            ruinRoot.transform.SetParent(islandRoot, false);
            ruinRoot.transform.localPosition = ruinCenter;
            Undo.RegisterCreatedObjectUndo(ruinRoot, "Bangun Reruntuhan Kuil Batu Kuno");

            const int pillarCount = 8;
            float ringRadius = 3.85f;
            Vector3[] pillarTops = new Vector3[pillarCount];
            float[] pillarHeights = { 4.2f, 4.3f, 2.1f, 4.1f, 4.2f, 4.3f, 1.8f, 3.9f }; // sebagian patah seperti konsep!

            for (int i = 0; i < pillarCount; i++)
            {
                // Biarkan 1 celah depan terbuka sebagai pintu masuk tangga menuju altar
                if (i == 6) continue;

                float ang = (i / (float)pillarCount) * Mathf.PI * 2f;
                float x = Mathf.Cos(ang) * ringRadius;
                float z = Mathf.Sin(ang) * ringRadius;
                float h = pillarHeights[i];

                GameObject col = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                col.name = $"Pilar_KuilKuno_{i + 1:00}";
                col.transform.SetParent(ruinRoot.transform, false);
                col.transform.localPosition = new Vector3(x, h * 0.5f, z);
                col.transform.localRotation = Quaternion.Euler(Mathf.Sin(i * 1.7f) * 3.5f, 0f, Mathf.Cos(i * 2.1f) * 3.5f);
                col.transform.localScale = new Vector3(0.72f, h * 0.5f, 0.72f);
                col.GetComponent<MeshRenderer>().sharedMaterial = stoneMat;
                pillarTops[i] = new Vector3(x, h, z);

                // Lumut tua di puncak & badan pilar
                GameObject mossTop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                mossTop.transform.SetParent(col.transform, false);
                mossTop.transform.localPosition = new Vector3(0.15f, 0.96f, 0f);
                mossTop.transform.localScale = new Vector3(1.15f, 0.20f, 1.05f);
                mossTop.GetComponent<MeshRenderer>().sharedMaterial = mossMat;
                Object.DestroyImmediate(mossTop.GetComponent<Collider>());
            }

            // Balok batu lengkungan atas (lintel) yang masih tersisa menghubungkan pilar-pilar utuh
            int[][] lintelPairs = { new[] { 0, 1 }, new[] { 3, 4 }, new[] { 4, 5 }, new[] { 7, 0 } };
            for (int l = 0; l < lintelPairs.Length; l++)
            {
                Vector3 a = pillarTops[lintelPairs[l][0]];
                Vector3 b = pillarTops[lintelPairs[l][1]];
                Vector3 mid = (a + b) * 0.5f;
                Vector3 dir = b - a;
                float len = dir.magnitude;

                GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
                beam.name = $"BalokLengkungan_Kuno_{l + 1:00}";
                beam.transform.SetParent(ruinRoot.transform, false);
                beam.transform.localPosition = mid + Vector3.up * 0.25f;
                beam.transform.localRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                beam.transform.localScale = new Vector3(0.82f, 0.65f, len + 0.5f);
                beam.GetComponent<MeshRenderer>().sharedMaterial = stoneMat;

                GameObject beamMoss = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                beamMoss.transform.SetParent(beam.transform, false);
                beamMoss.transform.localPosition = new Vector3(0f, 0.55f, 0.1f);
                beamMoss.transform.localScale = new Vector3(1.05f, 0.55f, 0.55f);
                beamMoss.GetComponent<MeshRenderer>().sharedMaterial = mossMat;
                Object.DestroyImmediate(beamMoss.GetComponent<Collider>());
            }

            // Potongan pilar batu tumbang berlumut di samping reruntuhan
            GameObject fallen = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            fallen.name = "PilarTumbang_Berlumut";
            fallen.transform.SetParent(ruinRoot.transform, false);
            fallen.transform.localPosition = new Vector3(4.6f, 0.35f, -2.4f);
            fallen.transform.localRotation = Quaternion.Euler(86f, 38f, 0f);
            fallen.transform.localScale = new Vector3(0.68f, 1.35f, 0.68f);
            fallen.GetComponent<MeshRenderer>().sharedMaterial = stoneMat;

            GameObject fallenMoss = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            fallenMoss.transform.SetParent(fallen.transform, false);
            fallenMoss.transform.localPosition = new Vector3(0.4f, 0.2f, 0f);
            fallenMoss.transform.localScale = new Vector3(0.65f, 0.85f, 0.95f);
            fallenMoss.GetComponent<MeshRenderer>().sharedMaterial = mossMat;
            Object.DestroyImmediate(fallenMoss.GetComponent<Collider>());

            // C. Gerombolan 8 Kelelawar terbang melingkar di atas reruntuhan kuil batu!
            const string batsName = "BatSwarm_PulauRahasia";
            Transform oldBats = islandRoot.Find(batsName);
            if (oldBats != null) Undo.DestroyObjectImmediate(oldBats.gameObject);

            GameObject batsRoot = new GameObject(batsName);
            batsRoot.transform.SetParent(islandRoot, false);
            batsRoot.transform.localPosition = ruinCenter + new Vector3(0f, 5.2f, 0f);
            Undo.RegisterCreatedObjectUndo(batsRoot, "Tambah Kelelawar Pulau Rahasia");

            const int batCount = 8;
            for (int b = 0; b < batCount; b++)
            {
                CreateLowPolyBat(batsRoot.transform, $"Kelelawar_{b + 1:00}", b, batMat);
            }

            return batCount;
        }

        private static void EnsureSecretAltarNpcAndShard(Transform secretRoot)
        {
            Transform islandRoot = secretRoot.Find("02_Pulau_Rahasia");
            if (islandRoot == null) return;

            Transform altar = islandRoot.Find("Altar_BatuKuno_Berlumut");
            Transform peak = islandRoot.Find("PulauRahasia_Puncak");
            Vector3 altarWorldPos = altar != null
                ? altar.position
                : (peak != null ? peak.position + new Vector3(0.3f, 0.0f, -0.8f) : islandRoot.position + new Vector3(-4.2f, 6.6f, 12.6f));

            // 1. Pastikan Serpihan Ingatan (Secret_MemoryFragment) tepat di tengah atas Altar Batu Kuno
            GameObject shard = GameObject.Find("Secret_MemoryFragment");
            if (shard != null)
            {
                Undo.RecordObject(shard.transform, "Posisikan Serpihan di Tengah Altar");
                shard.transform.position = altarWorldPos + new Vector3(0f, 2.30f, 0f);
            }

            // 2. Buat/muat DialogData untuk NPC Penjaga Altar Rahasia
            const string dialogPath = "Assets/_Project/Dialog/Dialog_PenjagaAltarRahasia.asset";
            DialogData dialog = AssetDatabase.LoadAssetAtPath<DialogData>(dialogPath);
            if (dialog == null)
            {
                dialog = ScriptableObject.CreateInstance<DialogData>();
                AssetDatabase.CreateAsset(dialog, dialogPath);
            }
            SerializedObject dso = new SerializedObject(dialog);
            dso.FindProperty("speakerName").stringValue = "Ki Penjaga";
            SerializedProperty linesProp = dso.FindProperty("lines");
            string[] lines =
            {
                "Sudah bertahun-tahun tak ada yang berhasil menarik tuas jembatan tua itu hingga sampai ke sini...",
                "Kuil batu berlumut ini telah berdiri lebih dari seribu tahun, menjaga ingatan lama Pulau Kabut.",
                "Lihatlah ke tengah altar kuno di sampingku — Serpihan Ingatan itu menunggumu untuk mengambilnya."
            };
            linesProp.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++)
            {
                linesProp.GetArrayElementAtIndex(i).stringValue = lines[i];
            }
            dso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(dialog);

            // 3. Tempatkan NPC Ki Penjaga di pinggir Altar Batu Kuno menghadap ke arah tangga kedatangan pemain
            const string npcName = "NPC_PenjagaAltar_Rahasia";
            Transform oldNpc = islandRoot.Find(npcName);
            if (oldNpc != null) Undo.DestroyObjectImmediate(oldNpc.gameObject);

            GameObject npcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Models/Characters/SM_NPC_Villager.fbx");
            GameObject npcObj = npcPrefab != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(npcPrefab, islandRoot)
                : GameObject.CreatePrimitive(PrimitiveType.Capsule);
            npcObj.name = npcName;
            npcObj.transform.position = altarWorldPos + new Vector3(2.25f, 0.15f, -1.15f);
            // Menghadap ke arah tangga/pemain (keluar dari altar) agar tidak membelakangi pemain
            Vector3 lookOut = (npcObj.transform.position - altarWorldPos);
            lookOut.y = 0f;
            npcObj.transform.rotation = lookOut.sqrMagnitude > 0.01f
                ? Quaternion.LookRotation(lookOut.normalized, Vector3.up)
                : Quaternion.identity;
            Undo.RegisterCreatedObjectUndo(npcObj, "Tambah NPC Penjaga Altar Rahasia");

            // 4. Ratakan & majukan sedikit ujung anak tangga atas Pulau Rahasia agar tidak mentok bibir rumput saat loncat/naik
            Transform peakStep4 = islandRoot.Find("Tangga_Puncak_04");
            if (peakStep4 != null)
            {
                Undo.RecordObject(peakStep4, "Rapikan Tangga Puncak 04");
                peakStep4.localPosition = new Vector3(-4.1f, 6.22f, 8.45f);
                peakStep4.localScale = new Vector3(2.3f, 1.4f, 2.3f);
            }
            Transform terasStep4 = islandRoot.Find("Tangga_Teras_04");
            if (terasStep4 != null)
            {
                Undo.RecordObject(terasStep4, "Rapikan Tangga Teras 04");
                terasStep4.localPosition = new Vector3(-1.8f, 3.95f, -1.6f);
                terasStep4.localScale = new Vector3(2.3f, 1.4f, 2.3f);
            }

            // 5. Pindahkan Menara_Rahasia KELUAR dari lingkaran altar & perbesar ukurannya (0.62 -> 1.15) agar megah & tidak menumpuk altar!
            Transform tower = islandRoot.Find("Menara_Rahasia");
            if (tower != null)
            {
                Undo.RecordObject(tower, "Pindahkan & Perbesar Menara Rahasia");
                tower.localPosition = new Vector3(-11.2f, 4.45f, 11.8f);
                tower.localRotation = Quaternion.Euler(0f, 38f, 0f);
                tower.localScale = Vector3.one * 1.15f;
            }

            Material npcMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_NpcNyai.mat");
            if (npcMat != null)
            {
                foreach (Renderer r in npcObj.GetComponentsInChildren<Renderer>()) r.sharedMaterial = npcMat;
            }

            CapsuleCollider col = npcObj.GetComponent<CapsuleCollider>();
            if (col == null) col = npcObj.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.radius = 0.55f;
            col.height = 1.9f;

            NpcInteractable interact = npcObj.AddComponent<NpcInteractable>();
            SerializedObject nso = new SerializedObject(interact);
            nso.FindProperty("promptText").stringValue = "Bicara dengan Ki Penjaga";
            nso.FindProperty("dialogData").objectReferenceValue = dialog;
            nso.FindProperty("useFadeTransition").boolValue = false;
            nso.ApplyModifiedPropertiesWithoutUndo();

            // Pasang skrip transformasi menjadi roh & terbang menghilang saat Secret_MemoryFragment diambil
            npcObj.AddComponent<SpiritGuardianAscension>();
        }

        private static void BuildSecretIslandStorm(Transform secretRoot)
        {
            Transform islandRoot = secretRoot.Find("02_Pulau_Rahasia");
            if (islandRoot == null) return;

            const string stormName = "Badai_PulauRahasia";
            Transform oldStorm = islandRoot.Find(stormName);
            if (oldStorm != null) Undo.DestroyObjectImmediate(oldStorm.gameObject);

            GameObject stormObj = new GameObject(stormName);
            stormObj.transform.SetParent(islandRoot, false);
            stormObj.transform.localPosition = new Vector3(0f, 6f, 4f);
            Undo.RegisterCreatedObjectUndo(stormObj, "Bangun Badai Pulau Rahasia");

            // 1. Partikel Hujan Badai Miring (ringan, hanya menyala saat pemain dekat Pulau Rahasia)
            GameObject rainObj = new GameObject("Hujan_Badai_PulauRahasia");
            rainObj.transform.SetParent(stormObj.transform, false);
            rainObj.transform.localPosition = new Vector3(0f, 16f, 0f);
            rainObj.transform.localRotation = Quaternion.Euler(0f, 0f, 14f); // hujan miring tertiup angin badai

            ParticleSystem ps = rainObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 1.45f;
            main.startSpeed = 24f;
            main.startSize = 0.08f;
            main.maxParticles = 420;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.72f, 0.84f, 0.92f, 0.45f);

            var emission = ps.emission;
            emission.rateOverTime = 240f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(44f, 1f, 44f);
            shape.rotation = new Vector3(90f, 0f, 0f);

            ParticleSystemRenderer psr = rainObj.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Stretch;
            psr.lengthScale = 6.5f;
            psr.velocityScale = 0.06f;

            Material rainMat = GetOrCreateRainMat("Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_StormRain.mat");
            if (rainMat != null) psr.sharedMaterial = rainMat;

            // 2. Cahaya Kilatan Petir di atas Pulau Rahasia
            GameObject lightningObj = new GameObject("Petir_PulauRahasia");
            lightningObj.transform.SetParent(stormObj.transform, false);
            lightningObj.transform.localPosition = new Vector3(-2f, 22f, 6f);
            Light l = lightningObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.76f, 0.89f, 1.0f, 1f);
            l.range = 85f;
            l.intensity = 0f;
            l.shadows = LightShadows.None;
            l.enabled = false;

            SecretIslandStormAtmosphere comp = stormObj.AddComponent<SecretIslandStormAtmosphere>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("rainParticles").objectReferenceValue = ps;
            so.FindProperty("lightningLight").objectReferenceValue = l;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Material GetOrCreateRainMat(string path)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                    ?? Shader.Find("Particles/Standard Unlit")
                    ?? Shader.Find("Universal Render Pipeline/Unlit");
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            Color c = new Color(0.75f, 0.86f, 0.94f, 0.42f);
            mat.color = c;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = 3000;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CreateLowPolyBat(Transform parent, string name, int index, Material batMat)
        {
            GameObject bat = new GameObject(name);
            bat.transform.SetParent(parent, false);
            bat.transform.localPosition = new Vector3(0f, (index % 3) * 0.75f - 0.5f, 0f);

            // Badan kelelawar
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.name = "Body";
            body.transform.SetParent(bat.transform, false);
            body.transform.localScale = new Vector3(0.20f, 0.16f, 0.34f);
            body.GetComponent<MeshRenderer>().sharedMaterial = batMat;
            Object.DestroyImmediate(body.GetComponent<Collider>());

            // Sayap kiri & kanan dengan pivot di bahu agar bisa mengepak
            GameObject leftPivot = new GameObject("LeftWingPivot");
            leftPivot.transform.SetParent(bat.transform, false);
            leftPivot.transform.localPosition = new Vector3(-0.08f, 0.02f, 0f);
            GameObject leftWing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leftWing.transform.SetParent(leftPivot.transform, false);
            leftWing.transform.localPosition = new Vector3(-0.28f, 0f, -0.02f);
            leftWing.transform.localRotation = Quaternion.Euler(0f, 12f, 0f);
            leftWing.transform.localScale = new Vector3(0.56f, 0.03f, 0.24f);
            leftWing.GetComponent<MeshRenderer>().sharedMaterial = batMat;
            Object.DestroyImmediate(leftWing.GetComponent<Collider>());

            GameObject rightPivot = new GameObject("RightWingPivot");
            rightPivot.transform.SetParent(bat.transform, false);
            rightPivot.transform.localPosition = new Vector3(0.08f, 0.02f, 0f);
            GameObject rightWing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rightWing.transform.SetParent(rightPivot.transform, false);
            rightWing.transform.localPosition = new Vector3(0.28f, 0f, -0.02f);
            rightWing.transform.localRotation = Quaternion.Euler(0f, -12f, 0f);
            rightWing.transform.localScale = new Vector3(0.56f, 0.03f, 0.24f);
            rightWing.GetComponent<MeshRenderer>().sharedMaterial = batMat;
            Object.DestroyImmediate(rightWing.GetComponent<Collider>());

            BatSwarmAmbient comp = bat.AddComponent<BatSwarmAmbient>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("orbitRadiusX").floatValue = 4.6f + (index % 4) * 1.4f;
            so.FindProperty("orbitRadiusZ").floatValue = 4.2f + ((index + 1) % 3) * 1.3f;
            so.FindProperty("orbitSpeed").floatValue = 0.65f + (index % 3) * 0.22f;
            so.FindProperty("verticalBobAmp").floatValue = 0.55f + (index % 2) * 0.35f;
            so.FindProperty("phaseOffset").floatValue = index * 0.95f;
            so.FindProperty("figureEight").boolValue = (index % 2 == 0);
            so.FindProperty("leftWing").objectReferenceValue = leftPivot.transform;
            so.FindProperty("rightWing").objectReferenceValue = rightPivot.transform;
            so.FindProperty("flapSpeed").floatValue = 13f + (index % 3) * 2.2f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Material GetOrCreateMat(string path, Color color, float smoothness, bool emissive, Color emissionColor)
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
    }
}
