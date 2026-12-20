using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine;

[RequireComponent(typeof(Animator), typeof(CharacterController))]
public class SimpleMonsterAI : MonoBehaviour
{
    public Transform player;
    public float detectionRange = 12f, attackRange = 1.5f;
    public float walkSpeed = 1.2f, runSpeed = 3.5f;
    public int damage = 15;

    public int maxHealth = 300;
    int health;
    bool dead;
    public int CurrentHealth => health;

    [Header("Phase two • switch at 50% HP")]
    [Tooltip("Animator on a direct child of this boss. Give that model its own controller.")]
    public Animator phaseTwoAnimator;
    public AudioSource voice;
    public AudioClip screamSound;
    const float SwingSeconds = 59f / 60f;
    const float IntroSeconds = 79f / 60f;
    [Header("FLESHBLOOM arrival")]
    [Tooltip("Drag eating mutant zombie from the FLESHBLOOM FBX. Otherwise search the controller by clip name.")]
    public AnimationClip transformationClip;
    [Tooltip("Optional. Drag idle mutant zombie for a smooth end pose, or let the controller supply it.")]
    public AnimationClip riseIdleClip;
    [Tooltip("Ignore further hits during Windup, Crouch and Rise. The initial hit still applies.")]
    public bool protectTransformation = true;

    PlayableGraph arrivalGraph;
    AnimationMixerPlayable arrivalMixer;
    AnimationClipPlayable arrivalMotion, idlePose;
    RuntimeAnimatorController combatController;
    float arrivalLength;
    bool haveIdlePose;

    [Header("Transformation")]
    [Tooltip("Optional non-looping particle burst on the main boss root or a separate child.")]
    public ParticleSystem transformationFX;
    [Range(0.5f, 5f)] public float swapAfter = 2f;
    [Range(0.6f, 6f)] public float eatSeconds = 2.4f;
    [Min(0f)] public float fxLeadSeconds = 0.45f;
    [Header("Death")]
    [Min(0f)] public float corpseSeconds = 3f;
    [Tooltip("Drag the death mutant zombie animation clip from the expanded FLESHBLOOM FBX here.")]
    public AnimationClip deathClip;
    public bool logDamage = true;
    PlayableGraph deathGraph;
    public string deathStateName = "Death";
    [Header("Return to combat")]
    [Min(0.1f)] public float riseSeconds = 0.6f;
    enum Stage { Combat, Windup, Crouch, Rise }
    Stage stage;
    float stageEnd;
    bool burstPlayed;
    float nextFlinch;
    bool inPhaseTwo;
    bool switchAttempted;
    enum PhaseAction { Idle = 0, Walk = 1, Run = 2, Attack = 3, Hit = 4, Eat = 5, Death = 6 }
    static readonly int ActionId = Animator.StringToHash("Action");

    [Header("Ranged scream")]
    [Tooltip("Keep this above Attack Range and below Detection Range.")]
    [Min(0f)] public float screamDistance = 7f;
    [Min(0.1f)] public float secondsFar = 3f;
    [Min(0f)] public float screamCooldown = 6f;
    [Min(0)] public int screamDamage = 20;
    [Tooltip("Use TakeDamage for the pasted script, or DecreaseHealth for Shooter's PlayerHealth.")]
    public string playerDamageMethod = "TakeDamage";

    const string Prefix = "Base Layer.MonsterPSX_Rig|";
    float ScreamDuration => inPhaseTwo ? SwingSeconds : 1.21f;
    Animator anim;
    CharacterController motor;
    string state;
    bool alerted;
    float busyUntil, nextAttack, nextSearch;

    Transform trackedPlayer;
    float farSince = -1f, nextScream, screamHitAt;
    bool screamPending;

    void Reset()
    {
        var body = GetComponent<CharacterController>();
        body.height = 1.7f;
        body.radius = 0.32f;
        body.center = Vector3.up * 0.85f;
    }

