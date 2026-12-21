using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Plain helper, not a component. Sample the clips on the model's own Animator.
// A continuous phase keeps the legs cycling even for FBX takes with Loop Time off.
internal sealed class BossClipPlayer
{
    public enum Motion { Idle, Walk, Run, Attack, Scream, Wall, Eat, Hit, Death }
    readonly Animator animator;
    readonly RuntimeAnimatorController original;
    readonly AnimationClip[] clips = new AnimationClip[9];
    readonly AnimationClipPlayable[] tracks = new AnimationClipPlayable[9];
    readonly AnimationClip[] source;
    PlayableGraph graph;
    AnimationMixerPlayable mixer;
    float gait, blend, startTime, duration, rise;
    int action = -1;
    bool missing;

    public BossClipPlayer(Animator target)
    {
        animator = target;
        original = target.runtimeAnimatorController;
        source = original ? original.animationClips : Array.Empty<AnimationClip>();
    }

    static bool Usable(AnimationClip clip) =>
        clip && !clip.empty && !clip.legacy && clip.length > 0;

    static string Key(string name)
    {
        string key = name.Substring(name.LastIndexOf('|') + 1);
        return key.Trim().Replace('.', '_').ToLowerInvariant();
    }

    public void Bind(Motion motion, AnimationClip assigned, params string[] aliases)
    {
        int index = (int)motion;
        if (Usable(assigned)) { clips[index] = assigned; return; }
        foreach (string alias in aliases)
            foreach (var clip in source)
                if (Usable(clip) && Key(clip.name) == Key(alias))
                {
                    clips[index] = clip;
                    return;
                }
        missing = true;
        Debug.LogError(animator.name + " needs its " + motion + " clip. Drag " + aliases[0] +
            " from the expanded model into the phase script's " + motion + " Clip field.", animator);
    }

    public bool Open()
    {
        if (missing) return false;
        animator.enabled = true;
        animator.runtimeAnimatorController = null;
        animator.applyRootMotion = false;
        animator.speed = 1;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        graph = PlayableGraph.Create(animator.name + " boss motion");
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        mixer = AnimationMixerPlayable.Create(graph, clips.Length);
        var output = AnimationPlayableOutput.Create(graph, "Boss", animator);
        output.SetSourcePlayable(mixer);
        for (int i = 0; i < clips.Length; i++)
        {
            if (!clips[i]) continue;
            tracks[i] = AnimationClipPlayable.Create(graph, clips[i]);
            tracks[i].SetSpeed(0);
            graph.Connect(tracks[i], 0, mixer, i);
        }
        graph.Play();
        Sample();
        return true;
    }

    public float Length(Motion motion) => clips[(int)motion].length;

    public void Play(Motion motion, float seconds, float blendToIdle = 0)
    {
        action = (int)motion;
        duration = Mathf.Max(0.001f, seconds);
        startTime = motion == Motion.Death ? Time.unscaledTime : Time.time;
        rise = Mathf.Max(0, blendToIdle);
        blend = 0;
        gait = 0;
    }

    public void Move(float actualSpeed, float walkSpeed, float runSpeed)
    {
        action = -1;
        float walk = Mathf.Max(0.01f, walkSpeed);
        float run = Mathf.Max(walk + 0.01f, runSpeed);
        // Use a full stride at normal walking speed. Never restart the clip per frame.
        blend = actualSpeed < 0.025f ? 0f :
            Mathf.Clamp01(actualSpeed / walk) + Mathf.InverseLerp(walk, run, actualSpeed);
    }

    void Pose(int i, float normalized, float weight)
    {
        if (weight <= 0) return;
        tracks[i].SetTime(Mathf.Clamp01(normalized) * Mathf.Max(0f, clips[i].length - 0.0001f));
        mixer.SetInputWeight(i, weight);
    }

    public void Sample()
    {
        if (!graph.IsValid()) return;
        for (int i = 0; i < clips.Length; i++)
            if (clips[i]) mixer.SetInputWeight(i, 0);
        if (action >= 0)
        {
            float now = action == (int)Motion.Death ? Time.unscaledTime : Time.time;
            float t = now - startTime;
            float idle = rise > 0 ? Mathf.SmoothStep(0, 1, (t - duration) / rise) : 0;
            Pose(action, t / duration, 1 - idle);
            Pose(0, 0, idle);
        }
        else
        {
            float running = Mathf.Clamp01(blend - 1);
            float moving = Mathf.Clamp01(blend);
            float stride = Mathf.Lerp(clips[1].length, clips[2].length, running);
            if (moving > 0) gait = Mathf.Repeat(gait + Time.deltaTime / stride, 1f);
            Pose(0, Mathf.Repeat(Time.time / clips[0].length, 1f), 1 - moving);
            Pose(1, gait, moving - running);
            Pose(2, gait, running);
        }
        graph.Evaluate(0f);
    }

    public void Close()
    {
        if (!graph.IsValid()) return;
        graph.Destroy();
        if (animator) animator.runtimeAnimatorController = original;
    }
}
