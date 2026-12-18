// AI-assisted: Claude, 2026-12-17; reviewed by Karahan Yüce
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Vaultlight.Level;
using L = Vaultlight.AI.EditorTools.VaultlightLook;

namespace Vaultlight.Level.EditorTools
{
    /// <summary>Y7: builds the guard character: a bone hierarchy with stylised parts, four looping clips
    /// (idle, walk, run, look-around) authored from curves, and an AnimatorController (blend tree on Speed + Look state).
    /// Every bone rests in a natural pose, so no state can ever show a T-pose.
    /// Output: Art/Prefabs/GuardRig.prefab, Art/Animation/*.anim, Guard.controller.</summary>
    public static class GuardRigBuilder
    {
        public const string PrefabPath = "Assets/_Project/Art/Prefabs/GuardRig.prefab";
        const string AnimDir = "Assets/_Project/Art/Animation";

        static Transform Bone(Transform parent, string name, Vector3 localPos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        static GameObject Part(Transform bone, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material m, Vector3? euler = null)
        {
            var g = GameObject.CreatePrimitive(type);
            g.name = name;
            UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(bone, false);
            g.transform.localPosition = pos;
            g.transform.localScale = scale;
            if (euler.HasValue) g.transform.localEulerAngles = euler.Value;
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }

        [MenuItem("Vaultlight/Karahan/Build Guard Rig (Y7)")]
        public static void Build()
        {
            Directory.CreateDirectory(AnimDir);
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));

            var uniform = L.Lit("Uniform", new Color(0.12f, 0.15f, 0.24f), 0.3f);
            var pants = L.Lit("Pants", new Color(0.07f, 0.08f, 0.11f), 0.3f);
            var dark = L.Lit("DarkMetal", new Color(0.08f, 0.08f, 0.1f), 0.6f, 0.8f);
            var boots = L.Lit("GuardBoots", new Color(0.04f, 0.04f, 0.05f), 0.55f);
            var brass = L.Lit("Brass", new Color(0.85f, 0.65f, 0.3f), 0.8f, 1f);
            var skin = L.Lit("Skin_Default", new Color(0.85f, 0.66f, 0.52f), 0.35f);
            var accent = L.Lit("Accent_Default", new Color(0.9f, 0.5f, 0.2f), 0.4f, 0f, null, null, new Color(0.5f, 0.28f, 0.1f));

            var root = new GameObject("GuardRig");
            var hips = Bone(root.transform, "Hips", new Vector3(0, 0.97f, 0));
            var spine = Bone(hips, "Spine", new Vector3(0, 0.1f, 0));
            var chest = Bone(spine, "Chest", new Vector3(0, 0.22f, 0));
            var neck = Bone(chest, "Neck", new Vector3(0, 0.4f, 0));
            var head = Bone(neck, "Head", new Vector3(0, 0.08f, 0));
            var shL = Bone(chest, "UpperArm_L", new Vector3(-0.31f, 0.33f, 0));
            var elL = Bone(shL, "Forearm_L", new Vector3(0, -0.29f, 0));
            var shR = Bone(chest, "UpperArm_R", new Vector3(0.31f, 0.33f, 0));
            var elR = Bone(shR, "Forearm_R", new Vector3(0, -0.29f, 0));
            var hipL = Bone(hips, "UpperLeg_L", new Vector3(-0.12f, -0.04f, 0));
            var knL = Bone(hipL, "LowerLeg_L", new Vector3(0, -0.43f, 0));
            var hipR = Bone(hips, "UpperLeg_R", new Vector3(0.12f, -0.04f, 0));
            var knR = Bone(hipR, "LowerLeg_R", new Vector3(0, -0.43f, 0));

