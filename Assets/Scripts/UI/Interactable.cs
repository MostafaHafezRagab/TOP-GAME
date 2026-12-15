using UnityEngine;
using UnityEngine.Events;

// anything the player can click / tap / press E on
public interface IInteractable
{
    void Interact(PlayerMovement player);
}

// put this on any object with a collider (statue, tablet, tree...)
// and choose in the Inspector what should happen in "On Interact"
public class Interactable : MonoBehaviour, IInteractable
{
    [Header("Settings")]
    [Tooltip("off = the object ignores the player (turn it off when the puzzle is done, for example)")]
    public bool canInteract = true;

    [Tooltip("on = it only works the first time")]
    public bool onlyOnce = false;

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
}