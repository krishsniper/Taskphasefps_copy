using System.Collections;
using UnityEngine;

public class ZombieHitFeedback : MonoBehaviour
{
    [SerializeField] private Color hitColor = Color.red;
    [SerializeField] private float flashDuration = 0.1f;

    private Renderer[] renderers;
    private Color[][] originalColors;

    private void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>();
        originalColors = new Color[renderers.Length][];

        for (int i = 0; i < renderers.Length; i++)
        {
            Material[] materials = renderers[i].materials;
            originalColors[i] = new Color[materials.Length];

            for (int j = 0; j < materials.Length; j++)
            {
                originalColors[i][j] = GetColor(materials[j]);
            }
        }
    }

    public void Flash(float damage)
    {
        StopAllCoroutines();
        StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        SetColor(hitColor);
        yield return new WaitForSeconds(flashDuration);
        RestoreColors();
    }

    private void SetColor(Color color)
    {
        foreach (Renderer zombieRenderer in renderers)
        {
            foreach (Material material in zombieRenderer.materials)
            {
                if (material.HasProperty("_BaseColor"))
                    material.SetColor("_BaseColor", color);
                else if (material.HasProperty("_Color"))
                    material.color = color;
            }
        }
    }

    private void RestoreColors()
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            Material[] materials = renderers[i].materials;

            for (int j = 0; j < materials.Length; j++)
            {
                if (materials[j].HasProperty("_BaseColor"))
                    materials[j].SetColor("_BaseColor", originalColors[i][j]);
                else if (materials[j].HasProperty("_Color"))
                    materials[j].color = originalColors[i][j];
            }
        }
    }

    private Color GetColor(Material material)
    {
        if (material.HasProperty("_BaseColor"))
            return material.GetColor("_BaseColor");

        if (material.HasProperty("_Color"))
            return material.color;

        return Color.white;
    }
}
