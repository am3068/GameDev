using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class PlayerInteractor : MonoBehaviour
{
    [SerializeField] private Transform survivorBook;
    [SerializeField] private TMP_Text crosshair;
    private const float InteractionRange = 3f;
    private const float BookMarkerRange = 6f;
    private const float PortalMarkerRange = 12f;
    private const float CrystalMarkerRange = 12f;

    public event Action<IInteractable, string, bool> TargetChanged;
    public event Action<IInteractable> Interacted;
    public event Action<bool> ReadingChanged;
    public InventorySystem Inventory { get; private set; }
    public bool IsReadingBook => book && book.IsOpen;
    public bool HandledInteractionThisFrame => interactionFrame == Time.frameCount || IsReadingBook;

    private readonly InteractionDisplay interactionDisplay = new InteractionDisplay();
    private PlayerController player;
    private Camera interactionCamera;
    private PortalInteraction[] portals;
    private SurvivorBookInteraction book;
    private Renderer bookRenderer;
    private IInteractable target;
    private string prompt;
    private bool canInteract;
    private int interactionFrame = -1;

    private bool CanFocus => player && player.isActiveAndEnabled && interactionCamera &&
        !IsReadingBook && !CraftingMenu.IsOpen && Time.timeScale > 0f && Cursor.lockState == CursorLockMode.Locked;

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        Inventory = GetComponent<InventorySystem>();
        TargetChanged += interactionDisplay.SetTarget;
        if (survivorBook)
        {
            bookRenderer = survivorBook.GetComponentInChildren<Renderer>();
            if (!survivorBook.TryGetComponent(out book))
                book = survivorBook.gameObject.AddComponent<SurvivorBookInteraction>();
            book.ReadingChanged += OnReadingChanged;
        }
    }

    private void Start()
    {
        interactionCamera = player && player.cameraTransform
            ? player.cameraTransform.GetComponentInChildren<Camera>() : GetComponentInChildren<Camera>();
        portals = FindObjectsByType<PortalInteraction>(FindObjectsSortMode.None);
    }

    private void OnReadingChanged(bool reading)
    {
        SetTarget(null);
        ReadingChanged?.Invoke(reading);
    }

    private void LateUpdate()
    {
        RefreshTarget();
        if (crosshair)
        {
            crosshair.enabled = CanFocus;
            crosshair.color = interactionDisplay.CanInteract ? Color.green : Color.white;
        }
    }

    // PlayerInput sends the UseItem action to this component on the player.
    public void OnUseItem(InputValue value)
    {
        if (!value.isPressed || !isActiveAndEnabled) return;
        if (IsReadingBook)
        {
            interactionFrame = Time.frameCount;
            CancelInteraction();
            return;
        }
        RefreshTarget();
        if (target == null) return;
        interactionFrame = Time.frameCount;
        var current = target;
        if (canInteract && current.Interact(this))
            Interacted?.Invoke(current);
        RefreshTarget();
    }

    private void RefreshTarget()
    {
        if (!CanFocus)
        {
            SetTarget(null);
            return;
        }
        var ray = interactionCamera.ViewportPointToRay(new Vector3(.5f, .5f, 0f));
        var hits = Physics.RaycastAll(ray, InteractionRange, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var hit in hits)
        {
            var col = hit.collider;
            if (!col || col.transform.IsChildOf(transform)) continue;
            var candidate = col.GetComponentInParent<IInteractable>();
            // Existing tagged pickups, including procedural drops, share one adapter.
            if (candidate == null && Inventory && InventorySystem.GetPickupName(col) != null)
                candidate = col.gameObject.AddComponent<PickupInteraction>();
            if (candidate is Behaviour behaviour && !behaviour.isActiveAndEnabled)
                candidate = null;
            if (candidate != null || !col.isTrigger)
            {
                SetTarget(candidate);
                return;
            }
        }
        SetTarget(null);
    }

    private void SetTarget(IInteractable next)
    {
        string text = null;
        bool available = next != null && next.CanInteract(this, out text);
        if (next == target && text == prompt && available == canInteract) return;
        target = next;
        prompt = text;
        canInteract = available;
        TargetChanged?.Invoke(target, prompt, canInteract);
    }

    public void CancelInteraction()
    {
        if (book) book.Close();
        SetTarget(null);
        if (crosshair) crosshair.enabled = false;
    }

    private void OnDisable() => CancelInteraction();

    private void OnGUI()
    {
        if (IsReadingBook)
        {
            interactionDisplay.Draw(true, null);
            return;
        }

        if (!CanFocus)
            return;

        if (interactionCamera && Event.current.type == EventType.Repaint)
        {
            if (bookRenderer && bookRenderer.gameObject.activeInHierarchy)
            {
                Bounds bounds = bookRenderer.bounds;
                Vector3 position = new Vector3(bounds.center.x, bounds.max.y + .015f, bounds.center.z);
                if ((position - interactionCamera.transform.position).sqrMagnitude <= BookMarkerRange * BookMarkerRange)
                    DrawInteractionMarker(position, survivorBook);
            }

            if (portals != null)
            {
                foreach (var portal in portals)
                {
                    if (portal && !portal.IsActivated &&
                        portal.GetApproachDistanceSquared(transform.position) < PortalMarkerRange * PortalMarkerRange)
                        DrawInteractionMarker(portal.InteractionMarkerPosition, portal.transform);
                }
            }

            var crystalMarkers = CrystalPickupMarker.Active;
            for (int i = 0; i < crystalMarkers.Count; i++)
            {
                var marker = crystalMarkers[i];
                Vector3 position = marker.Position;
                if ((position - interactionCamera.transform.position).sqrMagnitude <= CrystalMarkerRange * CrystalMarkerRange)
                    DrawInteractionMarker(position, marker.transform);
            }
        }

        interactionDisplay.Draw(false, interactionDisplay.Prompt);
    }

    private void DrawInteractionMarker(Vector3 position, Transform target)
    {
        Vector3 viewport = interactionCamera.WorldToViewportPoint(position);
        if (viewport.z < interactionCamera.nearClipPlane || viewport.x <= 0f || viewport.x >= 1f ||
            viewport.y <= 0f || viewport.y >= 1f)
            return;

        if (Physics.Linecast(interactionCamera.transform.position, position, out RaycastHit hit,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(target))
            return;

        Vector3 screen = interactionCamera.ViewportToScreenPoint(viewport);
        interactionDisplay.DrawMarker(new Vector2(screen.x, Screen.height - screen.y));
    }

    private void OnDestroy()
    {
        if (book) book.ReadingChanged -= OnReadingChanged;
        interactionDisplay.ReleaseMarker();
    }
}
