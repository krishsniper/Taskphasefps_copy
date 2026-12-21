using UnityEngine;

[RequireComponent(typeof(PlayerHealth), typeof(PlayerMovement), typeof(PlayerShooting))]
public class PlayerConsumables : MonoBehaviour
{
    [SerializeField] private GameObject healthPrefab;
    [SerializeField] private GameObject speedPrefab;
    [SerializeField] private GameObject fireRatePrefab;
    [SerializeField] private GameObject ammoPrefab;
    [SerializeField] private Material pickupMaterial;
    [SerializeField] private float regularSpawnDelay = 8f;
    [SerializeField] private float regularLifetime = 25f;
    [SerializeField] private int healthThreshold = 70;
    [SerializeField] private int healAmount = 30;
    [SerializeField] private int bonusRounds = 10;
    [SerializeField] private float boostDuration = 10f;
    [SerializeField] private float speedMultiplier = 1.35f;
    [SerializeField] private float fireRateMultiplier = 1.5f;

    [SerializeField] private float PickupHeight = 0.6f;

    [SerializeField] private AudioClip pickupSFX;
    private const float CollectRadius = 0.9f;

    private enum Kind { Speed, FireRate, Ammo, Health }

    private PlayerHealth playerHealth;
    private PlayerMovement movement;
    private PlayerShooting shooting;
    private Transform playerCamera;
    private GameObject healthPickup;
    private GameObject regularPickup;
    private Kind regularKind;
    private bool healthSpawnedThisDip;
    private float nextHealthAttempt;
    private float nextRegularSpawn;
    private float regularExpires;

    [SerializeField] private float healthScale = 2f;
    [SerializeField] private float speedScale = 2f;
    [SerializeField] private float fireRateScale = 2f;
    [SerializeField] private float ammoScale = 0.5f;

    private void Awake()
    {
        playerHealth = GetComponent<PlayerHealth>();
        movement = GetComponent<PlayerMovement>();
        shooting = GetComponent<PlayerShooting>();
        Camera camera = GetComponentInChildren<Camera>();
        if (camera != null)
            playerCamera = camera.transform;

        nextRegularSpawn = Time.time + regularSpawnDelay;
    }
    private void Update()
    {
        if (playerHealth.health <= 0 || Time.timeScale == 0f)
            return;

        UpdateHealthPickup();
        UpdateRegularPickup();
    }

