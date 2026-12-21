using UnityEngine;

public class PlayerShooting : MonoBehaviour
{
    [SerializeField] public Gun gun;
    public bool isHoldingShoot = false;
    public Transform gunHolder;
    private float fireRateBoostUntil;
    private float fireRateBoostMultiplier = 1f;

    void OnShoot()
    {
        isHoldingShoot = true;
    }
    public void ApplyFireRateBoost(float multiplier, float duration)
    {
        fireRateBoostMultiplier = multiplier;
        fireRateBoostUntil = Time.time + duration;
    }
    public void OnShootRelease()
    {
        isHoldingShoot = false;
    }

    void OnReload()
    {
        if(gun!= null)
        {
            gun.TryReload();
        }
    }
    void Start()
    {
        
    }
    void Update()
    {
        if(isHoldingShoot && gun != null)
        {
            float multiplier = Time.time < fireRateBoostUntil ? fireRateBoostMultiplier: 1f;
            gun.Shoot(multiplier);
        }
    }
    public void OnDrop()
    {
        if (gun != null)
        {
            gun.Drop();
            gun = null;
        }
    }
}