            // torso, belt, shoulder stripes, badge
            Part(spine, "Pelvis", PrimitiveType.Cube, new Vector3(0, -0.04f, 0), new Vector3(0.40f, 0.2f, 0.26f), pants);
            Part(chest, "Torso", PrimitiveType.Cube, new Vector3(0, 0.2f, 0), new Vector3(0.50f, 0.56f, 0.28f), uniform);
            Part(spine, "Belt", PrimitiveType.Cube, new Vector3(0, 0.03f, 0), new Vector3(0.52f, 0.07f, 0.30f), dark);
            Part(spine, "BeltBuckle", PrimitiveType.Cube, new Vector3(0, 0.03f, 0.155f), new Vector3(0.08f, 0.06f, 0.02f), brass);
            Part(chest, "Accent_ShoulderL", PrimitiveType.Cube, new Vector3(-0.27f, 0.38f, 0), new Vector3(0.08f, 0.12f, 0.3f), accent);
            Part(chest, "Accent_ShoulderR", PrimitiveType.Cube, new Vector3(0.27f, 0.38f, 0), new Vector3(0.08f, 0.12f, 0.3f), accent);
            Part(chest, "Badge", PrimitiveType.Cube, new Vector3(0.11f, 0.32f, 0.145f), new Vector3(0.09f, 0.09f, 0.02f), brass);
            Part(chest, "Radio", PrimitiveType.Cube, new Vector3(-0.13f, 0.34f, 0.15f), new Vector3(0.07f, 0.12f, 0.05f), dark);
            // head
            Part(neck, "Neck", PrimitiveType.Cylinder, new Vector3(0, 0.02f, 0), new Vector3(0.12f, 0.05f, 0.12f), skin);
            Part(head, "Skin_Head", PrimitiveType.Sphere, new Vector3(0, 0.14f, 0), new Vector3(0.27f, 0.3f, 0.27f), skin);
            Part(head, "Skin_Nose", PrimitiveType.Cube, new Vector3(0, 0.13f, 0.135f), new Vector3(0.04f, 0.05f, 0.04f), skin);
            Part(head, "Cap", PrimitiveType.Cylinder, new Vector3(0, 0.27f, 0), new Vector3(0.30f, 0.05f, 0.30f), uniform);
            Part(head, "CapVisor", PrimitiveType.Cube, new Vector3(0, 0.25f, 0.14f), new Vector3(0.26f, 0.025f, 0.15f), dark);
            Part(head, "CapBadge", PrimitiveType.Cube, new Vector3(0, 0.285f, 0.15f), new Vector3(0.05f, 0.04f, 0.01f), brass, new Vector3(0, 0, 0));
            // arms (centred below the pivot)
            foreach (var (sh, el, sign) in new[] { (shL, elL, -1f), (shR, elR, 1f) })
            {
                Part(sh, "Sleeve", PrimitiveType.Cube, new Vector3(0, -0.145f, 0), new Vector3(0.14f, 0.3f, 0.15f), uniform);
                Part(el, "Forearm", PrimitiveType.Cube, new Vector3(0, -0.13f, 0), new Vector3(0.12f, 0.27f, 0.13f), uniform);
                Part(el, "Skin_Hand" + (sign < 0 ? "L" : "R"), PrimitiveType.Sphere, new Vector3(0, -0.29f, 0), Vector3.one * 0.11f, skin);
            }
            // flashlight in the right hand
            Part(elR, "Torch", PrimitiveType.Cylinder, new Vector3(0, -0.3f, 0.09f), new Vector3(0.06f, 0.1f, 0.06f), dark, new Vector3(90, 0, 0));
            Part(elR, "TorchLens", PrimitiveType.Cylinder, new Vector3(0, -0.3f, 0.2f), new Vector3(0.07f, 0.01f, 0.07f), brass, new Vector3(90, 0, 0));
            // legs
            foreach (var (up, low) in new[] { (hipL, knL), (hipR, knR) })
            {
                Part(up, "Thigh", PrimitiveType.Cube, new Vector3(0, -0.21f, 0), new Vector3(0.18f, 0.44f, 0.2f), pants);
                Part(low, "Shin", PrimitiveType.Cube, new Vector3(0, -0.2f, 0), new Vector3(0.15f, 0.40f, 0.17f), pants);
                Part(low, "Boot", PrimitiveType.Cube, new Vector3(0, -0.45f, 0.04f), new Vector3(0.17f, 0.1f, 0.3f), boots);
            }
            // natural resting pose (arms slightly away from the torso, elbows soft): never a T-pose
            shL.localRotation = Quaternion.Euler(0, 0, 4); shR.localRotation = Quaternion.Euler(0, 0, -4);
            elL.localRotation = Quaternion.Euler(-8, 0, 0); elR.localRotation = Quaternion.Euler(-10, 0, 0);

