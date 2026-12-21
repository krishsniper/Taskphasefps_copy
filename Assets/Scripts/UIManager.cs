using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public static UIManager instance;
    public GameObject hitUI;
    public GameObject deathUI;
    public TextMeshProUGUI ammoText;
    public Image healthBar;
    public Gradient healthGradient;

    bool restarting;

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        Time.timeScale = 1f;
        if (deathUI) deathUI.SetActive(false);
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public void InstantiateHitUI()
    {
        if (hitUI && !restarting) Instantiate(hitUI, transform);
    }

    public void EnableDeathUI()
    {
        if (restarting) return;
        if (!deathUI)
        {
            Debug.LogError("Assign DeathUI on the HUD Canvas.", this);
            return;
        }

        // Main already has an EventSystem. BossFight only carries over the Canvas.
        // This fallback belongs to the active scene and unloads with that scene.
        if (!EventSystem.current)
            new GameObject("Death Menu EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        var player = PlayerPersistence.Instance;
        if (player && player.TryGetComponent(out PlayerShooting shooter) && shooter.enabled)
        {
            shooter.isHoldingShoot = false;
            shooter.enabled = false;
        }

        deathUI.SetActive(true);
        deathUI.transform.SetAsLastSibling();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        var button = deathUI.GetComponentInChildren<Button>();
        if (button && EventSystem.current)
            EventSystem.current.SetSelectedGameObject(button.gameObject);
    }


    public void RestartGame()
    {
        if (restarting) return;
        if (!Application.CanStreamedLevelBeLoaded(0))
        {
            Debug.LogError("Enable Main as scene 0 in your Build Profile.", this);
            return;
        }

        restarting = true;
        StartCoroutine(RestartLevel());
    }

    IEnumerator RestartLevel()
    {
        Time.timeScale = 0f;
        var player = PlayerPersistence.Instance;
        if (player)
        {
            
            Destroy(player.gameObject);
            yield return null;
        }

        yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Single);

        player = PlayerPersistence.Instance;
        if (player)
        {
            if (player.TryGetComponent(out PlayerHealth hp))
            {
                hp.health = hp.maxHealth;
                SetHealthValue(hp.health, hp.maxHealth);
            }
            if (player.TryGetComponent(out Rigidbody body) && !body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            if (player.TryGetComponent(out PlayerShooting shooter))
            {
                shooter.isHoldingShoot = false;
                if (shooter.gun) shooter.gun.ShowAmmo();
                else if (ammoText) ammoText.text = "";
            }
        }
        else Debug.LogWarning("No persistent player found. Check PlayerPersistence on the Main player.", this);

        if (deathUI) deathUI.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Time.timeScale = 1f;
        restarting = false;
    }

    public void SetHealthValue(int health, int maxHealth)
    {
        if (!healthBar) return;
        float ratio = maxHealth > 0 ? Mathf.Clamp01((float)health / maxHealth) : 0f;
        healthBar.fillAmount = ratio;
        if (healthGradient != null) healthBar.color = healthGradient.Evaluate(ratio);
    }
}
