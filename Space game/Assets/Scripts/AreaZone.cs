using UnityEngine;

public class AreaZone : MonoBehaviour
{
    [SerializeField] private string areaName = "Unknown Area";

    [Header("Environment")]
    [SerializeField] private Material skyboxMaterial;
    [SerializeField] private bool useFog = true;
    [SerializeField] private Color fogColor = Color.gray;
    [SerializeField] private float fogDensity = 0.01f;
    [SerializeField] private Light directionalLight;
    [SerializeField] private Color lightColor = Color.white;
    [SerializeField] private float lightIntensity = 1f;
    [SerializeField] private Color ambientColor = Color.gray;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (GameUI.Instance != null)
            GameUI.Instance.ShowAreaName(areaName);

        ApplyEnvironment();
    }

    private void ApplyEnvironment()
    {
        if (skyboxMaterial != null)
            RenderSettings.skybox = skyboxMaterial;

        RenderSettings.fog = useFog;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogDensity = fogDensity;
        RenderSettings.fogMode = FogMode.Exponential;

        RenderSettings.ambientSkyColor = ambientColor;

        if (directionalLight != null)
        {
            directionalLight.color = lightColor;
            directionalLight.intensity = lightIntensity;
        }

        DynamicGI.UpdateEnvironment();
    }
}