            var animator = root.AddComponent<Animator>();
            animator.applyRootMotion = false;
            root.AddComponent<GuardAnimator>();

            var idle = Clip("Guard_Idle", 3f, IdleCurves);
            var walk = Clip("Guard_Walk", 1.0f, WalkCurves);
            var run = Clip("Guard_Run", 0.62f, RunCurves);
            var look = Clip("Guard_LookAround", 3.2f, LookCurves);
            animator.runtimeAnimatorController = Controller(idle, walk, run, look);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[Vaultlight/Karahan] GuardRig built: " + PrefabPath);
        }

        // ---------- clips ----------

        delegate void CurveWriter(Action<string, string, Func<float, float>> add);

        static AnimationClip Clip(string name, float length, CurveWriter write)
        {
            string path = $"{AnimDir}/{name}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null) { clip = new AnimationClip { name = name }; AssetDatabase.CreateAsset(clip, path); }
            clip.ClearCurves();
            clip.frameRate = 30;
            const int N = 24; // samples per loop; last key repeats the first so the loop is seamless
            write((bonePath, prop, f) =>
            {
                var c = new AnimationCurve();
                for (int i = 0; i <= N; i++)
                {
                    float u = (float)(i % N) / N; // 0..1 phase
                    c.AddKey(new Keyframe(u * length, f(u)));
                }
                for (int i = 0; i < c.length; i++) { AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.Auto); AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.Auto); }
                clip.SetCurve(bonePath, typeof(Transform), prop, c);
            });
            var s = AnimationUtility.GetAnimationClipSettings(clip);
            s.loopTime = true; s.loopBlendOrientation = true; s.loopBlendPositionY = true;
            AnimationUtility.SetAnimationClipSettings(clip, s);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        const string Hips = "Hips", Spine = "Hips/Spine", Chest = "Hips/Spine/Chest", Neck = "Hips/Spine/Chest/Neck", Head = "Hips/Spine/Chest/Neck/Head";
        const string ArmL = "Hips/Spine/Chest/UpperArm_L", ForeL = "Hips/Spine/Chest/UpperArm_L/Forearm_L";
        const string ArmR = "Hips/Spine/Chest/UpperArm_R", ForeR = "Hips/Spine/Chest/UpperArm_R/Forearm_R";
        const string LegL = "Hips/UpperLeg_L", ShinL = "Hips/UpperLeg_L/LowerLeg_L";
        const string LegR = "Hips/UpperLeg_R", ShinR = "Hips/UpperLeg_R/LowerLeg_R";
        const string RX = "localEulerAnglesRaw.x", RY = "localEulerAnglesRaw.y", RZ = "localEulerAnglesRaw.z";

        static float S(float u) => Mathf.Sin(u * Mathf.PI * 2f);
        static float C(float u) => Mathf.Cos(u * Mathf.PI * 2f);

        static void Gait(Action<string, string, Func<float, float>> a, float leg, float knee, float arm, float fore, float lean, float bob, float twist)
        {
            // Unity: a negative X rotation swings a down-pointing limb forward (+Z); a positive one folds a shin back.
            a(LegL, RX, u => -leg * S(u));
            a(LegR, RX, u => leg * S(u));
            a(ShinL, RX, u => knee * Mathf.Clamp01(0.5f + 0.5f * C(u + 0.12f)) * Mathf.Clamp01(0.55f + S(u + 0.5f)));
            a(ShinR, RX, u => knee * Mathf.Clamp01(0.5f - 0.5f * C(u + 0.12f)) * Mathf.Clamp01(0.55f - S(u + 0.5f)));
            a(ArmL, RX, u => arm * S(u) - 4f);
            a(ArmR, RX, u => -arm * S(u) - 4f);
            a(ForeL, RX, u => -fore - 0.4f * fore * S(u));
            a(ForeR, RX, u => -fore + 0.4f * fore * S(u));
            a(Hips, "localPosition.y", u => 0.97f - bob * Mathf.Abs(S(u)) + bob * 0.35f);
            a(Hips, RY, u => -twist * 0.6f * S(u));
            a(Spine, RX, u => lean * 0.5f);
            a(Chest, RX, u => lean * 0.5f);
            a(Chest, RY, u => twist * S(u));
            a(Head, RX, u => -lean * 0.8f);
            a(Head, RY, u => -twist * 0.5f * S(u));
            a(Chest, RZ, u => 2f * C(u));
        }

        static void WalkCurves(Action<string, string, Func<float, float>> a) => Gait(a, 28f, 34f, 22f, 12f, 3f, 0.025f, 5f);
        static void RunCurves(Action<string, string, Func<float, float>> a) => Gait(a, 52f, 85f, 55f, 80f, 14f, 0.06f, 9f);

        static void IdleCurves(Action<string, string, Func<float, float>> a)
        {
            a(Chest, RX, u => 1.6f * S(u));
            a(Spine, RX, u => 0.8f * S(u));
            a(Hips, "localPosition.y", u => 0.97f + 0.006f * S(u));
            a(Head, RY, u => 7f * S(u + 0.1f));
            a(Head, RX, u => 1.5f * S(u * 2f));
            a(ArmL, RX, u => 1.2f * S(u + 0.2f)); a(ArmR, RX, u => 1.2f * S(u + 0.45f));
            a(ForeR, RX, u => -14f - 1.5f * S(u));
            a(Hips, RY, u => 1.5f * S(u));
        }

        static void LookCurves(Action<string, string, Func<float, float>> a)
        {
            // slow, deliberate sweep left then right with the body following (the guard reads as scanning the room)
            a(Head, RY, u => 68f * S(u));
            a(Neck, RY, u => 14f * S(u));
            a(Chest, RY, u => 24f * S(u - 0.04f));
            a(Hips, RY, u => 8f * S(u - 0.08f));
            a(Head, RX, u => 3f + 2.5f * S(u * 2f));
            a(Chest, RX, u => 1.5f * C(u * 2f));
            a(Hips, "localPosition.y", u => 0.97f + 0.006f * S(u * 2f));
            a(ArmR, RX, u => -18f); a(ForeR, RX, u => -40f - 6f * S(u)); // torch raised a bit
            a(ArmL, RX, u => 1.5f * S(u));
        }

        // ---------- controller ----------

        static AnimatorController Controller(AnimationClip idle, AnimationClip walk, AnimationClip run, AnimationClip look)
        {
            string path = AnimDir + "/Guard.controller";
            AssetDatabase.DeleteAsset(path);
            var c = AnimatorController.CreateAnimatorControllerAtPath(path);
            c.AddParameter("Speed", AnimatorControllerParameterType.Float);
            c.AddParameter("Look", AnimatorControllerParameterType.Bool);
            var sm = c.layers[0].stateMachine;

            var loco = c.CreateBlendTreeInController("Locomotion", out BlendTree tree);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(idle, 0f);
            tree.AddChild(walk, 2.0f);   // patrolSpeed ≈ 2 m/s
            tree.AddChild(run, 5.5f);    // chaseSpeed 6.5 m/s
            sm.defaultState = sm.states[0].state;

            var lookState = sm.AddState("LookAround");
            lookState.motion = look;
            var locoState = sm.states[0].state;

            var toLook = locoState.AddTransition(lookState);
            toLook.AddCondition(AnimatorConditionMode.If, 0, "Look");
            toLook.hasExitTime = false; toLook.duration = 0.3f;
            var back = lookState.AddTransition(locoState);
            back.AddCondition(AnimatorConditionMode.IfNot, 0, "Look");
            back.hasExitTime = false; back.duration = 0.3f;
            AssetDatabase.SaveAssets();
            return c;
        }
    }
}
