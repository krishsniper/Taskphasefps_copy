using UnityEngine;

public class PlayerShooting : MonoBehaviour
{
    [SerializeField] public Gun gun;
    public bool isHoldingShoot = false;
    public Transform gunHolder;

    void OnShoot()
    {
        isHoldingShoot = true;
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
            gun.Shoot();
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
