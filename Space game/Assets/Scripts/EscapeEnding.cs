using UnityEngine;

public class EscapeEnding : MonoBehaviour
{
    [SerializeField] private OxygenSystem oxygenSystem;

    private bool escaped;

    private void Awake()
    {
        if (oxygenSystem == null)
            oxygenSystem = FindObjectOfType<OxygenSystem>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (escaped || !other.CompareTag("Player"))
            return;

        if (SpaceShipParts.partsCollected < SpaceShipParts.totalParts || oxygenSystem == null)
            return;

        escaped = true;
        oxygenSystem.WinGame();
    }
}
