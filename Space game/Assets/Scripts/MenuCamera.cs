using UnityEngine;

// Slowly circles the crash site behind the start menu.
// Uses unscaled time because the game is frozen (timeScale 0) while the menu is open.
public class MenuCamera : MonoBehaviour
{
    private const float OrbitSpeed = 4f;
    private const float MinHeightAboveGround = 2.5f;

    private string focusObjectName;
    private Vector3 focusPoint;
    private float radius = 20f;
    private float height = 8f;
    private float angle;
    private float cameraY;
    private bool hasFocus;

    public static MenuCamera Create(string focusObjectName)
    {
        var go = new GameObject("Menu Camera");
        Camera camera = go.AddComponent<Camera>();

        Camera gameplayCamera = Camera.main;
        if (gameplayCamera != null)
        {
            camera.CopyFrom(gameplayCamera);
            camera.depth = gameplayCamera.depth + 10f;
        }
        else
        {
            camera.depth = 10f;
        }

        var menuCamera = go.AddComponent<MenuCamera>();
        menuCamera.focusObjectName = focusObjectName;
        return menuCamera;
    }

    private void LateUpdate()
    {
        // The environment scenes load a frame after the main scene, so keep looking until the crash site exists.
        if (!hasFocus)
        {
            hasFocus = TryFindFocus();
            if (!hasFocus)
                return;

            cameraY = focusPoint.y + height;
        }

        angle += OrbitSpeed * Time.unscaledDeltaTime;

        Vector3 position = focusPoint + Quaternion.Euler(0f, angle, 0f) * Vector3.back * radius;

        // Rise smoothly over hills and trees instead of clipping through them.
        float targetY = Mathf.Max(focusPoint.y + height, GroundHeightAt(position) + MinHeightAboveGround);
        cameraY = Mathf.Lerp(cameraY, targetY, 1f - Mathf.Exp(-2f * Time.unscaledDeltaTime));
        position.y = cameraY;

        transform.position = position;
        transform.LookAt(focusPoint);
    }

    private bool TryFindFocus()
    {
        GameObject focus = GameObject.Find(focusObjectName);
        if (focus == null)
            return false;

        Renderer[] renderers = focus.GetComponentsInChildren<Renderer>();
        Bounds bounds = new Bounds(focus.transform.position, Vector3.one * 4f);
        if (renderers.Length > 0)
        {
            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
        }

        focusPoint = bounds.center;
        radius = Mathf.Max(bounds.extents.magnitude * 2.2f, 14f);
        height = Mathf.Max(bounds.extents.y, 2f) + radius * 0.3f;

        // Start the orbit on the side the player is standing, so the first frame looks familiar.
        Vector3 fromFocus = transform.position - focusPoint;
        angle = Mathf.Atan2(-fromFocus.x, -fromFocus.z) * Mathf.Rad2Deg;
        return true;
    }

    private static float GroundHeightAt(Vector3 position)
    {
        Vector3 origin = new Vector3(position.x, position.y + 200f, position.z);
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 400f, ~0, QueryTriggerInteraction.Ignore))
            return hit.point.y;

        return float.MinValue;
    }
}
