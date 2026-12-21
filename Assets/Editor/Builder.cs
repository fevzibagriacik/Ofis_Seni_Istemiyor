using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// Sahneyi, rubrik ScriptableObject/Animator varliklarini ve Windows build'ini koddan kurar.
// Menu: Ofis > Sahneyi Kur / Windows Build.
public static class Builder
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    [MenuItem("Ofis/Rubrik Varliklarini Uret")]
    public static void GenerateRubricAssets()
    {
        EnsureScriptableObjects();
        EnsureDenizAnimator();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("OFIS: ScriptableObject ve AnimatorController varliklari hazir");
    }

    static void EnsureScriptableObjects()
    {
        Directory.CreateDirectory("Assets/Resources/Data");

        if (AssetDatabase.LoadAssetAtPath<PlayerConfig>("Assets/Resources/Data/PlayerConfig.asset") == null)
        {
            var pc = ScriptableObject.CreateInstance<PlayerConfig>();
            AssetDatabase.CreateAsset(pc, "Assets/Resources/Data/PlayerConfig.asset");
        }

        if (AssetDatabase.LoadAssetAtPath<NpcBehaviorConfig>("Assets/Resources/Data/MeetingInviteConfig.asset") == null)
        {
            var mc = ScriptableObject.CreateInstance<NpcBehaviorConfig>();
            mc.npcTypeName = "Toplantı Daveti (A* Uçan FSM)";
            mc.patrolSpeed = 2.0f;
            mc.chaseSpeed = 3.6f;
            mc.fleeSpeed = 3.4f;
            mc.detectionRange = 7.0f;
            mc.chaseRangeMultiplier = 1.55f;
            mc.attackRange = 0.58f;
            mc.alertDuration = 0.22f;
            mc.loseSightTime = 2.0f;
            mc.fleeDuration = 3.5f;
            mc.pathRecomputeInterval = 0.25f;
            AssetDatabase.CreateAsset(mc, "Assets/Resources/Data/MeetingInviteConfig.asset");
        }

        if (AssetDatabase.LoadAssetAtPath<NpcBehaviorConfig>("Assets/Resources/Data/CorridorNpcConfig.asset") == null)
        {
            var cc = ScriptableObject.CreateInstance<NpcBehaviorConfig>();
            cc.npcTypeName = "Bir Dakikan Var Mı? (Koridor FSM)";
            cc.patrolSpeed = 1.15f;
            cc.chaseSpeed = 1.45f;
            cc.fleeSpeed = 2.8f;
            cc.detectionRange = 6.5f;
            cc.chaseRangeMultiplier = 1.4f;
            cc.attackRange = 0.85f;
            cc.investigateDuration = 1.6f;
            cc.attackCooldown = 2.5f;
            cc.pathRecomputeInterval = 0.25f;
            AssetDatabase.CreateAsset(cc, "Assets/Resources/Data/CorridorNpcConfig.asset");
        }
    }

    static AnimationClip MakeSpriteClip(string path, string[] spriteNames, float fps, bool loop)
    {
        var clip = new AnimationClip { frameRate = fps };
        var binding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = "",
            propertyName = "m_Sprite"
        };
        var keys = new ObjectReferenceKeyframe[spriteNames.Length];
        for (int i = 0; i < spriteNames.Length; i++)
        {
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/" + spriteNames[i] + ".png");
            keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = sp };
        }
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (existing != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    static void EnsureDenizAnimator()
    {
        Directory.CreateDirectory("Assets/Resources/Anim");
        var idle = MakeSpriteClip("Assets/Resources/Anim/Deniz_Idle.anim", new[] { "deniz_idle0", "deniz_idle0", "deniz_idle0", "deniz_idle0", "deniz_idle0", "deniz_idle1" }, 2f, true);
        var run  = MakeSpriteClip("Assets/Resources/Anim/Deniz_Run.anim",  new[] { "deniz_run0", "deniz_run1", "deniz_run2", "deniz_run3" }, 12f, true);
        var jump = MakeSpriteClip("Assets/Resources/Anim/Deniz_Jump.anim", new[] { "deniz_jump" }, 6f, false);
        var fall = MakeSpriteClip("Assets/Resources/Anim/Deniz_Fall.anim", new[] { "deniz_fall" }, 6f, false);
        var hurt = MakeSpriteClip("Assets/Resources/Anim/Deniz_Hurt.anim", new[] { "deniz_hurt" }, 6f, false);

        const string ctrlPath = "Assets/Resources/Anim/Deniz.controller";
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)
            AssetDatabase.DeleteAsset(ctrlPath);

        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("Vy", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Hurt", AnimatorControllerParameterType.Bool);

        var sm = ctrl.layers[0].stateMachine;
        var stIdle = sm.AddState("Idle"); stIdle.motion = idle;
        var stRun  = sm.AddState("Run");  stRun.motion  = run;
        var stJump = sm.AddState("Jump"); stJump.motion = jump;
        var stFall = sm.AddState("Fall"); stFall.motion = fall;
        var stHurt = sm.AddState("Hurt"); stHurt.motion = hurt;
        sm.defaultState = stIdle;

        void Link(AnimatorState a, AnimatorState b, params (string p, AnimatorConditionMode m, float v)[] conds)
        {
            var tr = a.AddTransition(b);
            tr.hasExitTime = false;
            tr.duration = 0f;
            foreach (var c in conds) tr.AddCondition(c.m, c.v, c.p);
        }

        // Idle <-> Run
        Link(stIdle, stRun,  ("Grounded", AnimatorConditionMode.If, 0), ("Speed", AnimatorConditionMode.Greater, 0.5f));
        Link(stRun,  stIdle, ("Grounded", AnimatorConditionMode.If, 0), ("Speed", AnimatorConditionMode.Less, 0.5f));
        // Ground -> Air (Jump / Fall)
        Link(stIdle, stJump, ("Grounded", AnimatorConditionMode.IfNot, 0), ("Vy", AnimatorConditionMode.Greater, 0.1f));
        Link(stRun,  stJump, ("Grounded", AnimatorConditionMode.IfNot, 0), ("Vy", AnimatorConditionMode.Greater, 0.1f));
        Link(stIdle, stFall, ("Grounded", AnimatorConditionMode.IfNot, 0), ("Vy", AnimatorConditionMode.Less, 0.1f));
        Link(stRun,  stFall, ("Grounded", AnimatorConditionMode.IfNot, 0), ("Vy", AnimatorConditionMode.Less, 0.1f));
        // Jump <-> Fall
        Link(stJump, stFall, ("Vy", AnimatorConditionMode.Less, 0.1f));
        Link(stFall, stJump, ("Vy", AnimatorConditionMode.Greater, 0.1f));
        // Air -> Ground
        Link(stJump, stIdle, ("Grounded", AnimatorConditionMode.If, 0), ("Speed", AnimatorConditionMode.Less, 0.5f));
        Link(stJump, stRun,  ("Grounded", AnimatorConditionMode.If, 0), ("Speed", AnimatorConditionMode.Greater, 0.5f));
        Link(stFall, stIdle, ("Grounded", AnimatorConditionMode.If, 0), ("Speed", AnimatorConditionMode.Less, 0.5f));
        Link(stFall, stRun,  ("Grounded", AnimatorConditionMode.If, 0), ("Speed", AnimatorConditionMode.Greater, 0.5f));
        // AnyState -> Hurt -> Idle
        var anyHurt = sm.AddAnyStateTransition(stHurt);
        anyHurt.hasExitTime = false; anyHurt.duration = 0f; anyHurt.canTransitionToSelf = false;
        anyHurt.AddCondition(AnimatorConditionMode.If, 0, "Hurt");
        Link(stHurt, stIdle, ("Hurt", AnimatorConditionMode.IfNot, 0));
    }

    [MenuItem("Ofis/Sahneyi Kur")]
    public static void Setup()
    {
        GenerateRubricAssets();
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Game").AddComponent<Game>();
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.productName = "Ofis Seni Istemiyor";
        PlayerSettings.companyName = "Fevzi";
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        AssetDatabase.SaveAssets();
        Debug.Log("OFIS: sahne kuruldu");
    }

    [MenuItem("Ofis/Windows Build")]
    public static void BuildWin()
    {
        Setup();
        var r = BuildPipeline.BuildPlayer(new[] { ScenePath }, "Build/OfisSeniIstemiyor.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log("OFIS: build " + r.summary.result + " hata=" + r.summary.totalErrors);
    }
}
