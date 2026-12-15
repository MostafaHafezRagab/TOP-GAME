using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public sealed class QuicksandGameOver : MonoBehaviour
{
    private PlayerQuicksand sand;
    private bool showing;
    private bool restarting;
    private float previousTimeScale;
    private CursorLockMode previousLock;
    private bool previousVisibility;

    // Existing level players use TempPlayerController instead of the movement prefab.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= ConnectPlayers;
        SceneManager.sceneLoaded += ConnectPlayers;
    }

    private static void ConnectPlayers(Scene scene, LoadSceneMode mode)
    {
        foreach (var root in scene.GetRootGameObjects())
            foreach (var player in root.GetComponentsInChildren<PlayerQuicksand>(true))
                if (!player.TryGetComponent<QuicksandGameOver>(out _))
                    player.gameObject.AddComponent<QuicksandGameOver>();
    }

    private void Awake()
    {
        sand = GetComponent<PlayerQuicksand>();
        sand.onDeath ??= new UnityEngine.Events.UnityEvent();
        sand.onDeath.AddListener(Show);
    }

    private void OnDestroy()
    {
        if (sand) sand.onDeath.RemoveListener(Show);
        if (!showing || restarting) return;
        Time.timeScale = previousTimeScale;
        Cursor.lockState = previousLock;
        Cursor.visible = previousVisibility;
    }

    private GameObject screen;

    private void Start()
    {
        foreach (var root in gameObject.scene.GetRootGameObjects())
        {
            if (root.name != "GameOverCanvas" || !root.GetComponent<Canvas>()) continue;
            screen = root;
            screen.SetActive(false);
            break;
        }
    }

    public void DefeatedByGuard(bool mummy = false)
    {
        if (showing) return;
        Show();
        if (!screen) return;
        var message = screen.transform.Find("Panel/Message Text");
        if (message && message.TryGetComponent<Text>(out var text))
            text.text = mummy ? "A mummy defeated you." : "A skeleton warrior defeated you.";
    }

    public void FellInLava()
    {
        if (showing) return;
        Show();
        var message = screen.transform.Find("Panel/Message Text");
        if (message && message.TryGetComponent<Text>(out var text))
            text.text = "You fell into the lava.";
    }

    private void Show()
    {
        if (showing) return;
        // Other levels reuse the same editable prefab when no scene instance exists.
        if (!screen)
            screen = Instantiate(Resources.Load<GameObject>("GameOverCanvas"));
        var button = screen.transform.Find("Panel/Restart Button")?.GetComponent<Button>();
        var menu = screen.transform.Find("Panel/Main Menu Button")?.GetComponent<Button>();
        if (!button)
        {
            Debug.LogError("GameOverCanvas needs a Restart button.", screen);
            return;
        }
        showing = true;
        previousTimeScale = Time.timeScale;
        previousLock = Cursor.lockState;
        previousVisibility = Cursor.visible;
        Time.timeScale = 0;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (!EventSystem.current)
            new GameObject("Game Over Input", typeof(EventSystem), typeof(StandaloneInputModule));

        screen.SetActive(true);
        button.onClick.AddListener(Restart);
        if (menu) menu.onClick.AddListener(ReturnToMenu);
    }

    private void ReturnToMenu()
    {
        if (restarting) return;
        restarting = true;
        Time.timeScale = 1;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene("MainMenu");
    }

    private void Restart()
    {
        if (restarting) return;
        var scene = gameObject.scene;
        if (scene.buildIndex < 0)
        {
            Debug.LogError("Add " + scene.path + " to the Build Scene List to restart.");
            return;
        }
        restarting = true;
        Time.timeScale = 1;
        Cursor.lockState = previousLock;
        Cursor.visible = previousVisibility;
        SceneManager.LoadScene(scene.buildIndex);
    }
}
