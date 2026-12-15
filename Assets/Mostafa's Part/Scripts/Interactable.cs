using UnityEngine;
using UnityEngine.Events;

// anything the player can click / tap / press E on
public interface IInteractable
{
    void Interact(PlayerMovement player);
}

// put this on any object with a collider (statue, tablet, tree...)
// and choose in the Inspector what should happen
public class Interactable : MonoBehaviour, IInteractable
{
    [Header("Settings")]
    [Tooltip("off = the object ignores the player (turn it off when the puzzle is done, for example)")]
    public bool canInteract = true;

    [Tooltip("on = it only works the first time")]
    public bool onlyOnce = false;

    [Header("Open a panel (optional)")]
    [Tooltip("a UI panel that is opened by this object. the player stops moving while it is open")]
    public GameObject panelToOpen;

    [Header("What happens")]
    public UnityEvent onInteract;

    private bool alreadyUsed = false;

    public void Interact(PlayerMovement player)
    {
        if (!canInteract)
        {
            return;
        }

        if (onlyOnce && alreadyUsed)
        {
            return;
        }

        alreadyUsed = true;

        if (panelToOpen != null)
        {
            panelToOpen.SetActive(true);

            if (player != null)
            {
                player.WatchPanel(panelToOpen);
            }
        }

        if (onInteract != null)
        {
            onInteract.Invoke();
        }
    }

    // so other scripts and UnityEvents can switch it on and off
    public void SetCanInteract(bool value)
    {
        canInteract = value;
    }


    public void ClosePanel()
    {
        panelToOpen = GameObject.FindWithTag("Panel");
        if (panelToOpen != null)
        {
            panelToOpen.SetActive(false);
        }
    }
}
