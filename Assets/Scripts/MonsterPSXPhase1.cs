using Motion = BossClipPlayer.Motion;
using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Animator), typeof(CharacterController))]
public class MonsterPSXPhase1 : MonoBehaviour
{
    public Transform player;
    [Min(1)] public int maxHealth = 150;
    public int CurrentHealth { get; private set; }
    [Header("Movement")]
    [Min(0)] public float detectionRange = 12f;
    [Min(0)] public float walkSpeed = 1.2f, runSpeed = 3.5f, runBeyond = 4f;

    [Header("Lunge")]
    public int damage = 15;
    public float attackRange = 1.5f;
    [Min(0)] public float attackCooldown = 0.69f;
    public string playerDamageMethod = "TakeDamage";

    [Header("Scream")]
    public AudioSource voice;
    public AudioClip screamSound;
    public int screamDamage = 20;
    public float screamDistance = 7f, secondsFar = 3f, screamCooldown = 6f;

    [Header("Transformation")]
    public FleshBloomPhase2 phase2;
    public ParticleSystem transformationFX;
    [Min(0)] public float swapAfter = 2f, fxLeadSeconds = 0.45f;
    [Min(0.1f)] public float fxLifetime = 3f;

    BossClipPlayer motion;
    CharacterController motor;
    [Header("Optional clip overrides (auto-read from Animator)")]
    private AnimationClip idleClip, walkClip, runClip, attackClip, screamClip, wallClip;
    bool changing, alerted;
    float lockedUntil, nextAttack, nextSearch, nextScream, farSince = -1;
    const float Swing = 1.21f;

