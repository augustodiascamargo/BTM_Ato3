using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Esconderijo reutilizável: E entra e E sai; a visão dos NPCs ignora o jogador escondido.</summary>
public sealed class Act2HidingSpot : MonoBehaviour
{
    public static bool IsHidden { get; private set; }

    [SerializeField] private Vector3 hiddenPosition;
    [SerializeField] private Vector3 exitPosition;
    [SerializeField] private string enterPrompt = "ESCONDER-SE";

    private static Act2HidingSpot activeSpot;
    private Transform player;
    private CharacterController characterController;
    private PlayerController playerController;
    private PlayerInteraction playerInteraction;
    private PlayerPickup playerPickup;
    private bool characterControllerWasEnabled;
    private bool playerControllerWasEnabled;
    private bool playerInteractionWasEnabled;
    private bool playerPickupWasEnabled;
    private Renderer[] playerRenderers;
    private bool[] rendererStates;
    private Vector3 standingPosition;
    private Quaternion standingRotation;
    private float canExitAt;

    public string Prompt => activeSpot == this ? "SAIR DO ESCONDERIJO" : enterPrompt;

    public void Configure(Vector3 hideAt, Vector3 exitAt, string prompt = "ESCONDER-SE")
    {
        hiddenPosition = hideAt;
        exitPosition = exitAt;
        enterPrompt = prompt;
    }

    public void Interact()
    {
        if (activeSpot == this)
        {
            Exit();
            return;
        }
        if (IsHidden) return;

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject == null) return;

        player = playerObject.transform;
        characterController = playerObject.GetComponent<CharacterController>();
        playerController = playerObject.GetComponent<PlayerController>();
        playerInteraction = playerObject.GetComponent<PlayerInteraction>();
        playerPickup = playerObject.GetComponent<PlayerPickup>();

        standingPosition = player.position;
        standingRotation = player.rotation;
        if (playerPickup != null && playerPickup.enabled && playerPickup.IsHoldingObject)
        {
            PickupToastUI.Show("Mãos ocupadas", "Solte o objeto antes de se esconder.");
            return;
        }

        characterControllerWasEnabled = characterController != null && characterController.enabled;
        playerControllerWasEnabled = playerController != null && playerController.enabled;
        playerInteractionWasEnabled = playerInteraction != null && playerInteraction.enabled;
        playerPickupWasEnabled = playerPickup != null && playerPickup.enabled;

        playerRenderers = player.GetComponentsInChildren<Renderer>(true);
        rendererStates = new bool[playerRenderers.Length];
        for (int i = 0; i < playerRenderers.Length; i++)
        {
            rendererStates[i] = playerRenderers[i] != null && playerRenderers[i].enabled;
            if (playerRenderers[i] != null) playerRenderers[i].enabled = false;
        }

        if (characterController != null) characterController.enabled = false;
        Vector3 target = hiddenPosition;
        target.y = standingPosition.y;
        player.SetPositionAndRotation(target, transform.rotation);
        if (playerController != null) playerController.enabled = false;
        if (playerInteraction != null) playerInteraction.enabled = false;
        if (playerPickup != null) playerPickup.enabled = false;
        IsHidden = true;
        activeSpot = this;
        canExitAt = Time.unscaledTime + 0.45f;
        PickupToastUI.Show("Escondido", "Pressione E para sair do esconderijo.");
    }

    private void Update()
    {
        if (activeSpot != this || Time.unscaledTime < canExitAt || PickupToastUI.IsOpen)
            return;
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            Exit();
    }

    private void Exit()
    {
        if (player == null) return;
        if (characterController != null) characterController.enabled = false;
        Vector3 target = exitPosition;
        target.y = standingPosition.y;
        player.SetPositionAndRotation(target, standingRotation);
        Physics.SyncTransforms();

        if (playerRenderers != null)
            for (int i = 0; i < playerRenderers.Length; i++)
                if (playerRenderers[i] != null) playerRenderers[i].enabled = rendererStates[i];

        if (characterController != null) characterController.enabled = characterControllerWasEnabled;
        if (playerController != null) playerController.enabled = playerControllerWasEnabled;
        if (playerInteraction != null) playerInteraction.enabled = playerInteractionWasEnabled;
        if (playerPickup != null) playerPickup.enabled = playerPickupWasEnabled;
        IsHidden = false;
        activeSpot = null;
        player = null;
        playerRenderers = null;
        rendererStates = null;
    }

    private void OnDestroy()
    {
        if (activeSpot == this) Exit();
    }
}
