using UnityEngine;

public class SupplyGate : MonoBehaviour
{
    public GameObject beams;
    public Light indicator;
    private Renderer[] strips;
    private MaterialPropertyBlock properties;

    private void Start()
    {
        WaveManager manager = GetComponentInParent<WaveManager>();
        if (manager.HasBossPortal)
            manager.gameCompleted.AddListener(Unlock);
        else
            manager.waveCompleted.AddListener(Unlock);
        strips = beams.GetComponentsInChildren<Renderer>();
        properties = new MaterialPropertyBlock();
    }

    private void Update()
    {
        // All beams share the same changing brightness, without editing the asset.
        float charge = 1.5f + Mathf.Sin(Time.time * 4f);
        properties.SetFloat("_Charge", charge);
        foreach (Renderer beam in strips)
            beam.SetPropertyBlock(properties);
    }

    private void Unlock()
    {
        WaveManager manager = GetComponentInParent<WaveManager>();
        manager.waveCompleted.RemoveListener(Unlock);
        manager.gameCompleted.RemoveListener(Unlock);
        beams.SetActive(false);
        indicator.color = Color.green;
        enabled = false;
    }
}
