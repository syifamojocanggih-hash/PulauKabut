using System.Collections.Generic;
using PulauKabut.Lantern;
using PulauKabut.Quests;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PulauKabut.Core.Editor
{
    /// <summary>
    /// Membangun perluasan peta Zone_Mangrove (~290 x 150 m) secara terstruktur di bawah root
    /// "--- EXPANSION_ZONE_MANGROVE ---" tanpa mengganggu objek/collectible plot utama:
    /// 1. Memperluas air rawa (Rawa_WaterSurface + SwampWaterZone) agar seluruh kanal barat & timur bisa direnangi.
    /// 2. Sub-Zona Barat Jauh: Dermaga Nelayan Tua + Side Quest "Bebaskan Perahu Nelayan" (hadiah Boot Rawa).
    /// 3. Sub-Zona Utara: Dataran Lumpur Bakau (SwampMudZone, membutuhkan Boot Rawa untuk melintas lancar).
    /// 4. Sub-Zona Timur Jauh: Pos Penjaga Pesisir + Side Quest "Pandu Perahu Tersesat" (hadiah Suar Apung).
    /// </summary>
    public static class MangroveExpansionBuilder
    {
        private const string RootName = "--- EXPANSION_ZONE_MANGROVE ---";
        private const string MudMatPath = "Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_SwampMud.mat";

        [MenuItem("Pulau Kabut/Bangun Perluasan Zone Mangrove + 2 Side Quest")]
        public static void BuildExpansionInActiveScene()
        {
            GameObject existing = GameObject.Find(RootName);
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing);
            }

            Material mudMat = GetOrCreateMudMaterial();
            Material woodMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_DockWood.mat")
                ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_Wood.mat");
            Material rootMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_MangroveRoot.mat");
            Material npcUjangMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_NpcUjang.mat");
            Material npcNyaiMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Scenes/Zone_Mangrove/Materials/MAT_ZM_NpcNyai.mat");

            EnsureManagersPresent();
            ExpandSwampWaterSurface();

            GameObject root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Bangun Perluasan Zone Mangrove");

            BuildWestFishermanDockAndQuest(root.transform, woodMat, rootMat, npcUjangMat);
            BuildNorthSwampMudflats(root.transform, mudMat, rootMat);
            BuildEastWatchpostAndQuest(root.transform, woodMat, rootMat, npcNyaiMat);

            EditorSceneManager.MarkSceneDirty(root.scene);
            EditorSceneManager.SaveScene(root.scene);
            Debug.Log($"[{nameof(MangroveExpansionBuilder)}] Perluasan Zone_Mangrove + 2 Side Quest berhasil dibangun & disimpan.");
        }

        private static void EnsureManagersPresent()
        {
            GameObject managerHost = GameObject.Find("GameManager") ?? GameObject.Find("--- MANAGERS ---");
            if (managerHost == null)
            {
                managerHost = new GameObject("ExpansionManagers");
            }

            if (Object.FindAnyObjectByType<PlayerEquipmentManager>() == null)
            {
                managerHost.AddComponent<PlayerEquipmentManager>();
            }

            if (Object.FindAnyObjectByType<SideQuestManager>() == null)
            {
                managerHost.AddComponent<SideQuestManager>();
            }
        }

        private static void ExpandSwampWaterSurface()
        {
            GameObject waterObj = GameObject.Find("Rawa_WaterSurface");
            if (waterObj == null) return;

            // Pertahankan tepi selatan di Z = -36 (tidak menimpa pantai selatan Desa Pelita),
            // perluas ke Barat (-147.5), Timur (+147.5), dan Utara (+104)
            waterObj.transform.position = new Vector3(0f, 1.35f, 34f);
            waterObj.transform.localScale = new Vector3(295f, 1f, 140f);

            // Sinkronkan ukuran BoxCollider trigger SwampWaterZone jika terpasang
            SwampWaterZone swimZone = waterObj.GetComponentInChildren<SwampWaterZone>();
            if (swimZone != null && swimZone.gameObject != waterObj)
            {
                swimZone.transform.localPosition = Vector3.zero;
                swimZone.transform.localScale = Vector3.one;
            }
        }

        private static void BuildWestFishermanDockAndQuest(Transform parent, Material woodMat, Material rootMat, Material npcMat)
        {
            GameObject westRoot = new GameObject("01_SubZona_DermagaNelayanTua_Barat");
            westRoot.transform.SetParent(parent, false);

            // Pulau penghubung dari Rawa Kunang Barat (-28, 18) menuju Dermaga Nelayan Tua (-96, 24)
            BuildIslet(westRoot.transform, "PulauPenghubung_Barat_01", new Vector3(-48f, 0.25f, 20f), 1.05f, false);
            BuildIslet(westRoot.transform, "PulauPenghubung_Barat_02", new Vector3(-70f, 0.25f, 24f), 1.15f, false);

            // Batu pijakan perantara antara Rawa Barat & Pulau Penghubung
            PlaceSteppingStone(westRoot.transform, "BatuJalur_Barat_01", new Vector3(-37f, 1.48f, 19f), rootMat);
            PlaceSteppingStone(westRoot.transform, "BatuJalur_Barat_02", new Vector3(-59f, 1.48f, 22f), rootMat);
            PlaceSteppingStone(westRoot.transform, "BatuJalur_Barat_03", new Vector3(-82f, 1.48f, 24f), rootMat);

            // Pulau Utama Dermaga Nelayan Tua
            Vector3 dockIslandPos = new Vector3(-96f, 0.30f, 24f);
            BuildIslet(westRoot.transform, "Pulau_DermagaNelayanTua", dockIslandPos, 1.45f, true);

            // Gubuk nelayan, dermaga kayu, lampu hangat, dan pohon pinus
            InstantiateProp("Assets/_Project/Art/Models/Environment/SM_VillageHut_DesaPelita.fbx", westRoot.transform,
                "Gubuk_PakJala", dockIslandPos + new Vector3(-4.2f, 2.0f, -2.5f), new Vector3(0f, 55f, 0f), Vector3.one * 0.92f, true);
            InstantiateProp("Assets/_Project/Art/Models/Environment/SM_CozyPier.fbx", westRoot.transform,
                "Dermaga_Kayu_Barat", dockIslandPos + new Vector3(7.2f, 1.55f, 3.2f), new Vector3(0f, 68f, 0f), new Vector3(1.15f, 1f, 1.25f), true);
            InstantiateProp("Assets/_Project/Art/Models/Environment/SM_CozyPineTree.fbx", westRoot.transform,
                "Pohon_Dermaga_01", dockIslandPos + new Vector3(-6.5f, 1.9f, 4.5f), new Vector3(0f, 20f, 0f), Vector3.one * 1.2f, false);
            InstantiateProp("Assets/_Project/Art/Models/Environment/SM_CozyPineTree.fbx", westRoot.transform,
                "Pohon_Dermaga_02", dockIslandPos + new Vector3(1.5f, 1.9f, -6.2f), new Vector3(0f, 130f, 0f), Vector3.one * 1.1f, false);

            CreateWarmLampPost(westRoot.transform, "Lampu_DermagaBarat", dockIslandPos + new Vector3(3.4f, 2.0f, 2.2f), woodMat);
            CreateCheckpoint(westRoot.transform, "Checkpoint_DermagaNelayanTua", dockIslandPos + new Vector3(1.2f, 2.2f, 0.5f), "Dermaga Nelayan Tua");

            // Perahu Nelayan yang terjebak di perairan rawa keruh sebelah timur-utara dermaga
            GameObject boat = InstantiateProp("Assets/_Project/Art/Models/Environment/SM_FishingBoat_DesaPelita.fbx", westRoot.transform,
                "Perahu_Nelayan_Terjebak", new Vector3(-84f, 1.25f, 35f), new Vector3(-5f, 25f, 8f), Vector3.one * 1.15f, true);

            // 3 Simpul Akar & Jaring di air rawa sekitar perahu (pemain berenang untuk melepasnya!)
            Vector3[] knotPositions =
            {
                new Vector3(-81.5f, 1.42f, 31.0f),
                new Vector3(-88.0f, 1.42f, 38.5f),
                new Vector3(-79.2f, 1.42f, 37.8f)
            };
            SwampKnotInteractable[] knots = new SwampKnotInteractable[knotPositions.Length];
            for (int i = 0; i < knotPositions.Length; i++)
            {
                knots[i] = CreateSwampKnot(westRoot.transform, $"Simpul_Jaring_{i + 1:00}", knotPositions[i], rootMat);
            }

            // Katrol kayu di ujung dermaga
            DockWinchInteractable winch = CreateDockWinch(westRoot.transform, "Katrol_Dermaga_Barat", dockIslandPos + new Vector3(9.4f, 1.95f, 4.1f), woodMat);

            // NPC Pak Jala (pemberi Side Quest Boot Rawa)
            GameObject npcObj = InstantiateProp("Assets/_Project/Art/Models/Characters/SM_NPC_Villager.fbx", westRoot.transform,
                "NPC_PakJala", dockIslandPos + new Vector3(2.8f, 2.0f, 1.2f), new Vector3(0f, 105f, 0f), Vector3.one, false);
            if (npcObj == null) npcObj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            if (npcMat != null)
            {
                foreach (Renderer r in npcObj.GetComponentsInChildren<Renderer>()) r.sharedMaterial = npcMat;
            }
            CapsuleCollider npcCol = npcObj.GetComponent<CapsuleCollider>();
            if (npcCol == null) npcCol = npcObj.AddComponent<CapsuleCollider>();
            npcCol.center = new Vector3(0f, 0.9f, 0f);
            npcCol.radius = 0.55f;
            npcCol.height = 1.9f;

            FreeBoatSideQuest quest = npcObj.AddComponent<FreeBoatSideQuest>();
            SerializedObject so = new SerializedObject(quest);
            SerializedProperty knotsProp = so.FindProperty("knots");
            knotsProp.arraySize = knots.Length;
            for (int i = 0; i < knots.Length; i++)
            {
                knotsProp.GetArrayElementAtIndex(i).objectReferenceValue = knots[i];
            }
            so.FindProperty("winch").objectReferenceValue = winch;
            if (boat != null) so.FindProperty("trappedBoat").objectReferenceValue = boat.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildNorthSwampMudflats(Transform parent, Material mudMat, Material rootMat)
        {
            GameObject mudRoot = new GameObject("02_SubZona_DataranLumpurBakau_Utara");
            mudRoot.transform.SetParent(parent, false);

            // Jalur lumpur bakau lebar dari Rawa Barat (-68, 42) dan Tengah (-20, 44) ke Pulau Reruntuhan Bakau (-24, 68)
            CreateMudPatch(mudRoot.transform, "LumpurBakau_BaratUtara", new Vector3(-62f, 1.44f, 46f), new Vector3(22f, 0.35f, 18f), mudMat);
            CreateMudPatch(mudRoot.transform, "LumpurBakau_Tengah", new Vector3(-38f, 1.46f, 54f), new Vector3(26f, 0.35f, 20f), mudMat);
            CreateMudPatch(mudRoot.transform, "LumpurBakau_TimurUtara", new Vector3(14f, 1.44f, 50f), new Vector3(22f, 0.35f, 16f), mudMat);

            // Tanggul lumpur rendah yang mudah dilompati dengan Boot Rawa, namun tertahan tanpa Boot Rawa
            CreateMudPatch(mudRoot.transform, "Tanggul_Lumpur_MasukUtara", new Vector3(-26f, 1.95f, 61f), new Vector3(14f, 0.65f, 5f), mudMat);

            // Pulau Reruntuhan Bakau Utara (hadiah eksplorasi untuk pengguna Boot Rawa)
            Vector3 sanctuaryPos = new Vector3(-24f, 0.35f, 72f);
            BuildIslet(mudRoot.transform, "Pulau_ReruntuhanBakau_Utara", sanctuaryPos, 1.35f, true);
            InstantiateProp("Assets/_Project/Art/Models/Environment/SM_CozyStoneArch.fbx", mudRoot.transform,
                "GerbangBatu_BakauUtara", sanctuaryPos + new Vector3(0f, 2.0f, -2.2f), new Vector3(0f, 12f, 0f), Vector3.one * 1.25f, true);
            InstantiateProp("Assets/_Project/Art/Models/Environment/SM_RedMushroomCluster.fbx", mudRoot.transform,
                "JamurBakau_01", sanctuaryPos + new Vector3(-3.8f, 2.0f, 1.5f), Vector3.zero, Vector3.one * 1.4f, false);
            InstantiateProp("Assets/_Project/Art/Models/Environment/SM_RedMushroomCluster.fbx", mudRoot.transform,
                "JamurBakau_02", sanctuaryPos + new Vector3(4.1f, 2.0f, 2.2f), new Vector3(0f, 80f, 0f), Vector3.one * 1.3f, false);

            GameObject kunangPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Props/PF_Kunang.prefab");
            if (kunangPrefab != null)
            {
                GameObject k = (GameObject)PrefabUtility.InstantiatePrefab(kunangPrefab, mudRoot.transform);
                k.name = "Kunang_ReruntuhanUtara";
                k.transform.position = sanctuaryPos + new Vector3(0f, 3.3f, 0.5f);
            }

            CreateCheckpoint(mudRoot.transform, "Checkpoint_LumpurBakauUtara", sanctuaryPos + new Vector3(0f, 2.2f, 2.5f), "Reruntuhan Bakau Utara");
            PlaceSteppingStone(mudRoot.transform, "BatuJalur_MenujuLumpur_01", new Vector3(-70f, 1.48f, 35f), rootMat);
            PlaceSteppingStone(mudRoot.transform, "BatuJalur_MenujuLumpur_02", new Vector3(-22f, 1.48f, 38f), rootMat);
        }

        private static void BuildEastWatchpostAndQuest(Transform parent, Material woodMat, Material rootMat, Material npcMat)
        {
            GameObject eastRoot = new GameObject("03_SubZona_PosPenjagaPesisir_Timur");
            eastRoot.transform.SetParent(parent, false);

            // Pulau penghubung dari Rawa Kunang Timur (+26, 16) menuju Pos Penjaga Pesisir (+96, 26)
            BuildIslet(eastRoot.transform, "PulauPenghubung_Timur_01", new Vector3(48f, 0.25f, 18f), 1.05f, false);
            BuildIslet(eastRoot.transform, "PulauPenghubung_Timur_02", new Vector3(72f, 0.25f, 22f), 1.15f, false);

            PlaceSteppingStone(eastRoot.transform, "BatuJalur_Timur_01", new Vector3(37f, 1.48f, 17f), rootMat);
            PlaceSteppingStone(eastRoot.transform, "BatuJalur_Timur_02", new Vector3(60f, 1.48f, 20f), rootMat);
            PlaceSteppingStone(eastRoot.transform, "BatuJalur_Timur_03", new Vector3(84f, 1.48f, 24f), rootMat);

            // Pulau Utama Pos Penjaga Pesisir
            Vector3 postPos = new Vector3(96f, 0.30f, 26f);
            BuildIslet(eastRoot.transform, "Pulau_PosPenjagaPesisir", postPos, 1.42f, true);

            InstantiateProp("Assets/_Project/Art/Models/Environment/SM_VillageHut_DesaPelita.fbx", eastRoot.transform,
                "Pos_BangRaka", postPos + new Vector3(-3.8f, 2.0f, 3.0f), new Vector3(0f, 145f, 0f), Vector3.one * 0.9f, true);
            InstantiateProp("Assets/_Project/Art/Models/Environment/SM_CozyPier.fbx", eastRoot.transform,
                "Dermaga_PosTimur", postPos + new Vector3(7.4f, 1.55f, 1.2f), new Vector3(0f, 92f, 0f), new Vector3(1.1f, 1f, 1.2f), true);
            InstantiateProp("Assets/_Project/Art/Models/Environment/SM_CozyPineTree.fbx", eastRoot.transform,
                "Pohon_PosTimur_01", postPos + new Vector3(-5.8f, 1.9f, -4.2f), new Vector3(0f, 45f, 0f), Vector3.one * 1.2f, false);
            InstantiateProp("Assets/_Project/Art/Models/Environment/SM_CozyRock_02.fbx", eastRoot.transform,
                "Karang_PosTimur_01", postPos + new Vector3(3.2f, 1.8f, -5.5f), new Vector3(0f, -30f, 0f), Vector3.one * 1.3f, true);

            CreateWarmLampPost(eastRoot.transform, "Lampu_PosTimur", postPos + new Vector3(3.5f, 2.0f, 1.6f), woodMat);
            CreateCheckpoint(eastRoot.transform, "Checkpoint_PosPenjagaPesisir", postPos + new Vector3(0.8f, 2.2f, -0.4f), "Pos Penjaga Pesisir");

            // 3 Tiang Pelampung Jalur di perairan berkabut timur
            Vector3[] buoyPositions =
            {
                new Vector3(113f, 1.35f, 15f),
                new Vector3(124f, 1.35f, 34f),
                new Vector3(110f, 1.35f, 51f)
            };
            ChannelBuoyInteractable[] buoys = new ChannelBuoyInteractable[buoyPositions.Length];
            for (int i = 0; i < buoyPositions.Length; i++)
            {
                buoys[i] = CreateChannelBuoy(eastRoot.transform, $"Pelampung_Jalur_{i + 1:00}", buoyPositions[i], woodMat, rootMat);
            }

            // Perahu pemasok yang menunggu di luar kabut timur
            GameObject supplyBoat = InstantiateProp("Assets/_Project/Art/Models/Environment/SM_FishingBoat_DesaPelita.fbx", eastRoot.transform,
                "Perahu_Pemasok_Timur", new Vector3(134f, 1.26f, 44f), new Vector3(0f, -110f, 0f), Vector3.one * 1.25f, true);

            // NPC Bang Raka (pemberi Side Quest Suar Apung)
            GameObject npcObj = InstantiateProp("Assets/_Project/Art/Models/Characters/SM_NPC_Villager.fbx", eastRoot.transform,
                "NPC_BangRaka", postPos + new Vector3(2.4f, 2.0f, 0.2f), new Vector3(0f, -80f, 0f), Vector3.one, false);
            if (npcObj == null) npcObj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            if (npcMat != null)
            {
                foreach (Renderer r in npcObj.GetComponentsInChildren<Renderer>()) r.sharedMaterial = npcMat;
            }
            CapsuleCollider npcCol = npcObj.GetComponent<CapsuleCollider>();
            if (npcCol == null) npcCol = npcObj.AddComponent<CapsuleCollider>();
            npcCol.center = new Vector3(0f, 0.9f, 0f);
            npcCol.radius = 0.55f;
            npcCol.height = 1.9f;

            GuideBoatSideQuest quest = npcObj.AddComponent<GuideBoatSideQuest>();
            SerializedObject so = new SerializedObject(quest);
            SerializedProperty buoysProp = so.FindProperty("buoys");
            buoysProp.arraySize = buoys.Length;
            for (int i = 0; i < buoys.Length; i++)
            {
                buoysProp.GetArrayElementAtIndex(i).objectReferenceValue = buoys[i];
            }
            if (supplyBoat != null) so.FindProperty("supplyBoat").objectReferenceValue = supplyBoat.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildIslet(Transform parent, string name, Vector3 pos, float scale, bool large)
        {
            string path = large
                ? "Assets/_Project/Art/Models/Environment/SM_CozyIsland_Large.fbx"
                : "Assets/_Project/Art/Models/Environment/SM_CozyIsland_Small.fbx";
            InstantiateProp(path, parent, name, pos, Vector3.zero, new Vector3(scale, 1.0f, scale), true);
        }

        private static void PlaceSteppingStone(Transform parent, string name, Vector3 pos, Material rootMat)
        {
            GameObject stone = InstantiateProp("Assets/_Project/Art/Models/Environment/SM_CozySteppingStone.fbx",
                parent, name, pos, Vector3.zero, new Vector3(1.8f, 1.0f, 1.8f), true);
            if (stone == null) return;

            GameObject baseCyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseCyl.name = "GroundedBase";
            baseCyl.transform.SetParent(stone.transform, false);
            baseCyl.transform.localPosition = new Vector3(0f, -0.95f, 0f);
            baseCyl.transform.localScale = new Vector3(0.65f, 0.95f, 0.65f);
            Object.DestroyImmediate(baseCyl.GetComponent<Collider>());
            if (rootMat != null) baseCyl.GetComponent<MeshRenderer>().sharedMaterial = rootMat;
        }

        private static void CreateMudPatch(Transform parent, string name, Vector3 pos, Vector3 size, Material mudMat)
        {
            GameObject mud = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            mud.name = name;
            mud.transform.SetParent(parent, false);
            mud.transform.position = pos;
            mud.transform.localScale = new Vector3(size.x, size.y, size.z);
            if (mudMat != null) mud.GetComponent<MeshRenderer>().sharedMaterial = mudMat;

            // Ganti CapsuleCollider default dengan MeshCollider solid agar rata untuk jalan
            Collider oldCol = mud.GetComponent<Collider>();
            if (oldCol != null) Object.DestroyImmediate(oldCol);
            mud.AddComponent<MeshCollider>();

            // Tambah trigger SwampMudZone tepat di atas permukaan lumpur
            GameObject triggerObj = new GameObject($"{name}_Trigger");
            triggerObj.transform.SetParent(mud.transform, false);
            triggerObj.transform.localPosition = new Vector3(0f, 1.3f, 0f);
            BoxCollider triggerCol = triggerObj.AddComponent<BoxCollider>();
            triggerCol.size = new Vector3(0.92f, 3.2f, 0.92f);
            triggerCol.isTrigger = true;
            triggerObj.AddComponent<SwampMudZone>();
        }

        private static SwampKnotInteractable CreateSwampKnot(Transform parent, string name, Vector3 pos, Material rootMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            SphereCollider col = root.AddComponent<SphereCollider>();
            col.radius = 1.45f;
            col.isTrigger = true;

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);

            // Tunggul akar bakau
            GameObject stump = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stump.transform.SetParent(visual.transform, false);
            stump.transform.localPosition = new Vector3(0f, -0.15f, 0f);
            stump.transform.localScale = new Vector3(0.55f, 0.75f, 0.55f);
            Object.DestroyImmediate(stump.GetComponent<Collider>());
            if (rootMat != null) stump.GetComponent<MeshRenderer>().sharedMaterial = rootMat;

            // Simpul tali jaring oranye-merah menyala lembut agar mudah terlihat saat berenang di kabut
            GameObject knotSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            knotSphere.transform.SetParent(visual.transform, false);
            knotSphere.transform.localPosition = new Vector3(0f, 0.42f, 0f);
            knotSphere.transform.localScale = new Vector3(0.46f, 0.36f, 0.46f);
            Object.DestroyImmediate(knotSphere.GetComponent<Collider>());
            Material knotMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            Color ropeColor = new Color(0.95f, 0.44f, 0.16f, 1f);
            knotMat.color = ropeColor;
            knotMat.EnableKeyword("_EMISSION");
            knotMat.SetColor("_EmissionColor", ropeColor * 1.4f);
            knotSphere.GetComponent<MeshRenderer>().sharedMaterial = knotMat;

            SwampKnotInteractable comp = root.AddComponent<SwampKnotInteractable>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("visualRoot").objectReferenceValue = visual;
            so.ApplyModifiedPropertiesWithoutUndo();
            return comp;
        }

        private static DockWinchInteractable CreateDockWinch(Transform parent, string name, Vector3 pos, Material woodMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(1.6f, 1.8f, 1.6f);
            col.isTrigger = true;

            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.transform.SetParent(root.transform, false);
            post.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            post.transform.localScale = new Vector3(0.32f, 0.95f, 0.32f);
            Object.DestroyImmediate(post.GetComponent<Collider>());
            if (woodMat != null) post.GetComponent<MeshRenderer>().sharedMaterial = woodMat;

            GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wheel.transform.SetParent(root.transform, false);
            wheel.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            wheel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            wheel.transform.localScale = new Vector3(0.75f, 0.14f, 0.75f);
            Object.DestroyImmediate(wheel.GetComponent<Collider>());
            if (woodMat != null) wheel.GetComponent<MeshRenderer>().sharedMaterial = woodMat;

            return root.AddComponent<DockWinchInteractable>();
        }

        private static ChannelBuoyInteractable CreateChannelBuoy(Transform parent, string name, Vector3 pos, Material woodMat, Material rootMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            SphereCollider col = root.AddComponent<SphereCollider>();
            col.radius = 1.65f;
            col.center = new Vector3(0f, 0.8f, 0f);
            col.isTrigger = true;

            // Pelampung dasar kayu/karang
            GameObject buoyBase = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            buoyBase.transform.SetParent(root.transform, false);
            buoyBase.transform.localPosition = new Vector3(0f, 0.0f, 0f);
            buoyBase.transform.localScale = new Vector3(1.35f, 0.35f, 1.35f);
            if (rootMat != null) buoyBase.GetComponent<MeshRenderer>().sharedMaterial = rootMat;

            // Tiang kayu
            GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.transform.SetParent(root.transform, false);
            pole.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            pole.transform.localScale = new Vector3(0.18f, 1.35f, 0.18f);
            Object.DestroyImmediate(pole.GetComponent<Collider>());
            if (woodMat != null) pole.GetComponent<MeshRenderer>().sharedMaterial = woodMat;

            // Inti lentera atas
            GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.transform.SetParent(root.transform, false);
            core.transform.localPosition = new Vector3(0f, 2.75f, 0f);
            core.transform.localScale = new Vector3(0.55f, 0.65f, 0.55f);
            Object.DestroyImmediate(core.GetComponent<Collider>());

            GameObject lightObj = new GameObject("BuoyLight");
            lightObj.transform.SetParent(root.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 2.85f, 0f);
            Light light = lightObj.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1.0f, 0.82f, 0.38f, 1f);
            light.range = 15f;
            light.intensity = 4.2f;
            light.shadows = LightShadows.None;
            light.enabled = false;

            ChannelBuoyInteractable comp = root.AddComponent<ChannelBuoyInteractable>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("beaconLight").objectReferenceValue = light;
            so.FindProperty("lanternCoreRenderer").objectReferenceValue = core.GetComponent<Renderer>();
            so.ApplyModifiedPropertiesWithoutUndo();
            return comp;
        }

        private static void CreateWarmLampPost(Transform parent, string name, Vector3 pos, Material woodMat)
        {
            GameObject lamp = new GameObject(name);
            lamp.transform.SetParent(parent, false);
            lamp.transform.position = pos;

            GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.transform.SetParent(lamp.transform, false);
            pole.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            pole.transform.localScale = new Vector3(0.16f, 1.5f, 0.16f);
            Object.DestroyImmediate(pole.GetComponent<Collider>());
            if (woodMat != null) pole.GetComponent<MeshRenderer>().sharedMaterial = woodMat;

            GameObject bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.transform.SetParent(lamp.transform, false);
            bulb.transform.localPosition = new Vector3(0f, 3.05f, 0f);
            bulb.transform.localScale = new Vector3(0.38f, 0.45f, 0.38f);
            Object.DestroyImmediate(bulb.GetComponent<Collider>());
            Material glowMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            Color warm = new Color(1.0f, 0.82f, 0.44f, 1f);
            glowMat.color = warm;
            glowMat.EnableKeyword("_EMISSION");
            glowMat.SetColor("_EmissionColor", warm * 1.8f);
            bulb.GetComponent<MeshRenderer>().sharedMaterial = glowMat;

            GameObject lightObj = new GameObject("WarmLampLight");
            lightObj.transform.SetParent(lamp.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 3.0f, 0f);
            Light light = lightObj.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = warm;
            light.range = 11f;
            light.intensity = 2.4f;
            light.shadows = LightShadows.None;
        }

        private static void CreateCheckpoint(Transform parent, string name, Vector3 pos, string areaTitle)
        {
            GameObject cp = new GameObject(name);
            cp.transform.SetParent(parent, false);
            cp.transform.position = pos;
            BoxCollider col = cp.AddComponent<BoxCollider>();
            col.size = new Vector3(7f, 4f, 7f);
            col.isTrigger = true;

            CheckpointZone zone = cp.AddComponent<CheckpointZone>();
            SerializedObject so = new SerializedObject(zone);
            SerializedProperty nameProp = so.FindProperty("checkpointName");
            if (nameProp != null) nameProp.stringValue = areaTitle;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Material GetOrCreateMudMaterial()
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(MudMatPath);
            if (mat != null) return mat;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            mat.color = new Color(0.21f, 0.15f, 0.11f, 1f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.21f, 0.15f, 0.11f, 1f));
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.58f);
            AssetDatabase.CreateAsset(mat, MudMatPath);
            AssetDatabase.SaveAssets();
            return mat;
        }

        private static GameObject InstantiateProp(
            string assetPath,
            Transform parent,
            string name,
            Vector3 worldPos,
            Vector3 eulerRot,
            Vector3 scale,
            bool addMeshColliders)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[{nameof(MangroveExpansionBuilder)}] Asset tidak ditemukan: {assetPath}");
                return null;
            }

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = name;
            inst.transform.position = worldPos;
            inst.transform.rotation = Quaternion.Euler(eulerRot);
            inst.transform.localScale = scale;

            if (addMeshColliders)
            {
                MeshFilter[] filters = inst.GetComponentsInChildren<MeshFilter>(true);
                for (int i = 0; i < filters.Length; i++)
                {
                    if (filters[i].sharedMesh == null) continue;
                    if (filters[i].GetComponent<Collider>() == null)
                    {
                        filters[i].gameObject.AddComponent<MeshCollider>();
                    }
                }
            }

            return inst;
        }
    }
}
