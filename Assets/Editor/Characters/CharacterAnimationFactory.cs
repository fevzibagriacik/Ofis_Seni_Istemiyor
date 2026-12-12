using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace OfisChibi.EditorTools
{
    // Creates the shared Idle and Run clips and the Animator Controller used by every character.
    // Clips animate joint rotations of the cut-out rig (paths like "Side/leg_l"), so one set of clips
    // works for all three characters. They can be fine-tuned later in the Animation window.
    public static class CharacterAnimationFactory
    {
        const float RunLength = 0.5f;  // one full step cycle, in seconds
        const float IdleLength = 1.2f;

        public static AnimatorController CreateController(string controllerPath, string folder)
        {
            var idle = SaveClip(BuildIdle(), $"{folder}/Character_Idle.anim");
            var run = SaveClip(BuildRun(), $"{folder}/Character_Run.anim");

            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (existing != null) return existing; // keep transitions tuned by hand

            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);

            var machine = controller.layers[0].stateMachine;
            var idleState = machine.AddState("Idle");
            idleState.motion = idle;
            var runState = machine.AddState("Run");
            runState.motion = run;
            machine.defaultState = idleState;

            AddTransition(idleState, runState, AnimatorConditionMode.Greater);
            AddTransition(runState, idleState, AnimatorConditionMode.Less);
            return controller;
        }

        static void AddTransition(AnimatorState from, AnimatorState to, AnimatorConditionMode mode)
        {
            var t = from.AddTransition(to);
            t.hasExitTime = false;   // react at once to input
            t.duration = 0.05f;
            t.AddCondition(mode, 0.1f, "Speed");
        }

        static AnimationClip BuildIdle()
        {
            var clip = new AnimationClip { name = "Character_Idle" };
            foreach (var dir in new[] { "Down", "Up", "Side" })
            {
                // Breathing: the upper body rises a little and comes back.
                UpperBob(clip, dir, IdleLength, 0f, 0.012f, 0f);
                Curve(clip, $"{dir}/Upper/arm_l", "localEulerAnglesRaw.z", IdleLength, 0f, -2f, 0f);
                Curve(clip, $"{dir}/Upper/arm_r", "localEulerAnglesRaw.z", IdleLength, 0f, 2f, 0f);
            }
            return Loop(clip);
        }

        static AnimationClip BuildRun()
        {
            var clip = new AnimationClip { name = "Character_Run" };

            // Side view: legs and arms swing forward and back, opposite to each other.
            Curve(clip, "Side/leg_l", "localEulerAnglesRaw.z", RunLength, 0f, 28f, 0f, -28f, 0f);
            Curve(clip, "Side/leg_r", "localEulerAnglesRaw.z", RunLength, 0f, -28f, 0f, 28f, 0f);
            Curve(clip, "Side/Upper/arm_l", "localEulerAnglesRaw.z", RunLength, 0f, -24f, 0f, 24f, 0f);
            Curve(clip, "Side/Upper/arm_r", "localEulerAnglesRaw.z", RunLength, 0f, 24f, 0f, -24f, 0f);

            // Front and back views: legs rock from the hip in turn (a chibi waddle), arms swing a little.
            // Only rotations are animated on joints: their positions differ per character, rotations start at 0.
            foreach (var dir in new[] { "Down", "Up" })
            {
                Curve(clip, $"{dir}/leg_l", "localEulerAnglesRaw.z", RunLength, 0f, 10f, 0f, -4f, 0f);
                Curve(clip, $"{dir}/leg_r", "localEulerAnglesRaw.z", RunLength, 0f, 4f, 0f, -10f, 0f);
                Curve(clip, $"{dir}/Upper/arm_l", "localEulerAnglesRaw.z", RunLength, 0f, -14f, 0f, 14f, 0f);
                Curve(clip, $"{dir}/Upper/arm_r", "localEulerAnglesRaw.z", RunLength, 0f, -14f, 0f, 14f, 0f);
            }

            // Every view: the body bounces twice per cycle and the head tilts slightly.
            foreach (var dir in new[] { "Down", "Up", "Side" })
            {
                UpperBob(clip, dir, RunLength, 0f, 0.035f, 0f, 0.035f, 0f);
                Curve(clip, $"{dir}/Upper/head", "localEulerAnglesRaw.z", RunLength, 0f, 3f, 0f, -3f, 0f);
            }
            return Loop(clip);
        }

        // "Upper" sits at (0,0,0) in every rig, so its x and z are keyed at 0 next to the animated y.
        static void UpperBob(AnimationClip clip, string dir, float length, params float[] ys)
        {
            Curve(clip, $"{dir}/Upper", "m_LocalPosition.x", length, 0f, 0f);
            Curve(clip, $"{dir}/Upper", "m_LocalPosition.y", length, ys);
            Curve(clip, $"{dir}/Upper", "m_LocalPosition.z", length, 0f, 0f);
        }

        // Keys spread evenly over the clip length.
        static void Curve(AnimationClip clip, string path, string property, float length, params float[] values)
        {
            var keys = new Keyframe[values.Length];
            for (int i = 0; i < values.Length; i++)
                keys[i] = new Keyframe(length * i / (values.Length - 1), values[i]);
            var curve = new AnimationCurve(keys);
            for (int i = 0; i < keys.Length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Auto);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Auto);
            }
            clip.SetCurve(path, typeof(Transform), property, curve);
        }

        static AnimationClip Loop(AnimationClip clip)
        {
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            return clip;
        }

        static AnimationClip SaveClip(AnimationClip clip, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(clip, path);
                return clip;
            }
            EditorUtility.CopySerialized(clip, existing); // update in place so the controller keeps its reference
            return existing;
        }
    }
}