    private void UpdateHealthPickup()
    {
        if (playerHealth.health >= healthThreshold)
        {
            healthSpawnedThisDip = false;
            if (healthPickup != null)
            {
                Destroy(healthPickup);
                healthPickup = null;
            }
            return;
        }

        if (healthPickup != null)
        {
            if (CanCollect(healthPickup))
            {
                playerHealth.Heal(healAmount);
                AudioManager.instance?.PlaySFX(pickupSFX, 0.5f);
                Destroy(healthPickup);
                healthPickup = null;
            }
            return;
        }

        if (healthSpawnedThisDip || Time.time < nextHealthAttempt)
            return;

        nextHealthAttempt = Time.time + 0.25f;
        if (TryFindPosition(1.8f, 3.5f, regularPickup, out Vector3 position))
        {
            healthPickup = CreatePickup(Kind.Health, position, "HEALTH", new Color(0.15f, 1f, 0.42f));
            healthSpawnedThisDip = true;
        }
    }
    private void UpdateRegularPickup()
    {
        if (regularPickup != null)
        {
            bool expired = Time.time >= regularExpires;
            bool collected = !expired && CanCollect(regularPickup) && ApplyRegularBoost();

            if (collected)
            {
                AudioManager.instance?.PlaySFX(pickupSFX, 0.5f);
            }

            if (expired || collected)
            {
                Destroy(regularPickup);
                regularPickup = null;
                nextRegularSpawn = Time.time + regularSpawnDelay;
            }
            return;
        }

        if (Time.time < nextRegularSpawn)
            return;

        nextRegularSpawn = Time.time + 0.5f;
        if (!TryFindPosition(3f, 7f, healthPickup, out Vector3 position))
            return;

        regularKind = (Kind)Random.Range(0, 3);
        regularPickup = regularKind switch
        {
            Kind.Speed => CreatePickup(regularKind, position, "SPEED", new Color(0.12f, 0.76f, 1f)),
            Kind.FireRate => CreatePickup(regularKind, position, "FIRE RATE", new Color(1f, 0.34f, 0.14f)),
            _ => CreatePickup(regularKind, position, "AMMO", new Color(1f, 0.82f, 0.15f))
        };
        regularExpires = Time.time + regularLifetime;
    }
    private bool ApplyRegularBoost()
    {
        switch (regularKind)
        {
            case Kind.Speed:
                movement.ApplySpeedBoost(speedMultiplier, boostDuration);
                return true;
            case Kind.FireRate:
                shooting.ApplyFireRateBoost(fireRateMultiplier, boostDuration);
                return true;
            case Kind.Ammo:
                return shooting.gun != null && shooting.gun.TryAddBonusAmmo(bonusRounds);
            default:
                return false;
        }
    }
    private bool CanCollect(GameObject pickup)
    {
        Vector3 reach = movement.groundCheck.position + Vector3.up * PickupHeight;
        Vector3 offset = pickup.transform.position - reach;
        return offset.sqrMagnitude <= CollectRadius * CollectRadius &&
               !Physics.Linecast(reach, pickup.transform.position, Physics.DefaultRaycastLayers,
                   QueryTriggerInteraction.Ignore);
    }
    private bool TryFindPosition(float minDistance, float maxDistance, GameObject other, out Vector3 position)
    {
        Vector3 feet = movement.groundCheck.position;
        int groundMask = movement.groundMask;
        position = default;
        if (!Physics.Raycast(feet + Vector3.up, Vector3.down, out RaycastHit ground, 2f, groundMask,
                QueryTriggerInteraction.Ignore))
            return false;

        for (int attempt = 0; attempt < 18; attempt++)
        {
            float angle = Random.Range(0f, 2f * Mathf.PI);
            Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            float distance = Random.Range(minDistance, maxDistance);
            Vector3 candidate = ground.point + direction * distance;
            if (!Physics.Raycast(candidate + Vector3.up * 0.8f, Vector3.down, out RaycastHit floor, 1.4f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                (groundMask & (1 << floor.collider.gameObject.layer)) == 0 || floor.normal.y < 0.8f)
                continue;

            Vector3 center = floor.point + Vector3.up * PickupHeight;
            if (other != null && (other.transform.position - center).sqrMagnitude < 2.25f)
                continue;

            // Check clearance along the route, beginning outside the player's capsule.
            Vector3 start = ground.point + direction * 0.85f + Vector3.up * 0.55f;
            Vector3 route = floor.point + Vector3.up * 0.55f - start;
            if (Physics.CheckSphere(center, 0.27f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                Physics.SphereCast(start, 0.3f, route.normalized, out _, route.magnitude,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                continue;

            position = center;
            return true;
        }
        return false;
    }

    private GameObject CreatePickup(Kind kind, Vector3 position, string labelText, Color color)
    {
        GameObject prefab = kind switch
        {
            Kind.Health => healthPrefab,
            Kind.Speed => speedPrefab,
            Kind.FireRate => fireRatePrefab,
            _ => ammoPrefab
        };
        var pickup = new GameObject(kind + " Consumable");
        pickup.transform.position = position;

        var label = new GameObject("Label").AddComponent<TextMesh>();
        label.transform.SetParent(pickup.transform, false);

        if (prefab != null)
        {
            // The prefab origin sits on the floor, while collection uses the pickup cent
            GameObject model = Instantiate(prefab, position,
             prefab.transform.rotation, pickup.transform);

            model.transform.localScale *= kind switch
            {
                Kind.Health => healthScale,
                Kind.Speed => speedScale,
                Kind.FireRate => fireRateScale,
                _ => ammoScale
            };
            foreach (Collider collider in model.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;
            foreach (Rigidbody body in model.GetComponentsInChildren<Rigidbody>(true))
                body.isKinematic = true;

            float labelHeight = position.y + 0.38f;
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
                labelHeight = Mathf.Max(labelHeight, renderer.bounds.max.y + 0.15f);
            label.transform.localPosition = Vector3.up * (labelHeight - position.y);
        }
        else
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.SetParent(pickup.transform, false);
            cube.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            cube.transform.localScale = Vector3.one * 0.42f;
            cube.GetComponent<Collider>().enabled = false;

            if (pickupMaterial != null)
            {
                Renderer renderer = cube.GetComponent<Renderer>();
                renderer.sharedMaterial = pickupMaterial;
                var properties = new MaterialPropertyBlock();
                properties.SetColor("_BaseColor", color);
                properties.SetColor("_EmissionColor", color * 0.4f);
                renderer.SetPropertyBlock(properties);
            }

            label.transform.localPosition = Vector3.up * 0.38f;
        }
        label.text = labelText;
        label.anchor = TextAnchor.MiddleCenter;
        label.fontSize = 48;
        label.characterSize = 0.036f;
        label.color = Color.white;
        return pickup;
    }
    private void LateUpdate()
    {
        if (playerCamera == null)
            return;

        if (healthPickup != null)
            healthPickup.transform.GetChild(0).rotation = playerCamera.rotation;
        if (regularPickup != null)
            regularPickup.transform.GetChild(0).rotation = playerCamera.rotation;
    }

    private void OnDestroy()
    {
        if (healthPickup != null)
            Destroy(healthPickup);
        if (regularPickup != null)
            Destroy(regularPickup);
    }
}
