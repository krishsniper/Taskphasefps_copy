
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 100;
    public int health;

    public AudioClip hitSFX;

    private void Start()
    {
        health = maxHealth;
        UpdateHealthUI();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Damage"))
        {
            TakeDamage(10);
        }
    }

    public void TakeDamage(int amount)
    {
        if (health <= 0) return;

        PlayerLook.instance.AddShake(0.1f, 0.25f);

        health = Mathf.Max(0, health - amount);

        AudioManager.instance.playSFX(hitSFX);
        if (UIManager.instance != null)
        {
            UIManager.instance.InstantiateHitUI();
        }

        UpdateHealthUI();

        if (health <= 0)
        {
            Die();
        }
    }

    private void UpdateHealthUI()
    {
        if (UIManager.instance != null)
        {
            UIManager.instance.SetHealthValue(health, maxHealth);
        }
    }

    public void Heal(int amount)
    {
        if (health <= 0 || amount <= 0)
            return;

        health = Mathf.Min(100, health + amount);
        UIManager.instance.SetHealthValue(health,maxHealth);
    }

    public void Die()
    {
        Time.timeScale = 0f;

        Debug.Log("Player has died!");

        UIManager.instance.EnableDeathUI();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
