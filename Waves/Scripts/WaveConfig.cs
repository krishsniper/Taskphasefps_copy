using UnityEngine;

[CreateAssetMenu(menuName = "Waves/Wave configuration")]
public class WaveConfig : ScriptableObject
{
    // Each entry is one zombie. Repeat a prefab to spawn more of that type.
    public Health[] enemies;
    [Min(0.1f)] public float spawnInterval = 1.5f;
    [Min(0)] public int breakSeconds = 5;
}
