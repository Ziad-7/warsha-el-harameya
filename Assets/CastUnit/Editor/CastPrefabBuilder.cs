using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Harameya.Cast.Editor
{
    /// <summary>
    /// Phase 2 GUID-safe builder for Assets/CastUnit/Resources/Film/Cast.prefab:
    /// - Parses WSHD v1/v2 head data (v2: RGBA vertex color with A=earMask + 11 restrained BlendShapes at 1.0x scale)
    /// - Updates existing Mesh, Material, and AnimatorController assets IN PLACE via CopySerialized (NEVER DeleteAsset)
    ///   so every committed .meta GUID stays 100% preserved
    /// - Configures Phase 2 normal & smoothness maps (cloth, denim, skin) and wires CastCharacterLit properties
    /// - Bakes all 7 real team actors + Ziad FP arms + GuardModel (3 head variants) + CivilianModel
    ///   (6 modular 2006 Egyptian archetypes: MillWorker, MarketVendor, Commuter, MicrobusDriver, DockLoader, ElderResident)
    /// </summary>
    public static class CastPrefabBuilder
    {
        private const string RootDir = "Assets/CastUnit";
        private const string HeadsDataDir = RootDir + "/Data/Heads";
        private const string HeadMeshDir = RootDir + "/Meshes/Heads";
        private const string BodyMeshDir = RootDir + "/Meshes/Bodies";
        private const string MatDir = RootDir + "/Materials";
        private const string TexDir = RootDir + "/Textures";
        private const string AnimDir = RootDir + "/Animations";
        private const string AudioDir = RootDir + "/Audio";
        private const string PrefabDir = RootDir + "/Resources/Film";
        private const string PrefabPath = PrefabDir + "/Cast.prefab";

        static readonly string[] Crew = { "Ziad", "Seif", "Gomaa", "Hesham", "Essmat", "Fathallah", "Wageeh" };
        static readonly string[] People = { "Dispatcher", "Mechanic", "Reporter", "Vendor", "Driver", "Resident" };
        static readonly string[] Street = { "MillWorker", "MarketVendor", "Commuter", "MicrobusDriver", "DockLoader", "ElderResident", "Student", "Shopper", "StudentM", "Nurse", "Baker", "Clerk", "Fisherman", "Grandmother" };

        private struct HeadMeta
        {
            public Mesh Mesh;
            public Vector3 EyeLocalPos;
            public float EyeHalfSep;
            public float ChinY;
            public float CrownY;
            public Color SkinLinear;
            public Color HairLinear;
            public bool HasUV, People;
        }

        [MenuItem("Warsha/Cast/Build Cast.prefab")]
        public static void BuildAll()
        {
            EnsureFolder(HeadMeshDir);
            EnsureFolder(BodyMeshDir);
            EnsureFolder(MatDir);
            EnsureFolder(AnimDir);
            EnsureFolder(PrefabDir);

            ConfigureTextures();

            Shader charShader = Shader.Find("Harameya/CastCharacterLit");
            if (!charShader)
                throw new InvalidOperationException("Missing shader Harameya/CastCharacterLit!");

            Texture2D detailTex = LoadTex("Tex_Fabric_Detail.png");
            Texture2D clothNormal = LoadTex("Tex_Cloth_Normal.png");
            Texture2D denimNormal = LoadTex("Tex_Denim_Normal.png");
            Texture2D skinNormal = LoadTex("Tex_Skin_Normal.png");
            Texture2D clothSmooth = LoadTex("Tex_Cloth_Smoothness.png");

            var npcController = BuildOrUpdateNpcAnimatorController();

            // Shared prop & accessory materials
            Material darkMetalMat = CreateOrUpdateMat("Mat_DarkMetal", charShader, null, detailTex, null, null,
                new Color(0.11f, 0.12f, 0.13f), 0f, 0.45f, 0.65f, 0.0f, 0.08f, 0.06f, 0f, 4f, 0f, 0.10f);
            Material brushedMetalMat = CreateOrUpdateMat("Mat_BrushedMetal", charShader, null, detailTex, null, null,
                new Color(0.72f, 0.74f, 0.76f), 0f, 0.68f, 0.85f, 0.0f, 0.10f, 0.12f, 0f, 4f, 0f, 0.12f);
            Material cassetteMat = CreateOrUpdateMat("Mat_Cassette", charShader, LoadTex("Tex_Cassette_2006.png"), detailTex, null, null,
                Color.white, 0f, 0.35f, 0.05f, 0.05f, 0.05f, 0.10f, 0f, 4f, 0f, 0f);
            Material deskWoodMat = CreateOrUpdateMat("Mat_DeskWood", charShader, LoadTex("Tex_Leather_Scuffed.png"), detailTex, clothNormal, clothSmooth,
                new Color(0.72f, 0.54f, 0.36f), 0f, 0.22f, 0.0f, 0.06f, 0.16f, 0.12f, 0.25f, 3f, 0f, 0f);
            Material payrollCaseMat = CreateOrUpdateMat("Mat_PayrollCase", charShader, null, detailTex, null, clothSmooth,
                new Color(0.82f, 0.64f, 0.14f), 0f, 0.48f, 0.42f, 0.05f, 0.10f, 0.12f, 0f, 4f, 0f, 0.12f);

            // Build root GameObject for Cast.prefab
            var root = new GameObject("Cast");
            var director = root.AddComponent<CastDirector>();
            director.DarkMetalMat = darkMetalMat;
            director.BrushedMetalMat = brushedMetalMat;
            director.CassetteMat = cassetteMat;
            director.DeskWoodMat = deskWoodMat;
            director.PayrollCaseMat = payrollCaseMat;

            // Attach Foley audio player
            var foleyGo = new GameObject("CastFoley");
            foleyGo.transform.SetParent(root.transform, false);
            var foley = foleyGo.AddComponent<CastFoleyPlayer>();
            foley.CassetteClick = LoadClip("Foley_CassetteClick.wav");
            foley.ClothRustle = LoadClip("Foley_ClothRustle.wav");
            foley.GlassWipe = LoadClip("Foley_GlassWipe.wav");
            foley.GlassKnock = LoadClip("Foley_GlassKnock.wav");
            foley.CuffClink = LoadClip("Foley_CuffClink.wav");
            foley.CaseSlam = LoadClip("Foley_CaseSlam.wav");
            director.Foley = foley;
            root.AddComponent<CastModule>().Director = director;

            // One material dresses everybody: colour, occlusion, cloth type and roughness live in the tailored meshes.
            Material body = TailoredMaterial(charShader, detailTex, clothNormal, denimNormal, clothSmooth);

            // Build all 7 real team cast actors (Mission 01 lead 4 + extended 3 preserved for later missions)
            director.Ziad = BuildTeamActor(root.transform, "Ziad", body, charShader, detailTex, skinNormal, brushedMetalMat, darkMetalMat, 3.6f, 0.4f, 1.1f);
            director.Seif = BuildTeamActor(root.transform, "Seif", body, charShader, detailTex, skinNormal, brushedMetalMat, darkMetalMat, 3.1f, 1.5f, 2.3f, attachWatch: true);
            director.Gomaa = BuildTeamActor(root.transform, "Gomaa", body, charShader, detailTex, skinNormal, brushedMetalMat, darkMetalMat, 4.3f, 2.2f, 3.7f);
            director.Hesham = BuildTeamActor(root.transform, "Hesham", body, charShader, detailTex, skinNormal, brushedMetalMat, darkMetalMat, 3.4f, 0.9f, 4.5f, attachHandcuffs: true);

            director.Essmat = BuildTeamActor(root.transform, "Essmat", body, charShader, detailTex, skinNormal, brushedMetalMat, darkMetalMat, 3.8f, 1.1f, 5.2f);
            director.Fathallah = BuildTeamActor(root.transform, "Fathallah", body, charShader, detailTex, skinNormal, brushedMetalMat, darkMetalMat, 4.1f, 2.7f, 6.1f);
            director.Wageeh = BuildTeamActor(root.transform, "Wageeh", body, charShader, detailTex, skinNormal, brushedMetalMat, darkMetalMat, 3.5f, 0.2f, 7.4f);

            director.Essmat.gameObject.SetActive(false);
            director.Fathallah.gameObject.SetActive(false);
            director.Wageeh.gameObject.SetActive(false);

            var armsData = CastBodyData.Read("Ziad_Arms");
            var fpArms = FirstPersonArmsController.Create(root.transform, armsData.Rig);
            var fpGo = new GameObject("FP_ArmsMesh");
            fpGo.transform.SetParent(fpArms.transform, false);
            fpArms.ArmsRenderer = fpGo.AddComponent<SkinnedMeshRenderer>();
            Skin(fpArms.ArmsRenderer, armsData, fpArms.GetComponentsInChildren<Transform>(true), $"{BodyMeshDir}/Ziad_FP_Arms.asset", fpArms.UpperArmR, body);
            fpArms.ArmsRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            CastPropsBuilder.AttachWristwatch(CastSkeleton.MakeBone("WatchSocketL", fpArms.TwistL, new Vector3(0f, -fpArms.ForeLen * .5f + .030f, 0f)), Vector3.zero, Prop("Watch"), PropMaterial("Watch"), 1.06f);
            fpArms.Variants = new Mesh[Crew.Length]; fpArms.Variants[0] = fpArms.ArmsRenderer.sharedMesh;
            for (int i = 1; i < Crew.Length; i++)
            {
                Skin(fpArms.ArmsRenderer, CastBodyData.Read(Crew[i] + "_Arms"), fpArms.GetComponentsInChildren<Transform>(true), $"{BodyMeshDir}/{Crew[i]}_FP_Arms.asset", fpArms.UpperArmR, body);
                fpArms.Variants[i] = fpArms.ArmsRenderer.sharedMesh;
            }
            fpArms.ArmsRenderer.sharedMesh = fpArms.Variants[0];
            fpArms.SetVisible(false);
            director.FirstPersonArms = fpArms;

            BuildCaptorArm(root.transform, director, body);

            // Inactive NPC templates: guard with three faces, civilians with six shared outfits and faces
            director.GuardTemplate = BuildNpcTemplate(root.transform, "GuardModel", true, body, charShader, detailTex, skinNormal, npcController);
            director.CivilianTemplate = BuildNpcTemplate(root.transform, "CivilianModel", false, body, charShader, detailTex, skinNormal, npcController);

            // Validate zero cameras or AudioListeners inside Cast.prefab
            if (root.GetComponentsInChildren<Camera>(true).Length > 0)
                throw new InvalidOperationException("Cast.prefab must NOT contain any Camera!");
            if (root.GetComponentsInChildren<AudioListener>(true).Length > 0)
                throw new InvalidOperationException("Cast.prefab must NOT contain any AudioListener!");

            // Save self-contained Cast.prefab IN PLACE (preserves Cast.prefab GUID!)
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            BuildPeers(body, charShader, detailTex, skinNormal);
            BuildPeople(body, charShader, detailTex, skinNormal);
            BuildLocals(body);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[CastPrefabBuilder] Phase 2 build complete: 7 WSHD v2 heads, rebuilt bodies, cloth/skin normals, FP arms, 6 modular civilian archetypes -> " + PrefabPath);
        }

        /// <summary>The anonymous hand on the recorder. Root +Z points along the fingers, palm down, as the flashback code expects.</summary>
        static void BuildCaptorArm(Transform parent, CastDirector director, Material body)
        {
            var data = CastBodyData.Read("Captor_Arm");
            var go = new GameObject("CaptorArm");
            go.transform.SetParent(parent, false);
            float len(string a, string b) => (data.Rig.Rest[data.Rig.Find(a)] - data.Rig.Rest[data.Rig.Find(b)]).magnitude;
            float ul = len("UpperArmR", "ForearmR"), fl = len("ForearmR", "HandR");
            var hand = CastSkeleton.MakeBone("HandR", go.transform, Vector3.zero);
            hand.localRotation = Quaternion.LookRotation(Vector3.left, Vector3.back) * Quaternion.Euler(0, 0, 8);
            var fore = CastSkeleton.MakeBone("ForearmR", go.transform, new Vector3(.03f, .05f, -fl + .006f));
            fore.localRotation = Quaternion.LookRotation(Vector3.left, fore.localPosition.normalized);
            var twist = CastSkeleton.MakeBone("ForearmTwistR", fore, new Vector3(0, -fl * .5f, 0));
            var upper = CastSkeleton.MakeBone("UpperArmR", go.transform, fore.localPosition + new Vector3(.10f, .20f, -.17f).normalized * ul);
            upper.localRotation = Quaternion.LookRotation(Vector3.left, (upper.localPosition - fore.localPosition).normalized);
            var fingers = CastSkeleton.BuildHand(data.Rig, false, hand, true);
            fingers.Apply(HandPoseType.PressButton);
            var mesh = new GameObject("CaptorMesh");
            mesh.transform.SetParent(go.transform, false);
            var r = mesh.AddComponent<SkinnedMeshRenderer>();
            Skin(r, data, go.GetComponentsInChildren<Transform>(true), $"{BodyMeshDir}/Captor_Arm.asset", hand, body);
            director.CaptorArm = go.transform; director.CaptorTip = fingers.IndexTip;
            go.SetActive(false);
        }

        static Material TailoredMaterial(Shader shader, Texture2D detail, Texture2D cloth, Texture2D denim, Texture2D smooth)
        {
            var m = CreateOrUpdateMat("Mat_Tailored", shader, null, detail, cloth, smooth, Color.white, 1f, .2f, 0f, .10f, .22f, .10f, .6f, 1f, 0f, .14f);
            m.SetTexture("_DenimMap", denim);
            foreach (var w in new[] { "Cotton", "Denim", "Knit", "Leather" }) m.SetTexture("_Weave" + w, LoadTex($"Tex_Weave_{w}.png"));
            m.SetTexture("_PeopleMap", Sheet("People_Colour.jpg", 7, 7, true)); m.SetTexture("_PeopleHair", Sheet("People_Hair.png", 4, 3, true)); m.SetTexture("_PeopleBump", Sheet("People_Normal.jpg", 4, 4, false));
            m.SetFloat("_Tailored", 1f);
            m.EnableKeyword("_TAILORED");
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Skin(SkinnedMeshRenderer r, CastBodyData data, Transform[] bones, string path, Transform rootBone, Material mat)
        {
            var use = new System.Collections.Generic.List<Transform>(); var names = new System.Collections.Generic.List<string>();
            foreach (var b in bones) if (b && data.Rig.Find(b.name) >= 0 && !names.Contains(b.name)) { use.Add(b); names.Add(b.name); }
            r.sharedMesh = SaveMeshAssetInPlace(data.Mesh(Path.GetFileNameWithoutExtension(path), names.ToArray()), path);
            r.bones = use.ToArray(); r.rootBone = rootBone; r.sharedMaterial = mat;
            r.quality = SkinQuality.Bone4; r.updateWhenOffscreen = true;
        }

        // How each of the seven stands when nobody is directing him: lean, slouch, arms carried away from the body.
        /// <summary>A grid of pictures, imported as a texture array: everybody in the game draws with the same material.</summary>
        static Texture2DArray Sheet(string file, int columns, int rows, bool color)
        {
            string path = TexDir + "/" + file; var t = (TextureImporter)AssetImporter.GetAtPath(path); var s = new TextureImporterSettings(); t.ReadTextureSettings(s);
            if (s.textureShape != TextureImporterShape.Texture2DArray || s.flipbookColumns != columns || s.sRGBTexture != color || s.npotScale != TextureImporterNPOTScale.None || t.maxTextureSize != 8192)
            {
                s.textureShape = TextureImporterShape.Texture2DArray; s.flipbookColumns = columns; s.flipbookRows = rows; s.sRGBTexture = color; s.mipmapEnabled = true; s.npotScale = TextureImporterNPOTScale.None; s.wrapMode = TextureWrapMode.Clamp; s.aniso = 4; s.filterMode = FilterMode.Trilinear; s.alphaSource = TextureImporterAlphaSource.FromInput; s.alphaIsTransparency = false; s.mipMapsPreserveCoverage = file.Contains("Hair"); s.alphaTestReferenceValue = .4f; t.SetTextureSettings(s);
                t.maxTextureSize = 8192; t.textureCompression = TextureImporterCompression.CompressedHQ; t.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2DArray>(path);
        }

        static void Bearing(CastSkeleton k, string name)
        {
            (k.Lean, k.Slouch, k.ArmsOut, k.Rhythm) = name switch
            {
                "Ziad" => (.45f, .10f, .30f, .11f), "Seif" => (-.70f, .55f, .05f, .37f), "Gomaa" => (.10f, -.25f, .85f, .58f),
                "Hesham" => (-.30f, .80f, .0f, .71f), "Essmat" => (.60f, .35f, .45f, .19f), "Fathallah" => (-.15f, -.40f, .40f, .83f),
                "Wageeh" => (.80f, .45f, .0f, .46f), "GuardModel" => (.25f, -.30f, .75f, .29f), _ => (.3f, .25f, .25f, .63f)
            };
        }

        static SkinnedMeshRenderer Head(Transform socket, Mesh mesh, Material mat)
        {
            var go = new GameObject("HeadMesh");
            go.transform.SetParent(socket, false);
            var r = go.AddComponent<SkinnedMeshRenderer>();
            r.sharedMesh = mesh; r.bones = new[] { socket }; r.rootBone = socket; r.sharedMaterial = mat;
            r.updateWhenOffscreen = true; r.forceMatrixRecalculationPerRender = true;
            return r;
        }

        static Material HeadMaterial(string name, HeadMeta meta, Shader shader, Texture2D detail, Texture2D skinNormal) =>
            CreateOrUpdateMat($"Mat_Head_{name}", shader, meta.HasUV ? LoadTex($"Face_{name}.png") : null, detail, skinNormal, null,
                name == "Gomaa" ? new Color(.84f, .80f, .78f) : name == "Seif" ? new Color(.88f, .86f, .84f) : Color.white, 1f, .26f, 0f, .24f, .04f, .10f, .22f, 7f, .30f, .04f);

        private static CastActor BuildTeamActor(
            Transform parent, string name, Material body, Shader shader, Texture2D detailTex, Texture2D skinNormal,
            Material metalMat, Material darkMat, float blinkPeriod, float blinkPhase, float speechSeed,
            bool attachWatch = false, bool attachHandcuffs = false)
        {
            HeadMeta meta = BakeHeadMeshAsset(name);
            var data = CastBodyData.Read(name);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var actor = go.AddComponent<CastActor>();
            actor.CharacterName = name;
            actor.EyeLocalOffset = meta.EyeLocalPos;
            var sk = go.AddComponent<CastSkeleton>();
            sk.BuildHierarchy(data.Rig, meta.EyeLocalPos + new Vector3(0, 0, .032f), true);
            Bearing(sk, name);
            actor.Skeleton = sk;

            var bodyGo = new GameObject("BodyMesh");
            bodyGo.transform.SetParent(go.transform, false);
            actor.BodyRenderer = bodyGo.AddComponent<SkinnedMeshRenderer>();
            Skin(actor.BodyRenderer, data, sk.GetBoneArray(), $"{BodyMeshDir}/{name}_Body.asset", sk.Hips, body);
            actor.HeadRenderer = Head(sk.HeadSocket, meta.Mesh, HeadMaterial(name, meta, shader, detailTex, skinNormal));
            actor.Facial = go.AddComponent<CastFacialPerformance>();
            actor.Facial.Initialize(actor.HeadRenderer, blinkPeriod, blinkPhase, speechSeed);

            if (attachWatch) CastPropsBuilder.AttachWristwatch(sk.WatchSocketL, Vector3.zero, Prop("Watch"), PropMaterial("Watch"), 1.06f);
            if (attachHandcuffs) actor.Handcuffs = CastPropsBuilder.CreateHandcuffs(sk.CuffSocketL, sk.CuffSocketR, Prop("Cuff_Bracelet"), Prop("Cuff_Link"), PropMaterial("Cuffs")).GetComponent<HandcuffBridge>();
            return actor;
        }

        /// <summary>Seven independent visuals at Resources/Film/Peers. They reuse the story heads and a lighter tailored body.</summary>
        static void BuildPeers(Material body, Shader shader, Texture2D detail, Texture2D skinNormal)
        {
            EnsureFolder(PrefabDir + "/Peers");
            int i = 0;
            foreach (var name in Crew)
            {
                HeadMeta meta = BakeHeadMeshAsset(name);
                var data = CastBodyData.Read(name + "_Peer");
                var go = new GameObject(name);
                var sk = go.AddComponent<CastSkeleton>();
                sk.BuildHierarchy(data.Rig, meta.EyeLocalPos + new Vector3(0, 0, .032f), true);
                Bearing(sk, name);
                var bodyGo = new GameObject("BodyMesh");
                bodyGo.transform.SetParent(go.transform, false);
                var r = bodyGo.AddComponent<SkinnedMeshRenderer>();
                Skin(r, data, sk.GetBoneArray(), $"{BodyMeshDir}/{name}_Peer.asset", sk.Hips, body);
                var head = Head(sk.HeadSocket, meta.Mesh, HeadMaterial(name, meta, shader, detail, skinNormal));
                var face = go.AddComponent<CastFacialPerformance>();
                face.Initialize(head, 3.2f + i * .23f, i * .9f, i * 1.7f + .4f);
                var voice = new GameObject("Voice").transform;
                voice.SetParent(go.transform, false);
                voice.localPosition = go.transform.InverseTransformPoint(sk.HeadSocket.TransformPoint(new Vector3(0, meta.EyeLocalPos.y - .070f, meta.EyeLocalPos.z)));
                var peer = go.AddComponent<CastPeer>();
                peer.Skeleton = sk; peer.Facial = face; peer.Voice = voice; peer.Seed = .31f + i * .83f; peer.Mouth = new Vector3(0, meta.EyeLocalPos.y - .070f, meta.EyeLocalPos.z);
                Levels(go, sk, name, body, r, head);
                go.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/Peers/{name}.prefab");
                UnityEngine.Object.DestroyImmediate(go);
                i++;
            }
        }

        const string PropDir = RootDir + "/Props";
        static Mesh Prop(string name)
        {
            string path = $"{PropDir}/Prop_{name}.fbx"; if (AssetImporter.GetAtPath(path) is not ModelImporter m) throw new FileNotFoundException(path);
            if (m.materialImportMode != ModelImporterMaterialImportMode.None || m.importAnimation || !m.bakeAxisConversion || m.importNormals != ModelImporterNormals.Import || !m.isReadable)
            {
                m.materialImportMode = ModelImporterMaterialImportMode.None; m.importAnimation = false; m.animationType = ModelImporterAnimationType.None; m.importBlendShapes = false; m.importCameras = m.importLights = false; m.bakeAxisConversion = true; m.globalScale = 1; m.useFileScale = true; m.importNormals = ModelImporterNormals.Import; m.importTangents = ModelImporterTangents.None; m.isReadable = true; m.meshCompression = ModelImporterMeshCompression.Off; m.SaveAndReimport();
            }
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path)) if (a is Mesh mesh) return mesh;
            throw new InvalidDataException("No mesh in " + path);
        }
        static Material PropMaterial(string name)
        {
            foreach (var (suffix, color) in new[] { ("Base", true), ("Surface", false) })
                if (AssetImporter.GetAtPath($"{PropDir}/Prop_{name}_{suffix}.png") is TextureImporter t && (t.sRGBTexture != color || t.anisoLevel != 4)) { t.sRGBTexture = color; t.anisoLevel = 4; t.textureCompression = TextureImporterCompression.CompressedHQ; t.maxTextureSize = 1024; t.alphaIsTransparency = false; t.SaveAndReimport(); }
            string path = $"{MatDir}/Mat_Prop_{name}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PropDir}/Prop_{name}_Surface.png"); m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{PropDir}/Prop_{name}_Base.png")); m.SetTexture("_MetallicGlossMap", map); m.SetTexture("_OcclusionMap", map);
            m.SetFloat("_Smoothness", 1); m.SetFloat("_OcclusionStrength", .8f); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.EnableKeyword("_OCCLUSIONMAP"); EditorUtility.SetDirty(m); return m;
        }

        /// <summary>Near: body plus talking head. Far, below about a quarter of the screen height (12 m at 60 degrees with the project's LOD bias): one mesh, one material, no expressions.</summary>
        static void Levels(GameObject go, CastSkeleton sk, string name, Material body, SkinnedMeshRenderer near, SkinnedMeshRenderer head)
        {
            var g = new GameObject("FarMesh"); g.transform.SetParent(go.transform, false); var far = g.AddComponent<SkinnedMeshRenderer>();
            Skin(far, CastBodyData.Read(name + "_Far"), sk.GetBoneArray(), $"{BodyMeshDir}/{name}_Far.asset", sk.Hips, body); far.quality = SkinQuality.Bone2; far.updateWhenOffscreen = false; far.localBounds = new Bounds(new Vector3(0, -.05f, 0), new Vector3(1.9f, 2.1f, 1.9f));
            var l = go.AddComponent<LODGroup>(); l.fadeMode = LODFadeMode.None; l.SetLODs(new[] { new LOD(.26f, new Renderer[] { near, head }), new LOD(.006f, new Renderer[] { far }) }); l.localReferencePoint = new Vector3(0, .9f, 0); l.size = 1.85f;
        }

        /// <summary>Resources/Film/People: six story women on the same adapter as the peers.</summary>
        static void BuildPeople(Material body, Shader shader, Texture2D detail, Texture2D skinNormal)
        {
            EnsureFolder(PrefabDir + "/People");
            for (int i = 0; i < People.Length; i++)
            {
                string name = People[i]; var meta = BakeHeadMeshAsset(name, RootDir + "/Data/People"); var data = CastBodyData.Read(name); var go = new GameObject(name);
                var sk = go.AddComponent<CastSkeleton>(); sk.BuildHierarchy(data.Rig, meta.EyeLocalPos + new Vector3(0, 0, .032f), true);
                (sk.Lean, sk.Slouch, sk.ArmsOut, sk.Rhythm) = name switch { "Dispatcher" => (-.35f, -.45f, .05f, .21f), "Mechanic" => (.75f, .10f, .35f, .47f), "Reporter" => (.25f, -.20f, .10f, .66f), "Vendor" => (-.15f, .30f, .45f, .09f), "Driver" => (-.85f, .25f, .20f, .78f), _ => (.60f, -.50f, .10f, .35f) };
                var bodyGo = new GameObject("BodyMesh"); bodyGo.transform.SetParent(go.transform, false); var r = bodyGo.AddComponent<SkinnedMeshRenderer>(); Skin(r, data, sk.GetBoneArray(), $"{BodyMeshDir}/{name}_Body.asset", sk.Hips, body);
                var head = Head(sk.HeadSocket, meta.Mesh, meta.People ? body : HeadMaterial(name, meta, shader, detail, skinNormal)); var face = go.AddComponent<CastFacialPerformance>(); face.Initialize(head, 3.1f + i * .31f, i * 1.3f + .2f, i * 2.3f + 11f);
                var mouth = new Vector3(0, -.006f, .112f); var voice = new GameObject("Voice").transform; voice.SetParent(go.transform, false); voice.localPosition = go.transform.InverseTransformPoint(sk.HeadSocket.TransformPoint(mouth));
                var peer = go.AddComponent<CastPeer>(); peer.Skeleton = sk; peer.Facial = face; peer.Voice = voice; peer.Mouth = mouth; peer.Seed = .47f + i * .71f; peer.Role = (Persona)(i + 1); peer.Habits = true;
                if (name == "Reporter")
                {
                    // The satchel is rigid and hangs from the hip; its strap is part of the jacket mesh and ends at the two rings.
                    var bag = new GameObject("Satchel", typeof(MeshFilter), typeof(MeshRenderer)); bag.transform.SetParent(sk.Hips, false); float s = sk.Scale; bag.GetComponent<MeshFilter>().sharedMesh = Prop("Bag"); bag.GetComponent<MeshRenderer>().sharedMaterial = PropMaterial("Bag");
                    bag.transform.localPosition = new Vector3(.226f, .905f - .1225f - .95f, 0) * s; bag.transform.localRotation = Quaternion.Euler(0, -90, 0) * Quaternion.Euler(3, 0, 0);
                }
                Levels(go, sk, name, body, r, head); go.SetActive(false); PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/People/{name}.prefab"); UnityEngine.Object.DestroyImmediate(go);
            }
        }

        /// <summary>Resources/Film/Local: what each player sees of his own body, and the figure that casts his shadow.</summary>
        static void BuildLocals(Material body)
        {
            EnsureFolder(PrefabDir + "/Local");
            for (int i = 0; i < Crew.Length; i++)
            {
                string name = Crew[i]; var data = CastBodyData.Read(name + "_Below"); var go = new GameObject(name); var sk = go.AddComponent<CastSkeleton>(); sk.BuildHierarchy(data.Rig, new Vector3(0, .064f, .127f), true); Bearing(sk, name);
                SkinnedMeshRenderer Add(string n, CastBodyData d, string asset) { var g = new GameObject(n); g.transform.SetParent(go.transform, false); var r = g.AddComponent<SkinnedMeshRenderer>(); Skin(r, d, sk.GetBoneArray(), $"{BodyMeshDir}/{asset}.asset", sk.Hips, body); return r; }
                Add("BodyMesh", data, name + "_Below").shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; Add("ShadowMesh", CastBodyData.Read(name + "_Far"), name + "_Far").shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                var peer = go.AddComponent<CastPeer>(); peer.Skeleton = sk; peer.Seed = .2f + i * .6f; go.SetActive(false); PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/Local/{name}.prefab"); UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static GameObject BuildNpcTemplate(
            Transform parent, string name, bool isGuard, Material body, Shader shader, Texture2D detailTex, Texture2D skinNormal, AnimatorController controller)
        {
            string[] outfits = isGuard ? new[] { "Guard" } : Street;
            string[] faces = isGuard ? new[] { "Guard0", "Guard1", "Guard2" } : outfits;
            var first = CastBodyData.Read(outfits[0]);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;
            var sk = go.AddComponent<CastSkeleton>();
            sk.BuildHierarchy(first.Rig, new Vector3(0, .064f, .127f), false);
            Bearing(sk, name);

            var bodyGo = new GameObject("BodyMesh");
            bodyGo.transform.SetParent(go.transform, false);
            var r = bodyGo.AddComponent<SkinnedMeshRenderer>();
            var bodies = new Mesh[outfits.Length];
            for (int i = outfits.Length - 1; i >= 0; i--)
            {
                Skin(r, CastBodyData.Read(outfits[i]), sk.GetBoneArray(), isGuard ? $"{BodyMeshDir}/GuardModel_Body.asset" : $"{BodyMeshDir}/Civilian_{outfits[i]}_Body.asset", sk.Hips, body);
                bodies[i] = r.sharedMesh;
            }
            var fits = new CastSkeleton.Fit[outfits.Length];
            for (int i = 0; i < outfits.Length; i++)
            {
                var probe = new GameObject("Fit").AddComponent<CastSkeleton>(); probe.BuildHierarchy(CastBodyData.Read(outfits[i]).Rig, new Vector3(0, .064f, .127f), false); fits[i] = probe.Measure(); UnityEngine.Object.DestroyImmediate(probe.gameObject);
            }
            var heads = new Mesh[faces.Length];
            for (int i = 0; i < faces.Length; i++)
                heads[i] = BakeHeadMeshAsset(faces[i], RootDir + "/Data/Crowd", isGuard ? (i == 0 ? "GuardModel" : $"Guard_Var{i}") : "Civilian_" + faces[i]).Mesh;
            var head = Head(sk.HeadSocket, heads[0], body);      // heads and bodies share one material and one set of pictures
            var facial = go.AddComponent<CastFacialPerformance>();
            facial.Initialize(head, isGuard ? 4f : 3.4f, isGuard ? .5f : 1.7f, isGuard ? 8.1f : 9.3f);

            var driver = go.AddComponent<CastNpcDriver>();
            driver.IsGuard = isGuard; driver.Skeleton = sk; driver.Facial = facial;
            driver.BodyRenderer = r; driver.HeadRenderer = head; driver.BodyVariants = isGuard ? null : bodies; driver.Fits = isGuard ? null : fits; driver.HeadVariants = heads;
            go.SetActive(false); // Binding contract: templates start inactive
            return go;
        }

        private static HeadMeta BakeHeadMeshAsset(string name, string dir = HeadsDataDir, string asset = null)
        {
            asset ??= name;
            string bytesPath = Path.Combine(Directory.GetCurrentDirectory(), dir, name + ".wshd.bytes");
            if (!File.Exists(bytesPath))
                throw new FileNotFoundException("Missing baked WSHD head data: " + bytesPath);

            byte[] raw = File.ReadAllBytes(bytesPath);
            using var ms = new MemoryStream(raw);
            using var r = new BinaryReader(ms);

            string magic = Encoding.ASCII.GetString(r.ReadBytes(4));
            if (magic != "WSHD") throw new InvalidDataException($"Invalid WSHD magic in {name}: {magic}");
            int version = r.ReadInt32();
            int vc = r.ReadInt32();
            int ic = r.ReadInt32();
            int bsCount = r.ReadInt32();
            int hasUv = r.ReadInt32();

            Vector3 eyePos = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            float eyeHalfSep = r.ReadSingle();
            float chinY = r.ReadSingle();
            float crownY = r.ReadSingle();
            Color skinLin = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), 1f);
            Color hairLin = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), 1f);

            var verts = new Vector3[vc];
            var norms = new Vector3[vc];
            var cols = new Color[vc];
            var uvs = new Vector2[vc];
            Vector3[] sheet = version >= 4 ? new Vector3[vc] : null; Vector2[] cloth = version >= 4 ? new Vector2[vc] : null;   // v4: picture layer, cloth type, roughness

            for (int i = 0; i < vc; i++)
            {
                verts[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                norms[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                float cr = r.ReadSingle();
                float cg = r.ReadSingle();
                float cb = r.ReadSingle();
                float ca = version >= 2 ? r.ReadSingle() : 0f; // v2 stores ear transmission mask in alpha!
                cols[i] = new Color(cr, cg, cb, ca);
                uvs[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                if (version >= 4) { sheet[i] = new Vector3(uvs[i].x, uvs[i].y, r.ReadSingle()); cloth[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); cols[i].a = 1f; }
            }

            var tris = new int[ic];
            for (int i = 0; i < ic; i++) tris[i] = r.ReadInt32();
            if (dir == HeadsDataDir)
            {
                bool[] drop = Repair(name, verts, norms, cols, tris.Length / 3, out var moved);
                tris = DropNeckCone(tris, verts, name, drop); verts = moved;
                // Scanned eyes are painted on. Mark them wet so they catch the real lights like everybody else's.
                for (int i = 0; i < vc; i++) { float ex = Mathf.Abs(Mathf.Abs(verts[i].x) - eyeHalfSep) / .0115f, ey = (verts[i].y - eyePos.y) / .0050f; if (ex * ex + ey * ey < 1 && verts[i].z > eyePos.z - .035f && verts[i].z < eyePos.z + .020f) cols[i].a = 2; }
            }

            var mesh = new Mesh
            {
                name = asset + "_Head",
                indexFormat = vc > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16
            };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetColors(cols);
            if (version >= 4) { mesh.SetUVs(0, sheet); mesh.SetUVs(1, cloth); mesh.SetUVs(2, verts); } else mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);

            // Bind 1-bone skinning to HeadSocket so Unity 6 URP ALWAYS evaluates BlendShapes in EditMode & PlayMode
            var bw = new BoneWeight[vc];
            for (int i = 0; i < vc; i++) bw[i] = new BoneWeight { boneIndex0 = 0, weight0 = 1f };
            mesh.boneWeights = bw;
            mesh.bindposes = new[] { Matrix4x4.identity };

            // Phase 2: exact 1.0x natural BlendShape scale (eliminates Phase 1 1.45x mouth tunnel distortion!)
            float bsScale = version >= 2 ? 1.0f : 1.05f;
            var zeroVecs = new Vector3[vc];
            for (int b = 0; b < bsCount; b++)
            {
                byte nameLen = r.ReadByte();
                string bsName = Encoding.UTF8.GetString(r.ReadBytes(nameLen));
                var deltas = new Vector3[vc];
                if (version >= 3)
                {
                    int n = r.ReadInt32(); var at = new int[n]; for (int i = 0; i < n; i++) at[i] = r.ReadInt32();
                    for (int i = 0; i < n; i++) deltas[at[i]] = new Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) * 1e-5f;
                }
                else for (int i = 0; i < vc; i++)
                {
                    deltas[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()) * bsScale;
                }
                mesh.AddBlendShapeFrame(bsName, 100f, deltas, zeroVecs, zeroVecs);
            }

            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            string assetPath = $"{HeadMeshDir}/{asset}_Head.asset";
            Mesh saved = SaveMeshAssetInPlace(mesh, assetPath);

            return new HeadMeta
            {
                Mesh = saved,
                EyeLocalPos = eyePos,
                EyeHalfSep = eyeHalfSep,
                ChinY = chinY,
                CrownY = crownY,
                SkinLinear = skinLin,
                HairLinear = hairLin,
                HasUV = hasUv != 0, People = version >= 4
            };
        }

        /// <summary>
        /// The Phase 2 files carry a separate 121-vertex lofted cone as a neck. The tailored body now has a real throat, so the
        /// cone is left out of the index buffer. Source bytes, vertex order and every blend shape stay exactly as they were.
        /// </summary>
        static int[] DropNeckCone(int[] tris, Vector3[] v, string name, bool[] drop)
        {
            var parent = new int[v.Length]; for (int i = 0; i < parent.Length; i++) parent[i] = i;
            int Root(int i) { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; }
            var at = new System.Collections.Generic.Dictionary<Vector3Int, int>();
            for (int i = 0; i < v.Length; i++)
            {
                var k = Vector3Int.RoundToInt(v[i] * 100000f);
                if (at.TryGetValue(k, out int j)) parent[Root(i)] = Root(j); else at[k] = i;
            }
            for (int i = 0; i < tris.Length; i += 3) { parent[Root(tris[i])] = Root(tris[i + 1]); parent[Root(tris[i + 1])] = Root(tris[i + 2]); }
            var size = new int[v.Length]; for (int i = 0; i < v.Length; i++) size[Root(i)]++;
            int cone = Array.IndexOf(size, 121);
            if (cone < 0) throw new InvalidDataException(name + ": expected the 121-vertex neck cone");
            var keep = new System.Collections.Generic.List<int>(tris.Length);
            for (int i = 0; i < tris.Length; i += 3) if (Root(tris[i]) != cone && !(drop != null && drop[i / 3])) { keep.Add(tris[i]); keep.Add(tris[i + 1]); keep.Add(tris[i + 2]); }
            return keep.ToArray();
        }

        /// <summary>Overlay from ArtSource/Cast/repair.py: loose triangles, a rim tucked into the throat, corrected colours. The scan file itself is untouched.</summary>
        static bool[] Repair(string name, Vector3[] v, Vector3[] n, Color[] c, int triangles, out Vector3[] moved)
        {
            moved = (Vector3[])v.Clone(); string path = Path.Combine(Directory.GetCurrentDirectory(), RootDir + "/Data/HeadRepairs", name + ".whrp.bytes"); if (!File.Exists(path)) return null;
            using var r = new BinaryReader(new MemoryStream(File.ReadAllBytes(path)));
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "WHRP" || r.ReadInt32() != v.Length || r.ReadInt32() != triangles) throw new InvalidDataException("Repair does not match the scan: " + name);
            var bits = r.ReadBytes((triangles + 7) / 8); var drop = new bool[triangles]; for (int i = 0; i < triangles; i++) drop[i] = (bits[i >> 3] >> (i & 7) & 1) != 0;
            for (int i = 0; i < v.Length; i++) moved[i] += new Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) * 1e-5f;
            for (int i = 0; i < v.Length; i++) c[i] = new Color(r.ReadUInt16() / 4096f, r.ReadUInt16() / 4096f, r.ReadUInt16() / 4096f, c[i].a);
            return drop;
        }

        private static AnimatorController BuildOrUpdateNpcAnimatorController()
        {
            string ctrlPath = AnimDir + "/CastNpc.controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (existing)
            {
                // Preserve existing GUID & ensure required parameters exist
                bool hasSpeed = false, hasAlert = false, hasDown = false;
                foreach (var p in existing.parameters)
                {
                    if (p.name == "Speed") hasSpeed = true;
                    else if (p.name == "Alert") hasAlert = true;
                    else if (p.name == "Down") hasDown = true;
                }
                if (!hasSpeed) existing.AddParameter("Speed", AnimatorControllerParameterType.Float);
                if (!hasAlert) existing.AddParameter("Alert", AnimatorControllerParameterType.Bool);
                if (!hasDown) existing.AddParameter("Down", AnimatorControllerParameterType.Bool);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Alert", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Down", AnimatorControllerParameterType.Bool);

            var sm = ctrl.layers[0].stateMachine;
            var idle = sm.AddState("Idle");
            var move = sm.AddState("Move");
            var alert = sm.AddState("Alert");
            var down = sm.AddState("Down");
            sm.defaultState = idle;

            var tMove = idle.AddTransition(move);
            tMove.AddCondition(AnimatorConditionMode.Greater, 0.25f, "Speed");
            tMove.hasExitTime = false;

            var tIdle = move.AddTransition(idle);
            tIdle.AddCondition(AnimatorConditionMode.Less, 0.15f, "Speed");
            tIdle.hasExitTime = false;

            var tAlert = sm.AddAnyStateTransition(alert);
            tAlert.AddCondition(AnimatorConditionMode.If, 0f, "Alert");
            tAlert.AddCondition(AnimatorConditionMode.IfNot, 0f, "Down");
            tAlert.canTransitionToSelf = false;

            var tDown = sm.AddAnyStateTransition(down);
            tDown.AddCondition(AnimatorConditionMode.If, 0f, "Down");
            tDown.canTransitionToSelf = false;

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static void ConfigureTextures()
        {
            foreach (string fname in new[] { "Face_Gomaa.png", "Face_Seif.png" })
            {
                string path = TexDir + "/" + fname;
                if (AssetImporter.GetAtPath(path) is TextureImporter ti)
                {
                    bool changed = false;
                    if (ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; changed = true; }
                    if (!ti.sRGBTexture) { ti.sRGBTexture = true; changed = true; }
                    if (ti.maxTextureSize < 1024) { ti.maxTextureSize = 1024; changed = true; }
                    if (ti.textureCompression != TextureImporterCompression.Uncompressed) { ti.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                    if (changed) ti.SaveAndReimport();
                }
            }

            foreach (string nName in new[] { "Tex_Cloth_Normal.png", "Tex_Denim_Normal.png", "Tex_Skin_Normal.png" })
            {
                string path = TexDir + "/" + nName;
                if (AssetImporter.GetAtPath(path) is TextureImporter ti)
                {
                    bool changed = false;
                    if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; changed = true; }
                    if (ti.wrapMode != TextureWrapMode.Repeat) { ti.wrapMode = TextureWrapMode.Repeat; changed = true; }
                    if (changed) ti.SaveAndReimport();
                }
            }

            // Weaves hold a normal in RG, height in B and cavity in A: linear, repeating, trilinear, never sRGB.
            foreach (string w in new[] { "Cotton", "Denim", "Knit", "Leather" }) Import($"Tex_Weave_{w}.png", false, TextureWrapMode.Repeat, 512, 4);
            foreach (string p in People) Import($"Face_{p}.png", true, TextureWrapMode.Repeat, 1024, 4);
            void Import(string file, bool color, TextureWrapMode wrap, int max, int aniso)
            {
                if (AssetImporter.GetAtPath(TexDir + "/" + file) is not TextureImporter t) throw new FileNotFoundException(file);
                if (t.sRGBTexture == color && t.wrapMode == wrap && t.maxTextureSize == max && t.anisoLevel == aniso && t.textureCompression == TextureImporterCompression.CompressedHQ && !t.alphaIsTransparency) return;
                t.textureType = TextureImporterType.Default; t.sRGBTexture = color; t.wrapMode = wrap; t.maxTextureSize = max; t.anisoLevel = aniso; t.filterMode = FilterMode.Trilinear; t.textureCompression = TextureImporterCompression.CompressedHQ; t.alphaIsTransparency = false; t.mipmapEnabled = true; t.SaveAndReimport();
            }

            string smoothPath = TexDir + "/Tex_Cloth_Smoothness.png";
            if (AssetImporter.GetAtPath(smoothPath) is TextureImporter sti)
            {
                bool changed = false;
                if (sti.sRGBTexture) { sti.sRGBTexture = false; changed = true; }
                if (sti.wrapMode != TextureWrapMode.Repeat) { sti.wrapMode = TextureWrapMode.Repeat; changed = true; }
                if (changed) sti.SaveAndReimport();
            }
        }

        private static Material CreateOrUpdateMat(
            string matName, Shader shader, Texture2D baseMap, Texture2D detailMap,
            Texture2D bumpMap, Texture2D smoothMap,
            Color baseColor, float useVertColor, float smoothness, float metallic,
            float wrapDiffuse, float detailStrength, float ambientBoost,
            float bumpScale, float bumpTiling, float earTransmission, float rainWetness)
        {
            string path = $"{MatDir}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetTexture("_BaseMap", baseMap);
            mat.SetTexture("_DetailMap", detailMap);
            mat.SetTexture("_BumpMap", bumpMap);
            mat.SetTexture("_SmoothnessMap", smoothMap);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_UseVertexColor", useVertColor);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_WrapDiffuse", wrapDiffuse);
            mat.SetFloat("_DetailStrength", detailStrength);
            mat.SetFloat("_AmbientBoost", ambientBoost);
            mat.SetFloat("_BumpScale", bumpMap ? bumpScale : 0f);
            mat.SetFloat("_BumpTiling", bumpTiling);
            mat.SetFloat("_EarTransmission", earTransmission);
            mat.SetFloat("_RainWetness", rainWetness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Updates an existing Mesh asset in place using Mesh.Clear() + public buffer copy so its .meta GUID
        /// is 100% preserved WITHOUT EditorUtility.CopySerialized binary vertex-stream corruption!
        /// </summary>
        private static Mesh SaveMeshAssetInPlace(Mesh newMesh, string assetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing)
            {
                string origName = newMesh.name;
                existing.Clear(false);
                existing.name = origName;
                existing.indexFormat = newMesh.indexFormat;
                existing.vertices = newMesh.vertices;
                existing.normals = newMesh.normals;
                if (newMesh.tangents != null && newMesh.tangents.Length == newMesh.vertexCount)
                    existing.tangents = newMesh.tangents;
                if (newMesh.GetVertexAttributeDimension(UnityEngine.Rendering.VertexAttribute.TexCoord0) == 3) { var sheet = new System.Collections.Generic.List<Vector3>(); newMesh.GetUVs(0, sheet); existing.SetUVs(0, sheet); }      // picture and layer
                else if (newMesh.uv != null && newMesh.uv.Length == newMesh.vertexCount)
                    existing.uv = newMesh.uv;
                var fabric = new System.Collections.Generic.List<Vector2>(); newMesh.GetUVs(1, fabric);
                if (fabric.Count == newMesh.vertexCount) existing.SetUVs(1, fabric);
                var cut = new System.Collections.Generic.List<Vector3>(); newMesh.GetUVs(2, cut);
                if (cut.Count == newMesh.vertexCount) existing.SetUVs(2, cut);
                if (newMesh.colors != null && newMesh.colors.Length == newMesh.vertexCount)
                    existing.colors = newMesh.colors;
                existing.triangles = newMesh.triangles;
                if (newMesh.boneWeights != null && newMesh.boneWeights.Length == newMesh.vertexCount)
                    existing.boneWeights = newMesh.boneWeights;
                if (newMesh.bindposes != null && newMesh.bindposes.Length > 0)
                    existing.bindposes = newMesh.bindposes;

                int bsCount = newMesh.blendShapeCount;
                if (bsCount > 0)
                {
                    int vc = newMesh.vertexCount;
                    var dv = new Vector3[vc];
                    var dn = new Vector3[vc];
                    var dt = new Vector3[vc];
                    for (int b = 0; b < bsCount; b++)
                    {
                        string bsName = newMesh.GetBlendShapeName(b);
                        int frames = newMesh.GetBlendShapeFrameCount(b);
                        for (int f = 0; f < frames; f++)
                        {
                            float w = newMesh.GetBlendShapeFrameWeight(b, f);
                            newMesh.GetBlendShapeFrameVertices(b, f, dv, dn, dt);
                            existing.AddBlendShapeFrame(bsName, w, dv, dn, dt);
                        }
                    }
                }

                existing.RecalculateBounds();
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(newMesh);
                return existing;
            }
            AssetDatabase.CreateAsset(newMesh, assetPath);
            return AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        }

        private static Texture2D LoadTex(string filename) => AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/" + filename);
        private static AudioClip LoadClip(string filename) => AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/" + filename);

        private static void EnsureFolder(string assetFolder)
        {
            string[] parts = assetFolder.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}
