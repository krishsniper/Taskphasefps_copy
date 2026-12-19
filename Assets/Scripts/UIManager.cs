using TMPro;
using UnityEngine;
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


    
    private void Awake()
    {
        Time.timeScale = 1f;
        instance = this;
    }
    public void InstantiateHitUI()
    {
        Instantiate(hitUI,transform);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);

    }
    public void EnableDeathUI()
    {
        deathUI.SetActive(true);
    }

    public void SetHealthValue(int health, int maxHealth)
    {
        float healthRatio = maxHealth > 0
            ? (float)health / maxHealth
            : 0f;

        healthBar.fillAmount = healthRatio;
        healthBar.color = healthGradient.Evaluate(healthRatio);
    }
}