    void Awake()
    {
        motor = GetComponent<CharacterController>();
        anim = GetComponent<Animator>();
        anim.applyRootMotion = false;
        health = maxHealth;

        if (!phaseTwoAnimator) return;
        if (phaseTwoAnimator.transform.parent != transform)
        {
            Debug.LogError("Phase Two Animator must be on a direct child of the boss.", this);
            phaseTwoAnimator = null;
            return;
        }
        phaseTwoAnimator.gameObject.SetActive(false);
    }

    void Start()
    {
        if (dead || inPhaseTwo || stage != Stage.Combat) return;
        state = "Idle_Watchful";
        anim.Play(Prefix + state, 0, 0f);
    }

    void Update()
    {
        if (dead || Time.timeScale == 0f) return;
        if (stage != Stage.Combat)
        {
            motor.SimpleMove(Vector3.zero);
            AdvanceTransformation();
            return;
        }
        // Return through Idle so a consecutive attack can start again with self transitions off.
        if (stage == Stage.Combat && inPhaseTwo && Time.time >= busyUntil &&
            (state == "Scream_lol" || state == "Attack_Lunge" || state == "WallSlam_Recover"))
        {
            Play("Idle_Watchful", 0.1f);
        }
        UpdateScream();

        Vector3 velocity = Time.time < busyUntil ? Vector3.zero : ChooseMove();
        motor.SimpleMove(velocity);

        if (state == "Run_Frantic" && (motor.collisionFlags & CollisionFlags.Sides) != 0
            && Vector3.Dot(motor.velocity, transform.forward) < runSpeed * 0.25f)
            Play("WallSlam_Recover", inPhaseTwo ? SwingSeconds : 2.625f);
    }

    // Runs even during animation locks so cover or closing the gap can interrupt a scream.
    void UpdateScream()
    {
        if (player != trackedPlayer)
        {
            trackedPlayer = player;
            farSince = -1f;
            screamPending = false;
        }

        if (!alerted || !InScreamRange())
        {
            farSince = -1f;
            screamPending = false;
            return;
        }

        if (screamPending)
        {
            if (Time.time >= screamHitAt)
            {
                screamPending = false; // One damage pulse per scream.
                DamagePlayer(screamDamage);
            }
            return;
        }

        if (farSince < 0f) farSince = Time.time;
        if (Time.time - farSince < secondsFar || Time.time < busyUntil || Time.time < nextScream)
            return;

        Vector3 facing = player.position - transform.position;
        facing.y = 0;
        if (facing.sqrMagnitude > 0.001f) transform.forward = facing.normalized;

        Play("Scream_lol", ScreamDuration);
        farSince = Time.time;
        nextScream = Time.time + screamCooldown;
        screamHitAt = Time.time + (inPhaseTwo ? ScreamDuration * 0.78f : 0.55f);
        screamPending = true;
    }

