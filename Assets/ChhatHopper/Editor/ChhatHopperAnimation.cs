using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Creates the Animator Controller of the Giant Patang boss: three states (Hover, Warning, Swoop) with
/// their clips, switched by the int parameter "Phase" that BossKite's state machine sets every frame.
/// The clips move the "Visual" child (position bob and scale), so the Billboard can still turn the sprite.
/// </summary>
public static class ChhatHopperAnimation
{
    const string Dir = ChhatHopperAssets.Root + "/Animation";
    const string ControllerPath = Dir + "/AC_BossKite.controller";

    public static RuntimeAnimatorController BossController()
    {
        System.IO.Directory.CreateDirectory(Dir);
        AssetDatabase.DeleteAsset(ControllerPath);   // always rebuilt from code, so it matches the script

        var hover = Clip("Boss_Hover", 2f, true,
            ("localPosition.y", new[] { 0f, 1f, 2f }, new[] { 0f, 0.35f, 0f }),
            ("localScale.x", new[] { 0f, 1f, 2f }, new[] { 1f, 1.04f, 1f }),
            ("localScale.y", new[] { 0f, 1f, 2f }, new[] { 1f, 0.97f, 1f }));
        var warning = Clip("Boss_Warning", 0.3f, true,
            ("localPosition.y", new[] { 0f, 0.15f, 0.3f }, new[] { 0f, 0.15f, 0f }),
            ("localScale.x", new[] { 0f, 0.15f, 0.3f }, new[] { 1.05f, 1.3f, 1.05f }),
            ("localScale.y", new[] { 0f, 0.15f, 0.3f }, new[] { 1.05f, 1.3f, 1.05f }));
        var swoop = Clip("Boss_Swoop", 0.5f, true,
            ("localPosition.y", new[] { 0f, 0.25f, 0.5f }, new[] { 0f, -0.2f, 0f }),
            ("localScale.x", new[] { 0f, 0.25f, 0.5f }, new[] { 1.35f, 1.45f, 1.35f }),
            ("localScale.y", new[] { 0f, 0.25f, 0.5f }, new[] { 0.8f, 0.75f, 0.8f }));

        var ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        ac.AddParameter("Phase", AnimatorControllerParameterType.Int);
        var sm = ac.layers[0].stateMachine;
        var sHover = sm.AddState("Hover");
        sHover.motion = hover;
        var sWarn = sm.AddState("Warning");
        sWarn.motion = warning;
        var sSwoop = sm.AddState("Swoop");
        sSwoop.motion = swoop;
        sm.defaultState = sHover;

        // Any State -> each state when "Phase" matches (0 Hover, 1 Warning, 2 Swoop), short blend.
        var states = new[] { sHover, sWarn, sSwoop };
        for (int i = 0; i < states.Length; i++)
        {
            var t = sm.AddAnyStateTransition(states[i]);
            t.AddCondition(AnimatorConditionMode.Equals, i, "Phase");
            t.hasExitTime = false;
            t.duration = 0.12f;
            t.canTransitionToSelf = false;
        }
        AssetDatabase.SaveAssets();
        return ac;
    }

    static AnimationClip Clip(string name, float length, bool loop, params (string prop, float[] times, float[] values)[] curves)
    {
        var clip = new AnimationClip { name = name, frameRate = 30f };
        foreach (var (prop, times, values) in curves)
        {
            var keys = new Keyframe[times.Length];
            for (int i = 0; i < times.Length; i++) keys[i] = new Keyframe(times[i], values[i]);
            var curve = new AnimationCurve(keys);
            for (int i = 0; i < keys.Length; i++) AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
            string field = prop.StartsWith("localPosition") ? "m_LocalPosition" + prop.Substring("localPosition".Length)
                                                            : "m_LocalScale" + prop.Substring("localScale".Length);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Visual", typeof(Transform), field), curve);
        }
        // A missing axis would snap to 0, so key the unused scale/position axes too.
        foreach (var field in new[] { "m_LocalScale.z" })
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Visual", typeof(Transform), field), AnimationCurve.Constant(0f, length, 1f));
        foreach (var field in new[] { "m_LocalPosition.x", "m_LocalPosition.z" })
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Visual", typeof(Transform), field), AnimationCurve.Constant(0f, length, 0f));
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        string path = $"{Dir}/{name}.anim";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }
}
