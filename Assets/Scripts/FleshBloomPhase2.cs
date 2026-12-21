using Motion = BossClipPlayer.Motion;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
[RequireComponent(typeof(Animator), typeof(CharacterController))]
public class FleshBloomPhase2 : MonoBehaviour
{
    public Transform player;
    [Min(1)] public int maxHealth = 150;
    public int CurrentHealth { get; private set; }

    [Header("Movement")]
    [Min(0)] public float detectionRange = 12f;
    [Min(0)] public float walkSpeed = 1.6f, runSpeed = 4.5f, runBeyond = 4f;
    [Header("Melee")]
    public int damage = 25;
    [Min(0)] public float attackRange = 2f, attackCooldown = 0.45f;
    [Range(0f,1f)] public float hitTime = 0.78f;
    public string playerDamageMethod = "TakeDamage";
    public bool reactToHits = true;
    [Min(0)] public float flinchCooldown = 3f;

    [Header("Arrival and death")]
    [Min(0)] public float eatSeconds = 2.4f, riseSeconds = 0.6f, corpseSeconds = 3f;
    [Tooltip("Leave blank to finish the fight in this scene.")]
    public string nextScene;

    BossClipPlayer motion;
    CharacterController motor;
    [Header("Optional clip overrides (auto-read from Animator)")]
    private AnimationClip idleClip, walkClip, runClip, attackClip, hitClip, eatClip, deathClip;
    bool fighting, dead, arriving;
    Vector3 arrivalPoint;
    Quaternion arrivalRotation;
    float lockedUntil, nextAttack, nextFlinch, nextSearch;
    float attackLength, deathLength, hitLength;

    void Awake()
    {
        motor = GetComponent<CharacterController>();
        GetComponent<Animator>().applyRootMotion = false;
        CurrentHealth = Mathf.Max(1, maxHealth);
    }

    IEnumerator Start()
    {
        motion = new BossClipPlayer(GetComponent<Animator>());
        motion.Bind(Motion.Idle, idleClip, "idle mutant zombie", "Idle");
        motion.Bind(Motion.Walk, walkClip, "walk mutant zombie", "Walk");
        motion.Bind(Motion.Run, runClip, "run mutant zombie", "Run");
        motion.Bind(Motion.Attack, attackClip, "attack mutant zombie.001", "attack mutant zombie", "Attack");
        motion.Bind(Motion.Hit, hitClip, "hit reaction mutant zombie", "Hit");
        motion.Bind(Motion.Eat, eatClip, "eating mutant zombie", "Intro", "Eat");
        motion.Bind(Motion.Death, deathClip, "death mutant zombie", "Death");
        if (!motion.Open()) { enabled = false; yield break; }
        attackLength = motion.Length(Motion.Attack);
        deathLength = motion.Length(Motion.Death);
        hitLength = motion.Length(Motion.Hit);

        if (eatSeconds > 0)
        {
            // Keep the spawn pose until both the eating motion and the rise finish.
            // Even SimpleMove(Vector3.zero) applies gravity, so skip it completely.
            arriving = true;
            arrivalPoint = transform.position;
            arrivalRotation = transform.rotation;
            motor.enabled = false;
            motion.Play(Motion.Eat, eatSeconds, riseSeconds);
            yield return new WaitForSeconds(eatSeconds + Mathf.Max(0, riseSeconds));
            transform.SetPositionAndRotation(arrivalPoint, arrivalRotation);
            arriving = false;
        }
        motion.Move(0, walkSpeed, runSpeed);
        motor.enabled = true;
        fighting = true;
        nextFlinch = Time.time + 0.6f;
        nextAttack = Time.time + 0.25f;
    }

    void LateUpdate()
    {
        motion?.Sample();
        if (arriving) transform.SetPositionAndRotation(arrivalPoint, arrivalRotation);
    }

    void OnDestroy() => motion?.Close();

    void Update()
    {
        if (!fighting || dead || Time.timeScale == 0) return;
        if (Time.time < lockedUntil) { motor.SimpleMove(Vector3.zero); return; }
        if (!player && Time.time >= nextSearch)
        {
            nextSearch = Time.time + 0.5f;
            var obj = GameObject.FindWithTag("Player");
            if (obj) player = obj.transform;
        }
        if (!player || !player.gameObject.activeInHierarchy ||
            Vector3.Distance(transform.position, player.position) > detectionRange)
        {
            Move(0);
            return;
        }

        Vector3 d = player.position - transform.position;
        d.y = 0;
        if (d.sqrMagnitude > 0.001f) transform.forward = d.normalized;
        if (d.magnitude > attackRange) Move(d.magnitude > runBeyond ? runSpeed : walkSpeed);
        else if (Time.time < nextAttack) Move(0);
        else
        {
            motor.SimpleMove(Vector3.zero);
            motion.Play(Motion.Attack, attackLength);
            lockedUntil = Time.time + attackLength;
            nextAttack = lockedUntil + attackCooldown;
            Invoke(nameof(Hit), attackLength * hitTime);
        }
    }

    void Move(float speed)
    {
        Vector3 before = transform.position;
        motor.SimpleMove(transform.forward * speed);
        var v = (transform.position - before) / Mathf.Max(Time.deltaTime, 0.00001f);
        v.y = 0;
        motion.Move(speed > 0 ? v.magnitude : 0, walkSpeed, runSpeed);
    }

    void Hit()
    {
        if (!fighting || !player || !player.gameObject.activeInHierarchy) return;
        Vector3 d = player.position - transform.position;
        if (Mathf.Abs(d.y) > 1.8f) return;
        d.y = 0;
        if (d.magnitude > attackRange + 0.2f || Vector3.Angle(transform.forward, d) > 65f) return;
        var target = player.GetComponent<Collider>();
        var aim = target && target.enabled ? target.bounds.center : player.position + Vector3.up * 0.8f;
        if (Physics.Linecast(motor.bounds.center, aim, out RaycastHit hit,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(player)) return;
        player.SendMessage(playerDamageMethod, damage);
    }

    public void TakeDamage(int amount)
    {
        if (!isActiveAndEnabled || !fighting || amount <= 0) return;
        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        if (CurrentHealth == 0)
        {
            dead = true;
            fighting = false;
            CancelInvoke();
            motor.enabled = false;
            StartCoroutine(Die());
        }
        else if (reactToHits && Time.time >= lockedUntil && Time.time >= nextFlinch)
        {
            motion.Play(Motion.Hit, hitLength);
            lockedUntil = Time.time + hitLength;
            nextFlinch = lockedUntil + flinchCooldown;
        }
    }

    IEnumerator Die()
    {
        motion.Play(Motion.Death, deathLength);
        yield return new WaitForSecondsRealtime(deathLength + corpseSeconds);
        if (!string.IsNullOrWhiteSpace(nextScene))
        {
            if (Application.CanStreamedLevelBeLoaded(nextScene)) SceneManager.LoadScene(nextScene);
            else Debug.LogError("Scene missing from build list: " + nextScene, this);
        }
        Destroy(gameObject);
    }

    [ContextMenu("Test death in Play Mode")]
    void TestDeath() { if (Application.isPlaying) TakeDamage(CurrentHealth); }
    void OnDisable() => CancelInvoke();
}
