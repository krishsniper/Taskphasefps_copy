using System.Collections;
using UnityEngine;

public class Gun : MonoBehaviour
{
    public float reloadTime = 1f;
    public float recoilDistance = 0.1f;
    public float fireRate = 0.05f;
    public int magazineSize = 20;

    public GameObject bullet;
    public Transform bulletSpawnPoint;
    public GameObject muzzleFlash;
    public GameObject droppedGun;

    private int currentAmmo;
    private bool isReloading = false;
    private float nextTimeToFire = 0f;

    private Quaternion initialRotation;
    private Vector3 initialPosition;
    private Vector3 reloadRotationOffset = new Vector3(66, 50, 50);

    public AudioClip shootingSFX;


    void Start()
    {
        currentAmmo = magazineSize;
        initialPosition = transform.localPosition;
        initialRotation = transform.localRotation;
        UIManager.instance.ammoText.text = currentAmmo.ToString() + "/" + magazineSize.ToString();



    }

    void Update()
    {
        
    }
    public void ShowAmmo()
    {
        UIManager.instance.ammoText.text = currentAmmo.ToString() + "/" + magazineSize.ToString();
    }
    public bool TryAddBonusAmmo(int amount)
    {
        if (isReloading || amount <= 0 || currentAmmo >= magazineSize + amount)
            return false;

        currentAmmo = Mathf.Min(currentAmmo + amount, magazineSize + amount);
        ShowAmmo();
        return true;
    }

    public void Shoot(float shotsPerSecondMultiplier = 1f)
    {
        if (isReloading) return;
        if(Time.time<nextTimeToFire) return;

        if(currentAmmo <= 0)
        {
            StartCoroutine(Reload());
            return;
        }
        nextTimeToFire = Time.time + fireRate / shotsPerSecondMultiplier;
        currentAmmo--;
        UIManager.instance.ammoText.text = currentAmmo.ToString() + "/" + magazineSize.ToString();

        Quaternion adjustRotation = bulletSpawnPoint.rotation* Quaternion.Euler(-6f,-3f,0);
        Instantiate(bullet,bulletSpawnPoint.position, adjustRotation);
        Instantiate(muzzleFlash, bulletSpawnPoint.position, bulletSpawnPoint.rotation);
        AudioManager.instance.playSFX(shootingSFX,0.25f);
        StopCoroutine(nameof(Recoil));
        StartCoroutine(nameof(Recoil));

    }
    IEnumerator Reload()
    {
        isReloading = true;
        yield return new WaitForSeconds(reloadTime);
        Quaternion targetRotation = Quaternion.Euler(initialRotation.eulerAngles + reloadRotationOffset);
        float halfReloadTime = reloadTime / 2f;
        float t = 0f;
        while(t < halfReloadTime)
        {
            t += Time.deltaTime;
            float normalizedTime = Mathf.Clamp01(t / halfReloadTime);
            transform.localRotation = Quaternion.Slerp(initialRotation, targetRotation, normalizedTime);
            yield return null;
        }

        t = 0f;

        while (t < halfReloadTime)
        {
            t += Time.deltaTime;
            float normalizedTime = Mathf.Clamp01(t / halfReloadTime);
            transform.localRotation = Quaternion.Slerp(targetRotation, initialRotation, normalizedTime);
            yield return null;
        }
        currentAmmo = magazineSize;
        UIManager.instance.ammoText.text = currentAmmo.ToString() + "/" + magazineSize.ToString();
        isReloading = false;
    }

    public void TryReload()
    {
        if (isReloading) return;
        if (Time.time < nextTimeToFire) return;
        StartCoroutine(Reload());
    }

    public IEnumerator Recoil()
    {
        Vector3 recoilTarget = initialPosition + new Vector3(recoilDistance, 0, 0);
        float t = 0f;
        while(t < fireRate)
        {
            t += Time.deltaTime;
            float normalizedTime = Mathf.Clamp01(t / fireRate);
            transform.localPosition = Vector3.Lerp(initialPosition, recoilTarget, normalizedTime);
            yield return null;
        }

        t = 0f;
        while (t < fireRate)
        {
            t += Time.deltaTime;
            float normalizedTime = Mathf.Clamp01(t / fireRate);
            transform.localPosition = Vector3.Lerp(recoilTarget, initialPosition, normalizedTime);
            yield return null;
        }
        transform.localPosition = initialPosition;

    }
    public void Drop()
    {
        UIManager.instance.ammoText.text = "";
        GameObject dropped = Instantiate(droppedGun, transform.position, transform.rotation);
        if (dropped.TryGetComponent(out Rigidbody rb))
            rb.AddForce(Vector3.up * 1.5f, ForceMode.Impulse);
        Destroy(gameObject);
    }
}
