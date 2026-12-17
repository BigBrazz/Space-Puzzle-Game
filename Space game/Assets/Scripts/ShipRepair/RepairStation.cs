using TMPro;
using UnityEngine;

// A console in one of the ship's rooms. Bring it the matching spaceship part, solve its puzzle,
// and the part is installed next to it.
[RequireComponent(typeof(Interactable))]
public class RepairStation : MonoBehaviour
{
    private const float PartSpinSpeed = 25f;

    [SerializeField] private SpaceshipPartData part;
    [SerializeField] private PuzzleType puzzle;
    [SerializeField] private string roomName = "Room";

    [Header("Visuals")]
    [Tooltip("Where the part model appears once installed.")]
    [SerializeField] private Transform partMount;
    [Tooltip("Largest size of the installed part model, in metres.")]
    [SerializeField] private float partSize = 0.6f;
    [SerializeField] private Renderer screen;
    [SerializeField] private Material offlineMaterial;
    [SerializeField] private Material onlineMaterial;
    [SerializeField] private Light statusLight;
    [SerializeField] private TMP_Text label;

    private static readonly Color OfflineColour = new Color(1f, 0.3f, 0.25f);
    private static readonly Color OnlineColour = new Color(0.36f, 0.84f, 1f);

    private Interactable interactable;

    public SpaceshipPartData Part => part;
    public bool IsInstalled { get; private set; }

    private void Awake()
    {
        interactable = GetComponent<Interactable>();
        if (part != null)
            interactable.SetActionText("[{0}] Repair " + part.ItemName.ToLowerInvariant());
        RefreshVisuals();
    }

    private void Update()
    {
        if (IsInstalled && partMount != null)
            partMount.Rotate(0f, PartSpinSpeed * Time.deltaTime, 0f, Space.Self);
    }

    // Called by the Interactable's On Triggered event.
    public void Interact(GameObject player)
    {
        if (IsInstalled || part == null || GameUI.Instance == null)
            return;

        if (!PlayerHasPart())
        {
            AudioManager.Play(Sfx.Error);
            GameUI.Instance.ShowNotice("Find the " + part.ItemName + " first", roomName.ToUpperInvariant() + " OFFLINE");
            return;
        }

        string context = roomName.ToUpperInvariant() + "   |   " + part.ItemName.ToUpperInvariant();
        GameUI.Instance.OpenPuzzle(puzzle, context, Install);
    }

    public bool PlayerHasPart()
    {
        return part != null && PlayerInventory.Instance != null && PlayerInventory.Instance.HasItem(part);
    }

    private void Install()
    {
        if (IsInstalled)
            return;

        IsInstalled = true;
        interactable.enabled = false;

        AudioManager.Play(Sfx.PartInstall);
        SpawnPartModel();
        RefreshVisuals();

        if (ShipRepair.Instance != null)
            ShipRepair.Instance.NotifyInstalled(this);
    }

    private void SpawnPartModel()
    {
        if (part.Model == null || partMount == null)
            return;

        GameObject model = Instantiate(part.Model, partMount);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;

        foreach (Collider collider in model.GetComponentsInChildren<Collider>())
            Destroy(collider);

        // Scale the model to fit on the mount, whatever size it was made at, and sit it on top.
        if (!TryGetBounds(model, out Bounds bounds))
            return;

        float largest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        if (largest > 0f)
            model.transform.localScale *= partSize / largest;

        TryGetBounds(model, out bounds);
        model.transform.position += new Vector3(
            partMount.position.x - bounds.center.x,
            partMount.position.y - bounds.min.y,
            partMount.position.z - bounds.center.z);
    }

    private static bool TryGetBounds(GameObject target, out Bounds bounds)
    {
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
        bounds = default;
        if (renderers.Length == 0)
            return false;

        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return true;
    }

    private void RefreshVisuals()
    {
        if (screen != null)
            screen.sharedMaterial = IsInstalled ? onlineMaterial : offlineMaterial;

        if (statusLight != null)
            statusLight.color = IsInstalled ? OnlineColour : OfflineColour;

        if (label != null && part != null)
        {
            string status = IsInstalled ? "<color=#5CD6FF>ONLINE</color>" : "<color=#FF5240>OFFLINE</color>";
            label.text = part.ItemName.ToUpperInvariant() + "\n<size=70%>" + status + "</size>";
        }
    }
}
