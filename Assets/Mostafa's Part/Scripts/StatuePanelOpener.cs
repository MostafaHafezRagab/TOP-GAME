using UnityEngine;

// goes on each statue (needs a normal collider). interacting with the statue opens its own panel
public class StatuePanelOpener : MonoBehaviour, IInteractable
{
    [Header("Panel of this statue")]
    [SerializeField] private GameObject panel;

    [Tooltip("hide the panel when the game starts")]
    [SerializeField] private bool startClosed = true;

    public GameObject Panel => panel;
    public System.Func<bool> CanOpen { get; set; }

    void Start()
    {
        if (panel != null && startClosed)
        {
            panel.SetActive(false);
        }
    }

    public void Interact(PlayerMovement player)
    {
        if (panel == null)
        {
            Debug.LogWarning("StatuePanelOpener: no panel assigned on " + name, this);
            return;
        }

        if (CanOpen != null && !CanOpen()) return;
        panel.SetActive(true);

        // the player stops moving and gets the mouse back while the panel is open
        if (player != null)
        {
            player.WatchPanel(panel);
        }
    }

    // for the Close button and for the symbol buttons, if the panel should close after choosing
    public void ClosePanel()
    {
        if (panel != null)
        {
            panel.SetActive(false);
        }
    }
}