    bool InScreamRange()
    {
        if (!player || !player.gameObject.activeInHierarchy) return false;
        Vector3 delta = player.position - transform.position;
        if (delta.magnitude > detectionRange) return false;
        delta.y = 0;
        if (delta.magnitude < screamDistance || delta.magnitude <= attackRange) return false;

        Collider target = player.GetComponent<Collider>();
        Vector3 aim = target && target.enabled ? target.bounds.center : player.position + Vector3.up * 0.8f;
        return !Physics.Linecast(motor.bounds.center, aim, out RaycastHit hit,
                   Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
               || hit.transform == player || hit.transform.IsChildOf(player);
    }

    Vector3 ChooseMove()
    {
        if (!player && Time.time >= nextSearch)
        {
            nextSearch = Time.time + 0.5f;
            var found = GameObject.FindGameObjectWithTag("Player");
            if (found) player = found.transform;
        }

        if (!player || !player.gameObject.activeInHierarchy ||
            Vector3.Distance(player.position, transform.position) > detectionRange)
        {
            alerted = false;
            Play("Idle_Watchful");
            return Vector3.zero;
        }

        Vector3 direction = player.position - transform.position;
        direction.y = 0;
        if (direction.sqrMagnitude > 0.001f) transform.forward = direction.normalized;

        if (!alerted)
        {
            alerted = true;
            Play("Scream_lol", ScreamDuration); // First alert is harmless.
            return Vector3.zero;
        }

        if (direction.magnitude <= attackRange)
        {
            if (Time.time >= nextAttack)
            {
                float attackSeconds = inPhaseTwo ? SwingSeconds : 1.21f;
                Play("Attack_Lunge", attackSeconds);
                nextAttack = Time.time + attackSeconds + 0.69f;
                Invoke(nameof(Hit), inPhaseTwo ? attackSeconds * 0.78f : 0.66f);
            }
            else Play("Idle_Watchful");
            return Vector3.zero;
        }

        bool run = direction.magnitude > 4f;
        Play(run ? "Run_Frantic" : "Walk_Nervous");
        return direction.normalized * (run ? runSpeed : walkSpeed);
    }

    void Hit()
    {
        if (dead || !player || !player.gameObject.activeInHierarchy) return;
        Vector3 offset = player.position - transform.position;
        if (Mathf.Abs(offset.y) > 1.8f) return;
        offset.y = 0;
        if (offset.magnitude > attackRange + 0.2f || Vector3.Angle(transform.forward, offset) > 65f) return;

        if (Physics.Raycast(motor.bounds.center, offset.normalized, out RaycastHit hit,
            offset.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            && !hit.transform.IsChildOf(player)) return;

        DamagePlayer(damage);
    }

    void DamagePlayer(int amount)
    {
        if (amount > 0 && !dead && player && player.gameObject.activeInHierarchy)
            player.SendMessage(playerDamageMethod, amount, SendMessageOptions.RequireReceiver);
    }

    public void TakeDamage(int amount)
    {
        if (dead || amount <= 0) return;
        if (protectTransformation && stage != Stage.Combat) return;
        health = Mathf.Max(0, health - amount);
        if (logDamage) Debug.Log("Boss hit for " + amount + " | HP " + health + "/" + maxHealth, this);
        if (health == 0)
        {
            Die();
            return;
        }

        // An attack may skip past exactly 50%. Never refill HP on a form change.
        if (!switchAttempted && health <= maxHealth * 0.5f)
        {
            switchAttempted = true;
            BeginTransformation();
            return;
        }

        // Flinch between actions. Repeated fire cannot lock the boss in Hit.
        if (stage == Stage.Combat && inPhaseTwo && Time.time >= busyUntil && Time.time >= nextFlinch)
        {
            Play("WallSlam_Recover", SwingSeconds);
            nextFlinch = Time.time + 3f;
        }
    }

    void BeginTransformation()
    {
        if (!phaseTwoAnimator || !phaseTwoAnimator.runtimeAnimatorController)
        {
            Debug.LogWarning("Assign Phase Two Animator and its controller.", this);
            return;
        }
        CancelInvoke(nameof(Hit));
        screamPending = false;
        farSince = -1f;
        // Visual tell only. No ranged damage is scheduled by Play.
        anim.speed = 1.08f / Mathf.Max(0.1f, swapAfter);
        Play("Scream_lol", swapAfter);
        stage = Stage.Windup;
        stageEnd = Time.time + swapAfter;
    }

    void AdvanceTransformation()
    {
        if (stage == Stage.Windup && !burstPlayed && Time.time >= stageEnd - fxLeadSeconds)
        {
            burstPlayed = true;
            if (transformationFX) transformationFX.Play(true);
        }
        if (arrivalGraph.IsValid())
        {
            if (stage == Stage.Crouch)
                SampleArrival(1f - (stageEnd - Time.time) / Mathf.Max(0.01f, eatSeconds), 0f);
            else if (stage == Stage.Rise)
                SampleArrival(1f, 1f - (stageEnd - Time.time) / Mathf.Max(0.01f, riseSeconds));
        }
        if (Time.time < stageEnd) return;

        switch (stage)
        {
            case Stage.Windup:
                anim.speed = 1f;
                SwitchForm();
                if (!inPhaseTwo)
                {
                    stage = Stage.Combat;
                    return;
                }
                stage = Stage.Crouch;
                stageEnd = Time.time + eatSeconds;
                break;
            case Stage.Crouch:
                anim.speed = 1f;
                if (!arrivalGraph.IsValid())
                    anim.SetInteger(ActionId, (int)PhaseAction.Idle);
                state = "Idle_Watchful";
                stage = Stage.Rise;
                stageEnd = Time.time + riseSeconds;
                break;
            case Stage.Rise:
                EndArrival();
                if (logDamage) Debug.Log("FLESHBLOOM intro finished. Combat enabled.", this);
                busyUntil = Time.time;
                nextAttack = Time.time + 0.25f;
                nextFlinch = Time.time + 0.6f;
                stage = Stage.Combat;
                break;
        }
    }

    void SwitchForm(bool dying = false)
    {
        if (!phaseTwoAnimator || !phaseTwoAnimator.runtimeAnimatorController)
        {
            Debug.LogWarning("Assign Phase Two Animator and its controller. Keeping the original form.", this);
            return;
        }

        // Check the second controller before hiding anything on the first form.
        phaseTwoAnimator.applyRootMotion = false;
        phaseTwoAnimator.enabled = true;
        phaseTwoAnimator.gameObject.SetActive(true);
        if (!System.Array.Exists(phaseTwoAnimator.parameters,
            p => p.nameHash == ActionId && p.type == AnimatorControllerParameterType.Int))
        {
            phaseTwoAnimator.gameObject.SetActive(false);
            Debug.LogError("FLESHBLOOM needs an Int parameter named Action on its Animator Controller.", this);
            return;
        }

        CancelInvoke(nameof(Hit));
        screamPending = false;
        farSince = -1f;
        busyUntil = 0f;

        anim.enabled = false;
        foreach (Renderer part in GetComponentsInChildren<Renderer>(true))
        {
            if (part.transform.IsChildOf(phaseTwoAnimator.transform)) continue;
            if (transformationFX && part.transform.IsChildOf(transformationFX.transform)) continue;
            if (part is SkinnedMeshRenderer || part is MeshRenderer) part.enabled = false;
        }

        anim = phaseTwoAnimator;
        inPhaseTwo = true;
        if (dying) return;
        state = "Eat";
        if (!StartArrival())
        {
            anim.speed = (IntroSeconds - 0.18f) / Mathf.Max(0.1f, eatSeconds);
            anim.SetInteger(ActionId, (int)PhaseAction.Eat);
        }
        busyUntil = Time.time + eatSeconds;
        nextFlinch = busyUntil + 1f;
        alerted = player && player.gameObject.activeInHierarchy &&
            Vector3.Distance(player.position, transform.position) <= detectionRange;
        Debug.Log("Phase two started with " + health + "/" + maxHealth + " HP.", this);
    }

    static bool CanSample(AnimationClip clip)
    {
        return clip && !clip.legacy && !clip.empty && clip.length > 0f;
    }

    AnimationClip FindMotion(AnimationClip assigned, string keyword)
    {
        if (assigned) return assigned;
        foreach (var clip in anim.runtimeAnimatorController.animationClips)
            if (CanSample(clip) && clip.name.IndexOf(keyword, System.StringComparison.OrdinalIgnoreCase) >= 0)
                return clip;
        return null;
    }

    // These two clips are sampled on the second skeleton only. No Animator
    // transition can interrupt the intro, even if the controller starts at Idle.
    bool StartArrival()
    {
        var eat = FindMotion(transformationClip, "eat");
        var idle = FindMotion(riseIdleClip, "idle");
        if (!CanSample(eat))
        {
            Debug.LogWarning("Assign eating mutant zombie to Transformation Clip. Falling back to Action 5.", this);
            return false;
        }

        combatController = anim.runtimeAnimatorController;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        anim.speed = 1f;
        anim.runtimeAnimatorController = null;
        anim.applyRootMotion = false;
        arrivalLength = Mathf.Max(0f, eat.length - 0.001f);
        haveIdlePose = CanSample(idle);
        arrivalGraph = PlayableGraph.Create("FleshBloomArrival");
        arrivalGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        var output = AnimationPlayableOutput.Create(arrivalGraph, "Arrival", anim);
        arrivalMixer = AnimationMixerPlayable.Create(arrivalGraph, haveIdlePose ? 2 : 1);
        output.SetSourcePlayable(arrivalMixer);
        arrivalMotion = AnimationClipPlayable.Create(arrivalGraph, eat);
        arrivalMotion.SetSpeed(0);
        arrivalGraph.Connect(arrivalMotion, 0, arrivalMixer, 0);
        if (haveIdlePose)
        {
            idlePose = AnimationClipPlayable.Create(arrivalGraph, idle);
            idlePose.SetSpeed(0);
            idlePose.SetTime(0);
            arrivalGraph.Connect(idlePose, 0, arrivalMixer, 1);
        }
        else Debug.LogWarning("Set Rise Idle Clip for a smooth blend back to combat.", this);

        arrivalGraph.Play();
        SampleArrival(0f, 0f);
        if (logDamage) Debug.Log("Playing FLESHBLOOM intro directly: " + eat.name, this);
        return true;
    }

    void SampleArrival(float progress, float rise)
    {
        float weight = haveIdlePose ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(rise)) : 0f;
        arrivalMotion.SetTime(arrivalLength * Mathf.Clamp01(progress));
        arrivalMixer.SetInputWeight(0, 1f - weight);
        if (haveIdlePose) arrivalMixer.SetInputWeight(1, weight);
        arrivalGraph.Evaluate(0f);
    }

    void EndArrival()
    {
        if (arrivalGraph.IsValid()) arrivalGraph.Destroy();
        if (!combatController || !anim) return;
        anim.runtimeAnimatorController = combatController;
        combatController = null;
        anim.speed = 1f;
        anim.applyRootMotion = false;
        anim.SetInteger(ActionId, (int)PhaseAction.Idle);
        if (anim.isActiveAndEnabled) anim.Update(0f);
    }

    PhaseAction ChoosePhaseAction(string action)
    {
        switch (action)
        {
            case "Walk_Nervous": return PhaseAction.Walk;
            case "Run_Frantic": return PhaseAction.Run;
            case "Scream_lol":
            case "Attack_Lunge": return PhaseAction.Attack;
            case "WallSlam_Recover": return PhaseAction.Hit;
            default: return PhaseAction.Idle;
        }
    }

    [ContextMenu("Replay intro in phase two")]
    void ReplayArrival()
    {
        if (!Application.isPlaying || !isActiveAndEnabled || dead || !inPhaseTwo || stage != Stage.Combat) return;
        CancelInvoke(nameof(Hit));
        screamPending = false;
        farSince = -1f;
        if (!StartArrival()) return;
        state = "Eat";
        stage = Stage.Crouch;
        stageEnd = Time.time + eatSeconds;
    }

    [ContextMenu("Test phase two in Play Mode")]
    void TestPhaseTwo()
    {
        if (!Application.isPlaying || !isActiveAndEnabled || dead || switchAttempted) return;
        TakeDamage(Mathf.Max(0, health - maxHealth / 2));
    }

    [ContextMenu("Test 10 damage in Play Mode")]
    void TestDamage()
    {
        if (Application.isPlaying && isActiveAndEnabled) TakeDamage(10);
    }

    [ContextMenu("Test lethal damage in Play Mode")]
    void TestDeath()
    {
        if (Application.isPlaying && isActiveAndEnabled) TakeDamage(health);
    }

    void OnDisable()
    {
        CancelInvoke(nameof(Hit));
        farSince = -1f;
        screamPending = false;
    }

    void Die()
    {
        dead = true;
        stage = Stage.Combat;
        EndArrival();
        if (voice) voice.Stop();
        CancelInvoke(nameof(Hit));
        screamPending = false;
        motor.enabled = false;
        anim.speed = 1f;
        if (transformationFX) transformationFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // MonsterPSX has no death take. A lethal hit can skip 50% or land mid-swap.
        if (!inPhaseTwo) SwitchForm(true);
        if (!inPhaseTwo)
        {
            Debug.LogError("Cannot play death. Check Phase Two Animator and its Action Int.", this);
            Destroy(gameObject, 1f);
            return;
        }

        anim.speed = 1f;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        anim.updateMode = AnimatorUpdateMode.UnscaledTime;
        // Use the assigned FBX clip even if an Any State transition would interrupt Death.
        if (deathClip && !deathClip.legacy && !deathClip.empty && deathClip.length > 0f)
        {
            StartCoroutine(PlayDeathClip());
            return;
        }
        Debug.LogWarning("Assign the non-Legacy FLESHBLOOM death clip. Trying Action 6 instead.", this);
        anim.SetInteger(ActionId, (int)PhaseAction.Death);
        StartCoroutine(FinishDeath());
    }

    System.Collections.IEnumerator PlayDeathClip()
    {
        Debug.Log("Playing death directly: " + deathClip.name + " on " + anim.name, this);
        anim.runtimeAnimatorController = null;
        anim.applyRootMotion = false;
        deathGraph = PlayableGraph.Create("FleshBloomDeath");
        deathGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        var output = AnimationPlayableOutput.Create(deathGraph, "Death", anim);
        var clip = AnimationClipPlayable.Create(deathGraph, deathClip);
        output.SetSourcePlayable(clip);
        clip.SetSpeed(0);
        deathGraph.Play();
        // Hold just before the last sample so even a looping clip cannot wrap to frame zero.
        float last = Mathf.Max(0f, deathClip.length - 0.001f);
        float t = 0f;
        while (deathGraph.IsValid())
        {
            clip.SetTime(t);
            deathGraph.Evaluate(0f);
            if (t >= last) break;
            yield return null;
            t = Mathf.Min(last, t + Time.unscaledDeltaTime);
        }
        yield return new WaitForSecondsRealtime(corpseSeconds);
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (arrivalGraph.IsValid()) arrivalGraph.Destroy();
        if (deathGraph.IsValid()) deathGraph.Destroy();
    }

    System.Collections.IEnumerator FinishDeath()
    {
        int id = Animator.StringToHash("Base Layer." + deathStateName);
        bool named = anim.HasState(0, id);
        bool forced = false;
        bool entered = false;
        float elapsed = 0f;
        float limit = 8f;
        while (elapsed < limit)
        {
            yield return null;
            elapsed += Time.unscaledDeltaTime;
            var info = anim.GetCurrentAnimatorStateInfo(0);
            var clips = anim.GetCurrentAnimatorClipInfo(0);
            bool deathMotion = false;
            foreach (var c in clips)
                if (c.clip && c.clip.name.IndexOf("death", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    deathMotion = true;

            if ((named && info.fullPathHash == id) || deathMotion)
            {
                if (!entered)
                {
                    entered = true;
                    limit = Mathf.Max(limit, elapsed + info.length + 2f);
                    Debug.Log("FLESHBLOOM death entered.", this);
                    if (!deathMotion) Debug.LogWarning("Check Death's Motion. Expected the death mutant zombie clip.", this);
                }
                if (info.normalizedTime >= 1f) break;
            }
            else if (elapsed > 0.35f && !forced && named)
            {
                // Fallback for a missing or delayed Any State -> Death transition.
                forced = true;
                Debug.LogWarning("Forcing Death. Check Any State -> Death, Action Equals 6.", this);
                anim.Play(id, 0, 0f);
            }
            else if (!entered && elapsed > 1.5f)
            {
                Debug.LogError("Death did not start. Rename the state Death on Base Layer and assign the death mutant zombie clip.", this);
                break;
            }
        }
        if (elapsed >= limit) Debug.LogWarning("Death timed out. Check playback speed and transitions.", this);
        yield return new WaitForSecondsRealtime(corpseSeconds);
        Destroy(gameObject);
    }

    void Play(string action, float duration = 0f)
    {
        if (state == action && duration == 0f) return;
        if (action == "Scream_lol" && voice && screamSound)
            voice.PlayOneShot(screamSound);
        state = action;
        busyUntil = Time.time + duration;
        if (inPhaseTwo)
        {
            anim.SetInteger(ActionId, (int)ChoosePhaseAction(action));
            return;
        }
        if (action == "Scream_lol" && !anim.HasState(0, Animator.StringToHash(Prefix + action)))
            action = "Scream.lol";
        anim.CrossFadeInFixedTime(Prefix + action, 0.08f, 0, 0f);
    }
}
