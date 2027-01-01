using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Harameya.Cast.Editor
{
    /// <summary>
    /// Bakes all 7 scanned WSHD heads into native Unity Mesh assets (with 10 BlendShapes),
    /// creates URP CastCharacterLit materials, builds the NPC AnimatorController (Speed, Alert, Down),
    /// assembles all 7 rigged full-body actors + FP arms + GuardModel + CivilianModel,
    /// and saves the self-contained production prefab Assets/CastUnit/Resources/Film/Cast.prefab.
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

            ConfigureFaceTextures();

            Shader charShader = Shader.Find("Harameya/CastCharacterLit");
            if (!charShader)
                throw new InvalidOperationException("Missing shader Harameya/CastCharacterLit!");

            Texture2D detailTex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/Tex_Fabric_Detail.png");
            var npcController = BuildNpcAnimatorController();

            // Shared prop & accessory materials
            Material darkMetalMat = CreateOrUpdateMat("Mat_DarkMetal", charShader, null, detailTex, new Color(0.11f, 0.12f, 0.13f), 0f, 0.45f, 0.65f, 0.0f, 0.10f, 0.08f);
            Material brushedMetalMat = CreateOrUpdateMat("Mat_BrushedMetal", charShader, null, detailTex, new Color(0.72f, 0.74f, 0.76f), 0f, 0.68f, 0.85f, 0.0f, 0.12f, 0.15f);
            Material cassetteMat = CreateOrUpdateMat("Mat_Cassette", charShader, LoadTex("Tex_Cassette_2006.png"), detailTex, Color.white, 0f, 0.35f, 0.05f, 0.05f, 0.06f, 0.12f);
            Material deskWoodMat = CreateOrUpdateMat("Mat_DeskWood", charShader, LoadTex("Tex_Leather_Scuffed.png"), detailTex, new Color(0.45f, 0.33f, 0.22f), 0f, 0.20f, 0.0f, 0.05f, 0.18f, 0.10f);
            Material captorSleeveMat = CreateOrUpdateMat("Mat_CaptorSleeve", charShader, LoadTex("Tex_Jacket_Charcoal.png"), detailTex, new Color(0.14f, 0.16f, 0.18f), 0f, 0.16f, 0.0f, 0.05f, 0.22f, 0.08f);
            Material captorSkinMat = CreateOrUpdateMat("Mat_CaptorSkin", charShader, LoadTex("Tex_Skin_Warm.png"), detailTex, new Color(0.74f, 0.56f, 0.44f), 0f, 0.22f, 0.0f, 0.22f, 0.10f, 0.12f);
            Material payrollCaseMat = CreateOrUpdateMat("Mat_PayrollCase", charShader, null, detailTex, new Color(0.82f, 0.64f, 0.14f), 0f, 0.45f, 0.42f, 0.05f, 0.12f, 0.14f);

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
            director.Ziad = BuildTeamActor(root.transform, "Ziad", WardrobeStyle.ZiadRedJacket, "Tex_Jacket_WeatheredRed.png", charShader, detailTex, brushedMetalMat, darkMetalMat, 3.6f, 0.4f, 1.1f);
            director.Seif = BuildTeamActor(root.transform, "Seif", WardrobeStyle.SeifSandJacket, "Tex_Jacket_Sand.png", charShader, detailTex, brushedMetalMat, darkMetalMat, 3.1f, 1.5f, 2.3f, attachWatch: true);
            director.Gomaa = BuildTeamActor(root.transform, "Gomaa", WardrobeStyle.GomaaBlueWorkShirt, "Tex_Shirt_WorkBlue.png", charShader, detailTex, brushedMetalMat, darkMetalMat, 4.3f, 2.2f, 3.7f);
            director.Hesham = BuildTeamActor(root.transform, "Hesham", WardrobeStyle.HeshamDetaineeShirt, "Tex_Shirt_DetaineeGrey.png", charShader, detailTex, brushedMetalMat, darkMetalMat, 3.4f, 0.9f, 4.5f, attachHandcuffs: true);

            director.Essmat = BuildTeamActor(root.transform, "Essmat", WardrobeStyle.EssmatCharcoalHoodie, "Tex_Jacket_Charcoal.png", charShader, detailTex, brushedMetalMat, darkMetalMat, 3.8f, 1.1f, 5.2f);
            director.Fathallah = BuildTeamActor(root.transform, "Fathallah", WardrobeStyle.FathallahTealJacket, "Tex_Jacket_Teal.png", charShader, detailTex, brushedMetalMat, darkMetalMat, 4.1f, 2.7f, 6.1f);
            director.Wageeh = BuildTeamActor(root.transform, "Wageeh", WardrobeStyle.WageehCreamJacket, "Tex_Jacket_Cream.png", charShader, detailTex, brushedMetalMat, darkMetalMat, 3.5f, 0.2f, 7.4f);

            // Park extended cast off-stage & inactive in Mission 01 prefab
            director.Essmat.gameObject.SetActive(false);
            director.Fathallah.gameObject.SetActive(false);
            director.Wageeh.gameObject.SetActive(false);

            // Build First-Person Jacketed Arms (Ziad)
            Material fpArmsMat = CreateOrUpdateMat("Mat_FP_Arms", charShader, LoadTex("Tex_Fabric_Detail.png"), detailTex, Color.white, 1f, 0.20f, 0.0f, 0.16f, 0.22f, 0.12f);
            var fpArms = FirstPersonArmsController.Create(root.transform, fpArmsMat, brushedMetalMat, darkMetalMat);
            SaveMeshAsset(fpArms.ArmsRenderer.sharedMesh, BodyMeshDir + "/Ziad_FP_Arms.asset");
            fpArms.ArmsRenderer.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(BodyMeshDir + "/Ziad_FP_Arms.asset");
            fpArms.SetVisible(false);
            director.FirstPersonArms = fpArms;

            // Build Inactive GuardModel & CivilianModel Templates (original fictional faces + Animator Speed/Alert/Down)
            director.GuardTemplate = BuildNpcTemplate(root.transform, "GuardModel", true, WardrobeStyle.GuardUniform, "Tex_Uniform_Guard.png", charShader, detailTex, npcController);
            director.CivilianTemplate = BuildNpcTemplate(root.transform, "CivilianModel", false, WardrobeStyle.CivilianCasual, "Tex_Civilian_Olive.png", charShader, detailTex, npcController);

            // Validate zero cameras or AudioListeners inside Cast.prefab
            if (root.GetComponentsInChildren<Camera>(true).Length > 0)
                throw new InvalidOperationException("Cast.prefab must NOT contain any Camera!");
            if (root.GetComponentsInChildren<AudioListener>(true).Length > 0)
                throw new InvalidOperationException("Cast.prefab must NOT contain any AudioListener!");

            // Save self-contained Cast.prefab (active root!)
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            UnityEngine.Object.DestroyImmediate(root);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[CastPrefabBuilder] Successfully baked all 7 team heads, bodies, FP arms, NPC templates, and saved " + PrefabPath);
        }

        private static CastActor BuildTeamActor(
            Transform parent, string name, WardrobeStyle style, string fabricTexName,
            Shader shader, Texture2D detailTex, Material metalMat, Material darkMat,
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
            // Place EyesAnchor slightly proud (+0.032m) of facial surface so camera match at ZiadEyes never near-clips nose/glasses!
            sk.BuildHierarchy(spec.HeightScale, meta.EyeLocalPos.y, meta.EyeLocalPos.z + 0.032f);
            actor.Skeleton = sk;

            // 1. Skinned Full Body Mesh
            Mesh bodyMesh = CastBodyMeshBuilder.BuildBodyMesh(name + "_Body", sk, spec);
            string bodyPath = $"{BodyMeshDir}/{name}_Body.asset";
            SaveMeshAsset(bodyMesh, bodyPath);
            Mesh savedBody = AssetDatabase.LoadAssetAtPath<Mesh>(bodyPath);

            // Note: body uses vertex colors for garment zones modulated by fabric detail texture
            Material bodyMat = CreateOrUpdateMat($"Mat_Body_{name}", shader, null, detailTex, Color.white, 1f, 0.20f, 0.0f, 0.10f, 0.30f, 0.12f);

            var bodyGo = new GameObject("BodyMesh");
            bodyGo.transform.SetParent(actorGo.transform, false);
            var bodySmr = bodyGo.AddComponent<SkinnedMeshRenderer>();
            bodySmr.sharedMesh = savedBody;
            bodySmr.bones = sk.GetBoneArray();
            bodySmr.rootBone = sk.Hips;
            bodySmr.sharedMaterial = bodyMat;
            bodySmr.updateWhenOffscreen = true;
            actor.BodyRenderer = bodySmr;

            // 2. Scanned Head Mesh (SkinnedMeshRenderer bound to HeadSocket 1-bone rig so GPU/CPU BlendShapes ALWAYS update!)
            Texture2D faceTex = meta.HasUV ? LoadTex($"Face_{name}.png") : null;
            Material headMat = CreateOrUpdateMat(
                $"Mat_Head_{name}", shader, faceTex, detailTex,
                Color.white, 1f, 0.18f, 0.0f, 0.24f, 0.06f, 0.16f);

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

            // 3. Facial Performance & 3D Eyelid Overlays
            Material lidMat = CreateOrUpdateMat($"Mat_Eyelid_{name}", shader, null, detailTex, skinSrgb * 0.92f, 0f, 0.14f, 0.0f, 0.24f, 0.04f, 0.16f);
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
            Transform parent, string name, bool isGuard, WardrobeStyle style, string fabricTex,
            Shader shader, Texture2D detailTex, AnimatorController controller)
        {
            Color skin = isGuard ? new Color(0.74f, 0.56f, 0.43f) : new Color(0.77f, 0.58f, 0.45f);
            Color hair = new Color(0.10f, 0.09f, 0.08f);
            var spec = WardrobeSpec.ForStyle(style, skin);

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;

            var sk = go.AddComponent<CastSkeleton>();
            sk.BuildHierarchy(spec.HeightScale, 0.064f, 0.095f);

            Mesh bodyMesh = CastBodyMeshBuilder.BuildBodyMesh(name + "_Body", sk, spec);
            string bodyPath = $"{BodyMeshDir}/{name}_Body.asset";
            SaveMeshAsset(bodyMesh, bodyPath);

            Mesh headMesh = CastBodyMeshBuilder.BuildFictionalHeadMesh(name + "_Head", skin, hair, isGuard, hasMustache: isGuard, seed: isGuard ? 101 : 202);
            string headPath = $"{HeadMeshDir}/{name}_Head.asset";
            SaveMeshAsset(headMesh, headPath);

            Material bodyMat = CreateOrUpdateMat($"Mat_Body_{name}", shader, null, detailTex, Color.white, 1f, 0.20f, 0.0f, 0.08f, 0.28f, 0.12f);
            Material headMat = CreateOrUpdateMat($"Mat_Head_{name}", shader, null, detailTex, Color.white, 1f, 0.18f, 0.0f, 0.22f, 0.08f, 0.14f);
            Material lidMat = CreateOrUpdateMat($"Mat_Eyelid_{name}", shader, null, detailTex, skin * 0.92f, 0f, 0.15f, 0.0f, 0.22f, 0.04f, 0.14f);

            var bodyGo = new GameObject("BodyMesh");
            bodyGo.transform.SetParent(go.transform, false);
            var bodySmr = bodyGo.AddComponent<SkinnedMeshRenderer>();
            bodySmr.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(bodyPath);
            bodySmr.bones = sk.GetBoneArray();
            bodySmr.rootBone = sk.Hips;
            bodySmr.sharedMaterial = bodyMat;
            bodySmr.updateWhenOffscreen = true;

            var headGo = new GameObject("HeadMesh");
            headGo.transform.SetParent(sk.HeadSocket, false);
            var headSmr = headGo.AddComponent<SkinnedMeshRenderer>();
            headSmr.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(headPath);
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
                cols[i] = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), 1f);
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

            // Bind 1-bone skinning to HeadSocket so Unity 6 URP ALWAYS evaluates BlendShapes in EditMode & PlayMode!
            var bw = new BoneWeight[vc];
            for (int i = 0; i < vc; i++) bw[i] = new BoneWeight { boneIndex0 = 0, weight0 = 1f };
            mesh.boneWeights = bw;
            mesh.bindposes = new[] { Matrix4x4.identity };

            var zeroVecs = new Vector3[vc];
            for (int b = 0; b < bsCount; b++)
            {
                byte nameLen = r.ReadByte();
                string bsName = Encoding.UTF8.GetString(r.ReadBytes(nameLen));
                var deltas = new Vector3[vc];
                for (int i = 0; i < vc; i++)
                {
                    deltas[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()) * 1.45f;
                }
                mesh.AddBlendShapeFrame(bsName, 100f, deltas, zeroVecs, zeroVecs);
            }

            mesh.RecalculateBounds();
            string assetPath = $"{HeadMeshDir}/{name}_Head.asset";
            SaveMeshAsset(mesh, assetPath);

            return new HeadMeta
            {
                Mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath),
                EyeLocalPos = eyePos,
                EyeHalfSep = eyeHalfSep,
                ChinY = chinY,
                CrownY = crownY,
                SkinLinear = skinLin,
                HairLinear = hairLin,
                HasUV = hasUv != 0
            };
        }

        private static AnimatorController BuildNpcAnimatorController()
        {
            string ctrlPath = AnimDir + "/CastNpc.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath))
                AssetDatabase.DeleteAsset(ctrlPath);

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

        private static void ConfigureFaceTextures()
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
        }

        private static Material CreateOrUpdateMat(
            string matName, Shader shader, Texture2D baseMap, Texture2D detailMap,
            Color baseColor, float useVertColor, float smoothness, float metallic,
            float wrapDiffuse, float detailStrength, float ambientBoost)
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
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_UseVertexColor", useVertColor);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_WrapDiffuse", wrapDiffuse);
            mat.SetFloat("_DetailStrength", detailStrength);
            mat.SetFloat("_AmbientBoost", ambientBoost);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void SaveMeshAsset(Mesh mesh, string assetPath)
        {
            if (AssetDatabase.LoadAssetAtPath<Mesh>(assetPath))
                AssetDatabase.DeleteAsset(assetPath);
            AssetDatabase.CreateAsset(mesh, assetPath);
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

