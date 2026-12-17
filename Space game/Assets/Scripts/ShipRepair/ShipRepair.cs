using System.Collections;
using UnityEngine;

// Tracks the repair stations inside the ship. When every system is repaired the ship launches and the player wins.
public class ShipRepair : MonoBehaviour
{
    public static ShipRepair Instance { get; private set; }

    [SerializeField] private OxygenSystem oxygenSystem;
    [Tooltip("Seconds between the last repair and the win screen.")]
    [SerializeField] private float launchDelay = 3f;

    private RepairStation[] stations;

    public int TotalSystems => stations.Length;
    public int InstalledCount { get; private set; }
    public bool AllInstalled => InstalledCount >= stations.Length;

    // Parts the player is carrying whose system hasn't been repaired yet.
    public int PartsReadyToInstall
    {
        get
        {
            int count = 0;
            foreach (RepairStation station in stations)
            {
                if (!station.IsInstalled && station.PlayerHasPart())
                    count++;
            }
            return count;
        }
    }

    public bool IsInstalled(ItemData part)
    {
        foreach (RepairStation station in stations)
        {
            if (station.Part == part)
                return station.IsInstalled;
        }
        return false;
    }

    private void Awake()
    {
        Instance = this;
        stations = GetComponentsInChildren<RepairStation>(true);

        if (oxygenSystem == null)
            oxygenSystem = FindFirstObjectByType<OxygenSystem>();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void NotifyInstalled(RepairStation station)
    {
        InstalledCount++;

        if (AllInstalled)
        {
            StartCoroutine(Launch());
            return;
        }

        if (GameUI.Instance != null)
            GameUI.Instance.ShowNotice(station.Part.ItemName + " installed", "SYSTEMS ONLINE  " + InstalledCount + " / " + TotalSystems);
    }

    private IEnumerator Launch()
    {
        // Life support is fully restored, so oxygen can't run out while the ship takes off.
        if (oxygenSystem != null)
            oxygenSystem.AddOxygen(float.MaxValue);

        if (GameUI.Instance != null)
            GameUI.Instance.ShowNotice("Engines starting", "ALL SYSTEMS ONLINE");
        AudioManager.Play(Sfx.ShipLaunch);

        yield return new WaitForSecondsRealtime(launchDelay);

        if (oxygenSystem != null)
            oxygenSystem.WinGame();
    }
}
