using UnityEngine;

// Create an asset: right-click in Project window > Create > Zombie Defense > Weapon Data
// One asset per gun (AR, AK47, pistol...). Gun.cs reads its stats from here.
[CreateAssetMenu(fileName = "NewWeaponData", menuName = "Zombie Defense/Weapon Data")]
public class WeaponData : ScriptableObject
{
    public string weaponName = "AR";

    [Header("Firing")]
    public float fireRate = 0.15f;        // seconds between shots (same meaning as before)
    public int magazineSize = 30;
    public float reloadTime = 1f;
    public float recoilDistance = 0.1f;

    [Header("Prefabs")]
    public GameObject bulletPrefab;       // e.g. RifleBullet
    public GameObject muzzleFlashPrefab;  // e.g. WeaponFlash
}
