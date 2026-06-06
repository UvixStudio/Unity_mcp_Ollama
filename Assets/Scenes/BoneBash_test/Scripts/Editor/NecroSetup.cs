using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public class NecroSetup
{
    const string ControllerPath = "Assets/Scenes/BoneBash_test/Animations/NecroAnimator.controller";
    const string MelordFbx      = "Assets/Scenes/BoneBash_test/Models/meLord_walk2.fbx";

    [MenuItem("BoneBash/Analyze Mixamo Clips Speed")]
    static void AnalyzeMixamoClips()
    {
        string[] guids = AssetDatabase.FindAssets("\"me lord\" t:Model");
        var results = new List<(string file, string clip, float velocity, float length)>();

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)) continue;

            var clips = AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__"))
                .ToList();

            foreach (var c in clips)
            {
                float velZ = c.averageSpeed.z;
                float totalVel = c.averageSpeed.magnitude;
                results.Add((Path.GetFileName(path), c.name, totalVel, c.length));
            }
        }

        results = results.OrderBy(r => r.velocity).ToList();
        Debug.Log("== Mixamo Clips by Speed (slowest to fastest) ==");
        Debug.Log("LOW velocity (0-0.9) = Walking | HIGH (1.4+) = Running | Very High (3+) = Sprint");
        foreach (var r in results)
        {
            string type = r.velocity < 0.3f ? "Idle/Static" :
                          r.velocity < 1.2f ? "WALK" :
                          r.velocity < 2.5f ? "RUN" : "SPRINT";
            Debug.Log($"   [{r.file}] vel={r.velocity:F2} len={r.length:F2}s => likely {type}");
        }
    }

    [MenuItem("BoneBash/Enable Loop on All Mixamo Clips")]
    static void EnableLoopOnAllMixamo()
    {
        string[] guids = AssetDatabase.FindAssets("\"me lord\" t:Model");
        guids = guids.Concat(new[] { AssetDatabase.AssetPathToGUID(MelordFbx) }).Distinct().ToArray();
        int count = 0;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)) continue;

            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) continue;

            // Read default clip animations
            var clips = importer.defaultClipAnimations;
            if (clips == null || clips.Length == 0) continue;

            bool changed = false;
            for (int i = 0; i < clips.Length; i++)
            {
                if (!clips[i].loopTime)
                {
                    clips[i].loopTime = true;
                    changed = true;
                }
            }

            if (changed)
            {
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
                Debug.Log("Loop enabled: " + Path.GetFileName(path));
                count++;
            }
        }

        Debug.Log("Total clips with loop enabled: " + count);
        EditorUtility.DisplayDialog("Done", "Loop Time enabled on " + count + " FBX files", "OK");
    }

    [MenuItem("BoneBash/Fix Mixamo Animations (me lord)")]
    static void FixMixamoAnimations()
    {
        Object[] subs = AssetDatabase.LoadAllAssetsAtPath(MelordFbx);
        Avatar sourceAvatar = subs.OfType<Avatar>().FirstOrDefault();
        if (sourceAvatar == null)
        {
            Debug.LogError("meLord_walk2 Avatar not found. Run Setup meLord first.");
            return;
        }
        Debug.Log("Using source avatar: " + sourceAvatar.name);

        string[] guids = AssetDatabase.FindAssets("\"me lord\" t:Model");
        int fixedCount = 0;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)) continue;
            if (path == MelordFbx) continue;

            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) continue;

            bool changed = false;

            if (importer.animationType != ModelImporterAnimationType.Human)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                changed = true;
            }

            if (importer.avatarSetup != ModelImporterAvatarSetup.CopyFromOther)
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                changed = true;
            }

            if (importer.sourceAvatar != sourceAvatar)
            {
                importer.sourceAvatar = sourceAvatar;
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
                Debug.Log("Fixed: " + Path.GetFileName(path));
                fixedCount++;
            }
        }

        Debug.Log("Total fixed: " + fixedCount);

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)) continue;
            if (path == MelordFbx) continue;

            var clips = AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__"))
                .ToList();
            foreach (var c in clips)
                Debug.Log("   [" + Path.GetFileName(path) + "] -> " + c.name + " (" + c.length.ToString("F2") + "s, isHuman=" + c.isHumanMotion + ")");
        }

        EditorUtility.DisplayDialog("Done", "Configured " + fixedCount + " Mixamo animation files", "OK");
    }

    [MenuItem("BoneBash/Use meLord Walk Animation")]
    static void UseMeLordWalk()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null) { Debug.LogError("Controller missing"); return; }

        Object[] all = AssetDatabase.LoadAllAssetsAtPath(MelordFbx);
        AnimationClip walkClip = all.OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__")).FirstOrDefault();
        if (walkClip == null) { Debug.LogError("No clip"); return; }

        var sm = controller.layers[0].stateMachine;
        var moveState = sm.states.FirstOrDefault(s => s.state.name == "Move").state;
        if (moveState == null) { Debug.LogError("Move state missing"); return; }

        var blendTree = moveState.motion as BlendTree;
        var children = blendTree.children;
        children[1].motion = walkClip;
        blendTree.children = children;

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log("BlendTree updated with walk: " + walkClip.name);
    }

    [MenuItem("BoneBash/Setup meLord (Humanoid)")]
    static void SetupMeLord()
    {
        ModelImporter importer = AssetImporter.GetAtPath(MelordFbx) as ModelImporter;
        if (importer != null && importer.animationType != ModelImporterAnimationType.Human)
        {
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup   = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.SaveAndReimport();
        }

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null) { Debug.LogError("Run Setup Necro Animator first"); return; }

        GameObject melord = GameObject.Find("meLord_walk2");
        if (melord == null) return;

        Animator anim = melord.GetComponent<Animator>();
        if (anim == null) anim = melord.AddComponent<Animator>();
        anim.runtimeAnimatorController = controller;
        anim.applyRootMotion = false;

        Object[] subs = AssetDatabase.LoadAllAssetsAtPath(MelordFbx);
        foreach (var s in subs)
            if (s is Avatar av) { anim.avatar = av; break; }

        if (melord.GetComponent<ArrowKeyMovement>() == null)
            melord.AddComponent<ArrowKeyMovement>();

        GameObject cam = GameObject.Find("Main Camera");
        if (cam != null)
        {
            var follow = cam.GetComponent<IsometricCameraFollow>();
            if (follow != null)
            {
                follow.targetName = "meLord_walk2";
                follow.target = melord.transform;
                EditorUtility.SetDirty(cam);
            }
        }

        EditorUtility.SetDirty(melord);
    }

    [MenuItem("BoneBash/Setup Necro Animator")]
    static void SetupAnimator()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

        EnsureParam(controller, "Speed",  AnimatorControllerParameterType.Float);
        EnsureParam(controller, "Attack", AnimatorControllerParameterType.Trigger);
        EnsureParam(controller, "Dead",   AnimatorControllerParameterType.Bool);

        var sm = controller.layers[0].stateMachine;
        foreach (var s in sm.states) sm.RemoveState(s.state);
        foreach (var st in sm.anyStateTransitions) sm.RemoveAnyStateTransition(st);

        AnimationClip idle    = LoadClip("Idle.fbx");
        AnimationClip run     = LoadClip("RunForward.fbx");
        AnimationClip sprint  = LoadClip("Sprint.fbx");
        AnimationClip runBack = LoadClip("RunBackward.fbx");
        AnimationClip attack  = LoadClip("MeleeAttack_OneHanded.fbx");
        AnimationClip death   = LoadClip("Death.fbx");

        var moveState = sm.AddState("Move");
        var blendTree = new BlendTree { name = "MoveBlend", blendType = BlendTreeType.Simple1D, blendParameter = "Speed" };
        blendTree.AddChild(idle, 0f);
        blendTree.AddChild(run,  1f);
        blendTree.AddChild(sprint, 2f);
        AssetDatabase.AddObjectToAsset(blendTree, controller);
        moveState.motion = blendTree;

        var runBState   = sm.AddState("RunBack"); runBState.motion = runBack;
        var attackState = sm.AddState("Attack");  attackState.motion = attack;
        var deathState  = sm.AddState("Death");   deathState.motion  = death;
        sm.defaultState = moveState;

        AddTrans(moveState,  runBState, "Speed", AnimatorConditionMode.Less,    -0.1f, false, 0.1f);
        AddTrans(runBState,  moveState, "Speed", AnimatorConditionMode.Greater, -0.1f, false, 0.1f);

        var ata = sm.AddAnyStateTransition(attackState);
        ata.AddCondition(AnimatorConditionMode.If, 0, "Attack");
        ata.hasExitTime = false; ata.duration = 0.05f;
        var atExit = attackState.AddExitTransition();
        atExit.hasExitTime = true; atExit.exitTime = 0.9f;

        var atd = sm.AddAnyStateTransition(deathState);
        atd.AddCondition(AnimatorConditionMode.If, 0, "Dead");
        atd.hasExitTime = false; atd.duration = 0.05f;

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
    }

    static void EnsureParam(AnimatorController c, string name, AnimatorControllerParameterType type)
    {
        foreach (var p in c.parameters) if (p.name == name) return;
        c.AddParameter(name, type);
    }

    static AnimationClip LoadClip(string filename)
    {
        return AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Scenes/BoneBash_test/Animations/" + filename);
    }

    static void AddTrans(AnimatorState from, AnimatorState to, string param,
                         AnimatorConditionMode mode, float threshold, bool exitTime, float duration)
    {
        var t = from.AddTransition(to);
        t.AddCondition(mode, threshold, param);
        t.hasExitTime = exitTime;
        t.duration = duration;
    }
}
