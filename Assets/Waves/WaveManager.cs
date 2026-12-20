using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

public class WaveManager : MonoBehaviour
{
    public WaveConfig[] waves;
    public Transform[] spawnPoints;
    public UnityEvent waveStarted = new UnityEvent();
    public UnityEvent waveCompleted = new UnityEvent();
    public UnityEvent gameCompleted = new UnityEvent();

    public int WaveNumber { get; private set; }
    public int Remaining { get; private set; }
    public int BreakLeft { get; private set; }
    public string Error { get; private set; }

    private PlayerHealth player;
    private bool started;

    public void Begin()
    {
        if (started) return;
        started = true;
        player = FindAnyObjectByType<PlayerHealth>();
        if (!player || waves.Length == 0 || spawnPoints.Length == 0)
        {
            Error = "Check the player, waves and spawn points.";
            return;
        }
        StartCoroutine(RunWaves());
    }

    private IEnumerator RunWaves()
    {
        foreach (WaveConfig wave in waves)
        {
            if (!wave || wave.enemies == null || wave.enemies.Length == 0)
            {
                Error = "Each wave needs at least one zombie.";
                yield break;
            }

            WaveNumber++;
            // Count the entire wave up front, including enemies yet to spawn.
            Remaining = wave.enemies.Length;
            waveStarted.Invoke();

            for (int i = 0; i < wave.enemies.Length; i++)
            {
                if (i > 0) yield return new WaitForSeconds(wave.spawnInterval);
                if (player.health <= 0) yield break;
                if (!wave.enemies[i] || !FindSpawn(i, out Vector3 position))
                {
                    Error = "Check the zombie prefabs and walkable spawn points.";
                    yield break;
                }
                Health zombie = Instantiate(wave.enemies[i], position, Quaternion.identity);
                // A player in the far wing must still be in range of this wave.
                if (zombie.TryGetComponent(out ZombieAI ai))
                    ai.detectionRange = Mathf.Max(ai.detectionRange, 80f);
                zombie.onDeath.AddListener(CountDeath);
            }

            yield return new WaitUntil(() => Remaining == 0 || player.health <= 0);
            if (player.health <= 0) yield break;
            waveCompleted.Invoke();

            if (WaveNumber < waves.Length)
            {
                for (BreakLeft = wave.breakSeconds; BreakLeft > 0; BreakLeft--)
                    yield return new WaitForSeconds(1);
            }
        }

        gameCompleted.Invoke();
    }

    private void CountDeath()
    {
        Remaining--;
    }

    private bool FindSpawn(int index, out Vector3 position)
    {
        // Prefer the next marker, skipping blocked locations and the player's feet.
        position = Vector3.zero;
        for (int n = 0; n < spawnPoints.Length; n++)
        {
            Transform point = spawnPoints[(index + n) % spawnPoints.Length];
            if (!point) continue;
            if (!NavMesh.SamplePosition(point.position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                continue;
            if (Vector3.Distance(hit.position, player.transform.position) < 4f) continue;
            position = hit.position;
            return true;
        }
        return false;
    }
}
