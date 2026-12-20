using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(WaveManager))]
public class WaveScreen : MonoBehaviour
{
    public Gun startingGun;
    private WaveManager manager;
    private PlayerHealth player;
    private PlayerShooting shooter;
    private enum ScreenState { Menu, Playing, Paused, Victory, Defeat }
    private ScreenState state;
    private string objective;

    private void Start()
    {
        manager = GetComponent<WaveManager>();
        player = FindAnyObjectByType<PlayerHealth>();
        shooter = FindAnyObjectByType<PlayerShooting>();
        manager.waveStarted.AddListener(() =>
            objective = manager.WaveNumber == 1 ? "Clear the arena" : "Check both rooms");
        manager.waveCompleted.AddListener(() => objective = "Wave clear");
        manager.gameCompleted.AddListener(() => Show(ScreenState.Victory));

        if (startingGun && shooter && !shooter.gun)
        {
            shooter.gun = Instantiate(startingGun, shooter.gunHolder);
            shooter.gun.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }
        Show(ScreenState.Menu);
    }

    private void Show(ScreenState next)
    {
        state = next;
        bool playing = state == ScreenState.Playing;
        Time.timeScale = playing ? 1f : 0f;
        Cursor.lockState = playing ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !playing;
        if (shooter)
        {
            shooter.isHoldingShoot = false;
            shooter.enabled = playing;
        }
    }

    private void Update()
    {
        if (state == ScreenState.Playing && player && player.health <= 0)
        {
            Show(ScreenState.Defeat);
            manager.StopAllCoroutines();
        }
        if (Input.GetKeyDown(KeyCode.Escape))
            TogglePause();
        if (Input.GetKeyDown(KeyCode.Return) && state != ScreenState.Playing)
            ContinueGame();
    }

    public void TogglePause()
    {
        if (state == ScreenState.Playing) Show(ScreenState.Paused);
        else if (state == ScreenState.Paused) Show(ScreenState.Playing);
    }

    public void ContinueGame()
    {
        if (state == ScreenState.Menu || state == ScreenState.Paused)
        {
            Show(ScreenState.Playing);
            manager.Begin();
            return;
        }
        Time.timeScale = 1f;
        Scene scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
        if (scene.buildIndex < 0)
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                scene.path, new LoadSceneParameters(LoadSceneMode.Single));
            return;
        }
#endif
        SceneManager.LoadScene(scene.buildIndex);
    }

    private void OnGUI()
    {
        if (!manager) return;
        float centre = Screen.width / 2f;
        var title = new GUIStyle(GUI.skin.label) {
            alignment = TextAnchor.MiddleCenter, fontSize = 22, fontStyle = FontStyle.Bold
        };
        title.normal.textColor = Color.white;
        if (state == ScreenState.Playing)
        {
            string clear = manager.WaveNumber == 1 ? "Supply bay unlocked" : "Wave clear";
            string message = manager.BreakLeft > 0
                ? $"{clear}   /   Next wave in {manager.BreakLeft}s"
                : $"Wave {manager.WaveNumber}/{manager.waves.Length}   /   {objective}   /   {manager.Remaining} left";
            GUI.Box(new Rect(centre - 235, 15, 470, 46), "");
            GUI.Label(new Rect(centre - 235, 15, 470, 46), manager.Error ?? message, title);
            return;
        }
        if (state == ScreenState.Defeat)
        {
            // The existing player system displays the death screen.
            GUI.Label(new Rect(centre - 200, Screen.height - 65, 400, 45), "Enter to retry", title);
            return;
        }
        float top = Screen.height / 2f - 95;
        GUI.Box(new Rect(centre - 220, top, 440, 190), "");
        string heading = state == ScreenState.Menu ? "CONTAINMENT" :
            state == ScreenState.Paused ? "PAUSED" : "AREA SECURED";
        GUI.Label(new Rect(centre - 210, top + 15, 420, 40), heading, title);
        var info = new GUIStyle(title) { fontSize = 15, fontStyle = FontStyle.Normal };
        string hint = state == ScreenState.Victory ? "All waves cleared" :
            $"Survive {manager.waves.Length} waves   /   R reloads   /   Esc pauses";
        GUI.Label(new Rect(centre - 210, top + 57, 420, 30), hint, info);
        string action = state == ScreenState.Menu ? "Start" :
            state == ScreenState.Paused ? "Resume" : "Play again";
        if (GUI.Button(new Rect(centre - 100, top + 110, 200, 44), action + "   [Enter]"))
            ContinueGame();
    }
}
