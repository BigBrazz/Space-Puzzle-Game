using UnityEngine;

// Tells the player what the ship still needs when they walk in through the ramp.
public class ShipEntrance : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || GameUI.Instance == null || ShipRepair.Instance == null)
            return;

        ShipRepair ship = ShipRepair.Instance;
        if (ship.AllInstalled)
            return;

        int ready = ship.PartsReadyToInstall;
        if (ready > 0)
            GameUI.Instance.ShowNotice("Repair the systems in each room", ready + (ready == 1 ? " PART" : " PARTS") + " READY TO INSTALL");
        else
            GameUI.Instance.ShowNotice("Find more spaceship parts", "SHIP OFFLINE  " + ship.InstalledCount + " / " + ship.TotalSystems);
    }
}
