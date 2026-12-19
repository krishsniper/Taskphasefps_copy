using UnityEngine;
using UnityEngine.InputSystem;
public class Pickup : MonoBehaviour
{
    public Material highlightGun;
    private Material[] originalMaterials;
    private MeshRenderer[] meshRenderers;

    public GameObject weaponPrefab;
    public float pickupRange = 3f;
    public bool isLookedAt = false;
    private Camera playerCam;
    private PlayerShooting Player;
    void Start()
    {
        meshRenderers = GetComponentsInChildren<MeshRenderer>();
        originalMaterials = new Material[meshRenderers.Length];
        for(int i = 0; i < meshRenderers.Length; i++)
        {
            originalMaterials[i] = meshRenderers[i].material;
        }
        Player = FindAnyObjectByType<PlayerShooting>();
        playerCam = Player.GetComponentInChildren<Camera>();
    }

    void Update()
    {
        Ray ray = new Ray(playerCam.transform.position, playerCam.transform.forward);

        bool lookingAtThis = false;
        if (Physics.Raycast(ray, out RaycastHit hit, pickupRange, ~0, QueryTriggerInteraction.Ignore))
        {
            lookingAtThis = hit.collider.GetComponentInParent<Pickup>() == this;
        }

        if (lookingAtThis != isLookedAt)   
        {
            SetLookedAt(lookingAtThis);
        }
    }

    void SetLookedAt(bool lookedAt)
    {
        isLookedAt = lookedAt;
        if (lookedAt)
        {
            foreach (MeshRenderer meshRenderer in meshRenderers)
            {
                meshRenderer.material = highlightGun;
            }
        }
        else
        {
            for(int i = 0; i < meshRenderers.Length; i++)
            {
                meshRenderers[i].material = originalMaterials[i];
            }
            
        }
    }
    public void OnPickUp()
    {
        if (!isLookedAt)
        {
            return;
        }
        Player.OnDrop();
        GameObject newWeapon = Instantiate(weaponPrefab, Player.gunHolder);
        newWeapon.transform.localPosition = Vector3.zero;
        newWeapon.transform.localRotation = Quaternion.identity;

        Player.gun = newWeapon.GetComponent<Gun>();
        Destroy(gameObject);
    }
}
