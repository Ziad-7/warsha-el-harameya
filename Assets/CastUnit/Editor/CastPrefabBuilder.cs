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

        private struct HeadMeta
        {
            public Mesh Mesh;
            public Vector3 EyeLocalPos;
            public float EyeHalfSep;
            public float ChinY;
            public float CrownY;
            public Color SkinLinear;
            public Color HairLinear;
            public bool HasUV;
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
            Material captorSleeveMat = CreateOrUpdateMat("Mat_CaptorSleeve", charShader, LoadTex("Tex_Jacket_Charcoal.png"), detailTex, clothNormal, clothSmooth,
                new Color(0.14f, 0.16f, 0.18f), 0f, 0.16f, 0.0f, 0.05f, 0.20f, 0.06f, 0.50f, 5f, 0f, 0.08f);
            Material captorSkinMat = CreateOrUpdateMat("Mat_CaptorSkin", charShader, LoadTex("Tex_Skin_Warm.png"), detailTex, skinNormal, null,
                new Color(0.74f, 0.56f, 0.44f), 0f, 0.22f, 0.0f, 0.24f, 0.06f, 0.10f, 0.20f, 6f, 0f, 0.04f);
            Material payrollCaseMat = CreateOrUpdateMat("Mat_PayrollCase", charShader, null, detailTex, null, clothSmooth,
                new Color(0.82f, 0.64f, 0.14f), 0f, 0.48f, 0.42f, 0.05f, 0.10f, 0.12f, 0f, 4f, 0f, 0.12f);

            // Build root GameObject for Cast.prefab
            var root = new GameObject("Cast");
            var director = root.AddComponent<CastDirector>();
            director.DarkMetalMat = darkMetalMat;
            director.BrushedMetalMat = brushedMetalMat;
            director.CassetteMat = cassetteMat;
            director.DeskWoodMat = deskWoodMat;
            director.CaptorSleeveMat = captorSleeveMat;
            director.CaptorSkinMat = captorSkinMat;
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

            // Build all 7 real team cast actors (Mission 01 lead 4 + extended 3 preserved for later missions)
            director.Ziad = BuildTeamActor(root.transform, "Ziad", WardrobeStyle.ZiadRedJacket, charShader, detailTex, clothNormal, skinNormal, clothSmooth, brushedMetalMat, darkMetalMat, 3.6f, 0.4f, 1.1f);
            director.Seif = BuildTeamActor(root.transform, "Seif", WardrobeStyle.SeifSandJacket, charShader, detailTex, clothNormal, skinNormal, clothSmooth, brushedMetalMat, darkMetalMat, 3.1f, 1.5f, 2.3f, attachWatch: true);
            director.Gomaa = BuildTeamActor(root.transform, "Gomaa", WardrobeStyle.GomaaBlueWorkShirt, charShader, detailTex, denimNormal, skinNormal, clothSmooth, brushedMetalMat, darkMetalMat, 4.3f, 2.2f, 3.7f);
            director.Hesham = BuildTeamActor(root.transform, "Hesham", WardrobeStyle.HeshamDetaineeShirt, charShader, detailTex, clothNormal, skinNormal, clothSmooth, brushedMetalMat, darkMetalMat, 3.4f, 0.9f, 4.5f, attachHandcuffs: true);

            director.Essmat = BuildTeamActor(root.transform, "Essmat", WardrobeStyle.EssmatCharcoalHoodie, charShader, detailTex, clothNormal, skinNormal, clothSmooth, brushedMetalMat, darkMetalMat, 3.8f, 1.1f, 5.2f);
            director.Fathallah = BuildTeamActor(root.transform, "Fathallah", WardrobeStyle.FathallahTealJacket, charShader, detailTex, clothNormal, skinNormal, clothSmooth, brushedMetalMat, darkMetalMat, 4.1f, 2.7f, 6.1f);
            director.Wageeh = BuildTeamActor(root.transform, "Wageeh", WardrobeStyle.WageehCreamJacket, charShader, detailTex, clothNormal, skinNormal, clothSmooth, brushedMetalMat, darkMetalMat, 3.5f, 0.2f, 7.4f);

            director.Essmat.gameObject.SetActive(false);
            director.Fathallah.gameObject.SetActive(false);
            director.Wageeh.gameObject.SetActive(false);

            // Build First-Person Jacketed Arms (Ziad) — baseMap=null so vertex-colored skin & red jacket match 3P Ziad!
            Material fpArmsMat = CreateOrUpdateMat("Mat_FP_Arms", charShader, null, detailTex, clothNormal, clothSmooth,
                Color.white, 1f, 0.22f, 0.0f, 0.18f, 0.22f, 0.14f, 0.52f, 6f, 0f, 0.10f);
            var fpArms = FirstPersonArmsController.Create(root.transform, fpArmsMat, brushedMetalMat, darkMetalMat);
            Mesh savedFpMesh = SaveMeshAssetInPlace(fpArms.ArmsRenderer.sharedMesh, BodyMeshDir + "/Ziad_FP_Arms.asset");
            fpArms.ArmsRenderer.sharedMesh = savedFpMesh;
            fpArms.SetVisible(false);
            director.FirstPersonArms = fpArms;

            // Build Inactive GuardModel (3 distinct head variants) & CivilianModel (6 modular 2006 Egyptian archetypes)
            director.GuardTemplate = BuildNpcTemplate(root.transform, "GuardModel", true, WardrobeStyle.GuardUniform, charShader, detailTex, denimNormal, skinNormal, clothSmooth, npcController);
            director.CivilianTemplate = BuildNpcTemplate(root.transform, "CivilianModel", false, WardrobeStyle.CivilianMillWorker, charShader, detailTex, clothNormal, skinNormal, clothSmooth, npcController);

            // Validate zero cameras or AudioListeners inside Cast.prefab
            if (root.GetComponentsInChildren<Camera>(true).Length > 0)
                throw new InvalidOperationException("Cast.prefab must NOT contain any Camera!");
            if (root.GetComponentsInChildren<AudioListener>(true).Length > 0)
                throw new InvalidOperationException("Cast.prefab must NOT contain any AudioListener!");

            // Save self-contained Cast.prefab IN PLACE (preserves Cast.prefab GUID!)
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            UnityEngine.Object.DestroyImmediate(root);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[CastPrefabBuilder] Phase 2 build complete: 7 WSHD v2 heads, rebuilt bodies, cloth/skin normals, FP arms, 6 modular civilian archetypes -> " + PrefabPath);
        }

        private static CastActor BuildTeamActor(
            Transform parent, string name, WardrobeStyle style,
            Shader shader, Texture2D detailTex, Texture2D bodyNormal, Texture2D skinNormal, Texture2D smoothMap,
            Material metalMat, Material darkMat,
            float blinkPeriod, float blinkPhase, float speechSeed,
            bool attachWatch = false, bool attachHandcuffs = false)
        {
            HeadMeta meta = BakeHeadMeshAsset(name);
            Color skinSrgb = meta.SkinLinear.gamma;
            var spec = WardrobeSpec.ForStyle(style, skinSrgb);

            var actorGo = new GameObject(name);
            actorGo.transform.SetParent(parent, false);
            var actor = actorGo.AddComponent<CastActor>();
            actor.CharacterName = name;
            actor.EyeLocalOffset = meta.EyeLocalPos;

            var sk = actorGo.AddComponent<CastSkeleton>();
            sk.BuildHierarchy(spec.HeightScale, meta.EyeLocalPos.y, meta.EyeLocalPos.z + 0.032f);
            actor.Skeleton = sk;

            // 1. Rebuilt Full Body Mesh (GUID-safe in-place update)
            Mesh bodyMesh = CastBodyMeshBuilder.BuildBodyMesh(name + "_Body", sk, spec);
            string bodyPath = $"{BodyMeshDir}/{name}_Body.asset";
            Mesh savedBody = SaveMeshAssetInPlace(bodyMesh, bodyPath);

            Material bodyMat = CreateOrUpdateMat($"Mat_Body_{name}", shader, null, detailTex, bodyNormal, smoothMap,
                Color.white, 1f, 0.22f, 0.0f, 0.10f, 0.26f, 0.10f, 0.58f, 6f, 0f, 0.12f);

            var bodyGo = new GameObject("BodyMesh");
            bodyGo.transform.SetParent(actorGo.transform, false);
            var bodySmr = bodyGo.AddComponent<SkinnedMeshRenderer>();
            bodySmr.sharedMesh = savedBody;
            bodySmr.bones = sk.GetBoneArray();
            bodySmr.rootBone = sk.Hips;
            bodySmr.sharedMaterial = bodyMat;
            bodySmr.updateWhenOffscreen = true;
            actor.BodyRenderer = bodySmr;

            // 2. Scanned WSHD v2 Head Mesh (skin wrap + restrained thin-ear transmission from real scene lights!)
            Texture2D faceTex = meta.HasUV ? LoadTex($"Face_{name}.png") : null;
            Material headMat = CreateOrUpdateMat(
                $"Mat_Head_{name}", shader, faceTex, detailTex, skinNormal, null,
                Color.white, 1f, 0.22f, 0.0f, 0.28f, 0.05f, 0.12f, 0.22f, 7f, 0.36f, 0.05f);

            var headGo = new GameObject("HeadMesh");
            headGo.transform.SetParent(sk.HeadSocket, false);
            var headSmr = headGo.AddComponent<SkinnedMeshRenderer>();
            headSmr.sharedMesh = meta.Mesh;
            headSmr.bones = new[] { sk.HeadSocket };
            headSmr.rootBone = sk.HeadSocket;
            headSmr.sharedMaterial = headMat;
            headSmr.updateWhenOffscreen = true;
            headSmr.forceMatrixRecalculationPerRender = true;
            actor.HeadRenderer = headSmr;

            // 3. Facial Performance & flush Eyelid Overlays
            Material lidMat = CreateOrUpdateMat($"Mat_Eyelid_{name}", shader, null, detailTex, skinNormal, null,
                skinSrgb * 0.92f, 0f, 0.16f, 0.0f, 0.26f, 0.04f, 0.12f, 0.15f, 5f, 0f, 0f);
            var facial = actorGo.AddComponent<CastFacialPerformance>();
            facial.Initialize(headSmr, meta.EyeLocalPos.y, meta.EyeLocalPos.z, meta.EyeHalfSep, skinSrgb, lidMat, blinkPeriod, blinkPhase, speechSeed);
            actor.Facial = facial;

            // 4. Character-Specific Hero Props
            if (attachWatch && sk.WatchSocketL)
            {
                CastPropsBuilder.AttachWristwatch(sk.ForearmL, sk.WatchSocketL.localPosition, metalMat, darkMat);
            }
            if (attachHandcuffs && sk.CuffSocketL && sk.CuffSocketR)
            {
                var cuffsGo = CastPropsBuilder.CreateHandcuffs(sk.CuffSocketL, sk.CuffSocketR, metalMat);
                actor.Handcuffs = cuffsGo.GetComponent<HandcuffBridge>();
            }

            return actor;
        }

        private static GameObject BuildNpcTemplate(
            Transform parent, string name, bool isGuard, WardrobeStyle defaultStyle,
            Shader shader, Texture2D detailTex, Texture2D bodyNormal, Texture2D skinNormal, Texture2D smoothMap,
            AnimatorController controller)
        {
            Color skin = isGuard ? new Color(0.74f, 0.56f, 0.43f) : new Color(0.77f, 0.58f, 0.45f);
            Color hair = new Color(0.10f, 0.09f, 0.08f);
            var spec = WardrobeSpec.ForStyle(defaultStyle, skin);

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;

            var sk = go.AddComponent<CastSkeleton>();
            sk.BuildHierarchy(spec.HeightScale, 0.064f, 0.095f);

            Mesh defaultBody = SaveMeshAssetInPlace(
                CastBodyMeshBuilder.BuildBodyMesh(name + "_Body", sk, spec),
                $"{BodyMeshDir}/{name}_Body.asset");

            Mesh defaultHead = SaveMeshAssetInPlace(
                CastBodyMeshBuilder.BuildFictionalHeadMesh(name + "_Head", skin, hair, isGuard, hasMustache: isGuard, seed: isGuard ? 101 : 202),
                $"{HeadMeshDir}/{name}_Head.asset");

            Material bodyMat = CreateOrUpdateMat($"Mat_Body_{name}", shader, null, detailTex, bodyNormal, smoothMap,
                Color.white, 1f, 0.20f, 0.0f, 0.08f, 0.26f, 0.10f, 0.52f, 6f, 0f, 0.10f);
            Material headMat = CreateOrUpdateMat($"Mat_Head_{name}", shader, null, detailTex, skinNormal, null,
                Color.white, 1f, 0.20f, 0.0f, 0.24f, 0.06f, 0.12f, 0.20f, 6f, 0.30f, 0.04f);
            Material lidMat = CreateOrUpdateMat($"Mat_Eyelid_{name}", shader, null, detailTex, skinNormal, null,
                skin * 0.92f, 0f, 0.15f, 0.0f, 0.22f, 0.04f, 0.12f, 0.12f, 5f, 0f, 0f);

            var bodyGo = new GameObject("BodyMesh");
            bodyGo.transform.SetParent(go.transform, false);
            var bodySmr = bodyGo.AddComponent<SkinnedMeshRenderer>();
            bodySmr.sharedMesh = defaultBody;
            bodySmr.bones = sk.GetBoneArray();
            bodySmr.rootBone = sk.Hips;
            bodySmr.sharedMaterial = bodyMat;
            bodySmr.updateWhenOffscreen = true;

            var headGo = new GameObject("HeadMesh");
            headGo.transform.SetParent(sk.HeadSocket, false);
            var headSmr = headGo.AddComponent<SkinnedMeshRenderer>();
            headSmr.sharedMesh = defaultHead;
            headSmr.bones = new[] { sk.HeadSocket };
            headSmr.rootBone = sk.HeadSocket;
            headSmr.sharedMaterial = headMat;
            headSmr.updateWhenOffscreen = true;
            headSmr.forceMatrixRecalculationPerRender = true;

            var facial = go.AddComponent<CastFacialPerformance>();
            facial.Initialize(headSmr, 0.064f, 0.095f, 0.031f, skin, lidMat, isGuard ? 4.0f : 3.4f, isGuard ? 0.5f : 1.7f, isGuard ? 8.1f : 9.3f);

            var driver = go.AddComponent<CastNpcDriver>();
            driver.IsGuard = isGuard;
            driver.Skeleton = sk;
            driver.Facial = facial;
            driver.BodyRenderer = bodySmr;
            driver.HeadRenderer = headSmr;

            if (!isGuard)
            {
                // Bake 6 genuinely distinct modular 2006 Egyptian civilian body & head meshes!
                WardrobeStyle[] civStyles =
                {
                    WardrobeStyle.CivilianMillWorker,
                    WardrobeStyle.CivilianMarketVendor,
                    WardrobeStyle.CivilianCommuter,
                    WardrobeStyle.CivilianDriver,
                    WardrobeStyle.CivilianDockLoader,
                    WardrobeStyle.CivilianElderResident
                };
                string[] civIds = { "MillWorker", "MarketVendor", "Commuter", "MicrobusDriver", "DockLoader", "ElderResident" };
                Color[] civSkins =
                {
                    new Color(0.75f, 0.56f, 0.42f),
                    new Color(0.70f, 0.51f, 0.37f),
                    new Color(0.79f, 0.61f, 0.48f),
                    new Color(0.72f, 0.53f, 0.39f),
                    new Color(0.67f, 0.48f, 0.35f),
                    new Color(0.74f, 0.57f, 0.45f)
                };
                Color[] civHairs =
                {
                    new Color(0.09f, 0.08f, 0.07f),
                    new Color(0.11f, 0.10f, 0.09f),
                    new Color(0.13f, 0.11f, 0.09f),
                    new Color(0.08f, 0.08f, 0.08f),
                    new Color(0.12f, 0.11f, 0.10f),
                    new Color(0.56f, 0.55f, 0.54f) // Silver-grey hair for elder resident!
                };
                bool[] civStache = { true, true, false, true, false, true };

                var bodyVars = new Mesh[civStyles.Length];
                var headVars = new Mesh[civStyles.Length];
                for (int i = 0; i < civStyles.Length; i++)
                {
                    var cSpec = WardrobeSpec.ForStyle(civStyles[i], civSkins[i]);
                    cSpec.HeightScale = spec.HeightScale; // Keep consistent bindpose with shared CivilianModel skeleton!
                    bodyVars[i] = SaveMeshAssetInPlace(
                        CastBodyMeshBuilder.BuildBodyMesh($"Civilian_{civIds[i]}_Body", sk, cSpec),
                        $"{BodyMeshDir}/Civilian_{civIds[i]}_Body.asset");

                    headVars[i] = SaveMeshAssetInPlace(
                        CastBodyMeshBuilder.BuildFictionalHeadMesh($"Civilian_{civIds[i]}_Head", civSkins[i], civHairs[i], isGuardCap: false, hasMustache: civStache[i], seed: 300 + i * 37),
                        $"{HeadMeshDir}/Civilian_{civIds[i]}_Head.asset");
                }
                driver.BodyVariants = bodyVars;
                driver.HeadVariants = headVars;
                bodySmr.sharedMesh = bodyVars[0];
                headSmr.sharedMesh = headVars[0];
            }
            else
            {
                // 3 distinct fictional guard heads so patrol pairs don't look like clones
                Color[] gSkins =
                {
                    new Color(0.74f, 0.56f, 0.43f),
                    new Color(0.68f, 0.50f, 0.37f),
                    new Color(0.78f, 0.60f, 0.47f)
                };
                var gHeads = new Mesh[3];
                gHeads[0] = defaultHead;
                for (int i = 1; i < 3; i++)
                {
                    gHeads[i] = SaveMeshAssetInPlace(
                        CastBodyMeshBuilder.BuildFictionalHeadMesh($"Guard_Var{i}_Head", gSkins[i], new Color(0.10f, 0.09f, 0.08f), isGuardCap: true, hasMustache: i != 2, seed: 101 + i * 41),
                        $"{HeadMeshDir}/Guard_Var{i}_Head.asset");
                }
                driver.HeadVariants = gHeads;
            }

            go.SetActive(false); // Binding contract: GuardModel and CivilianModel templates start inactive!
            return go;
        }

        private static HeadMeta BakeHeadMeshAsset(string name)
        {
            string bytesPath = Path.Combine(Directory.GetCurrentDirectory(), HeadsDataDir, name + ".wshd.bytes");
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
            }

            var tris = new int[ic];
            for (int i = 0; i < ic; i++) tris[i] = r.ReadInt32();

            var mesh = new Mesh
            {
                name = name + "_Head",
                indexFormat = vc > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16
            };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetColors(cols);
            mesh.SetUVs(0, uvs);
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
                for (int i = 0; i < vc; i++)
                {
                    deltas[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()) * bsScale;
                }
                mesh.AddBlendShapeFrame(bsName, 100f, deltas, zeroVecs, zeroVecs);
            }

            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            string assetPath = $"{HeadMeshDir}/{name}_Head.asset";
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
                HasUV = hasUv != 0
            };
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
                if (newMesh.uv != null && newMesh.uv.Length == newMesh.vertexCount)
                    existing.uv = newMesh.uv;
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