    void Awake()
    {
        motor = GetComponent<CharacterController>();
        GetComponent<Animator>().applyRootMotion = false;
        CurrentHealth = Mathf.Max(1, maxHealth);
        if (!phase2) phase2 = GetComponentInChildren<FleshBloomPhase2>(true);
        if (!phase2 || transform.IsChildOf(phase2.transform))
        {
            Debug.LogError("Assign a separate FLESHBLOOM object as Phase 2.", this);
            enabled = false;
            return;
        }
        phase2.gameObject.SetActive(false);
        if (transformationFX)
            transformationFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    void Start()
    {
        motion = new BossClipPlayer(GetComponent<Animator>());
        motion.Bind(Motion.Idle, idleClip, "Idle_Watchful", "Idle");
        motion.Bind(Motion.Walk, walkClip, "Walk_Nervous", "Walk");
        motion.Bind(Motion.Run, runClip, "Run_Frantic", "Run");
        motion.Bind(Motion.Attack, attackClip, "Attack_Lunge", "Attack");
        motion.Bind(Motion.Scream, screamClip, "Scream_lol", "Scream");
        motion.Bind(Motion.Wall, wallClip, "WallSlam_Recover", "Wall", "WallSlam");
        if (!motion.Open()) enabled = false;
    }

    void LateUpdate() => motion?.Sample();
    void OnDestroy() => motion?.Close();

    void Update()
    {
        if (changing || Time.timeScale == 0) return;
        if (!player && Time.time >= nextSearch)
        {
            nextSearch = Time.time + 0.5f;
            var target = GameObject.FindWithTag("Player");
            if (target) player = target.transform;
        }

        bool seen = player && player.gameObject.activeInHierarchy &&
            Vector3.Distance(transform.position, player.position) <= detectionRange;
        if (!seen)
        {
            alerted = false;
            CancelInvoke();
        }
        if (!seen || !CanScream())
        {
            farSince = -1;
            CancelInvoke(nameof(ScreamHit));
        }
        else if (farSince < 0) farSince = Time.time;

        if (Time.time < lockedUntil) { motor.SimpleMove(Vector3.zero); return; }
        if (!seen) { Move(0); return; }

        Vector3 delta = player.position - transform.position;
        delta.y = 0;
        if (delta.sqrMagnitude > 0.001f) transform.forward = delta.normalized;
        if (!alerted)
        {
            alerted = true;
            Scream(Swing); // The first warning never damages the player.
        }
        else if (delta.magnitude <= attackRange && Time.time >= nextAttack)
        {
            PlayAction(Motion.Attack, Swing);
            nextAttack = lockedUntil + attackCooldown;
            Invoke(nameof(LungeHit), 0.66f);
        }
        else if (screamDamage > 0 && farSince >= 0 && Time.time - farSince >= secondsFar
                 && Time.time >= nextScream)
        {
            Scream(Swing);
            nextScream = Time.time + screamCooldown;
            farSince = Time.time;
            Invoke(nameof(ScreamHit), 0.55f);
        }
        else
        {
            float speed = delta.magnitude > runBeyond ? runSpeed : walkSpeed;
            Move(delta.magnitude <= attackRange ? 0 : speed);
            return;
        }
        motor.SimpleMove(Vector3.zero);
    }

    void Move(float speed)
    {
        Vector3 before = transform.position;
        motor.SimpleMove(transform.forward * speed);
        var v = (transform.position - before) / Mathf.Max(Time.deltaTime, 0.00001f);
        v.y = 0;
        motion.Move(speed > 0 ? v.magnitude : 0, walkSpeed, runSpeed);
        if (speed > walkSpeed && (motor.collisionFlags & CollisionFlags.Sides) != 0 &&
            Vector3.Dot(v, transform.forward) < speed * 0.25f)
            PlayAction(Motion.Wall, 2.625f);
    }

    void PlayAction(Motion action, float duration)
    {
        lockedUntil = Time.time + duration;
        motion.Play(action, duration);
    }

    void Scream(float duration)
    {
        PlayAction(Motion.Scream, duration);
        if (voice && screamSound) voice.PlayOneShot(screamSound);
    }

    bool ClearShot()
    {
        var target = player.GetComponent<Collider>();
        var aim = target && target.enabled ? target.bounds.center : player.position + Vector3.up * 0.8f;
        return !Physics.Linecast(motor.bounds.center, aim, out RaycastHit hit,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(player);
    }

    bool CanScream()
    {
        if (!alerted || !player || !player.gameObject.activeInHierarchy) return false;
        Vector3 d = player.position - transform.position;
        if (d.magnitude > detectionRange) return false;
        d.y = 0;
        return d.magnitude >= screamDistance && d.magnitude > attackRange && ClearShot();
    }

    void ScreamHit()
    {
        if (!changing && CanScream()) player.SendMessage(playerDamageMethod, screamDamage);
    }

    void LungeHit()
    {
        if (changing || !player || !player.gameObject.activeInHierarchy) return;
        Vector3 delta = player.position - transform.position;
        if (Mathf.Abs(delta.y) > 1.8f) return;
        delta.y = 0;
        if (delta.magnitude <= attackRange + 0.2f && Vector3.Angle(transform.forward, delta) <= 65 && ClearShot())
            player.SendMessage(playerDamageMethod, damage);
    }

    public void TakeDamage(int amount)
    {
        if (!isActiveAndEnabled || motion == null || changing || amount <= 0) return;
        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        if (CurrentHealth > 0) return;
        changing = true;
        CancelInvoke();
        StartCoroutine(TransformBoss());
    }

    IEnumerator TransformBoss()
    {
        if (swapAfter > 0)
        {
            Scream(swapAfter);
        }
        float lead = Mathf.Clamp(fxLeadSeconds, 0, swapAfter);
        if (swapAfter > lead) yield return new WaitForSeconds(swapAfter - lead);
        if (transformationFX && !transform.IsChildOf(transformationFX.transform)
            && !phase2.transform.IsChildOf(transformationFX.transform))
        {
            // The scene's original effect loops. Play a temporary copy only once.
            var fx = Instantiate(transformationFX, transformationFX.transform.parent, false);
            fx.transform.SetParent(null, true);
            fx.gameObject.SetActive(true);
            fx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            foreach (var part in fx.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = part.main;
                main.loop = false;
            }
            fx.Play(true);
            Destroy(fx.gameObject, fxLifetime);
        }
        if (lead > 0) yield return new WaitForSeconds(lead);

        motor.enabled = false;
        var second = phase2.transform;
        if (second.IsChildOf(transform)) second.SetParent(transform.parent, true);
        second.SetPositionAndRotation(transform.position, transform.rotation);
        phase2.player = player;
        phase2.gameObject.SetActive(true);
        gameObject.SetActive(false);
        motion.Close();
    }

    [ContextMenu("Test phase switch in Play Mode")]
    void TestSwitch() { if (Application.isPlaying) TakeDamage(CurrentHealth); }
    void OnDisable() => CancelInvoke();
}
