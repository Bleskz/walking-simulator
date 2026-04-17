using UnityEngine;

/// <summary>
/// Controla la configuración de ambiente de la escena:
/// luz direccional, niebla y configuración visual general.
/// Debe estar en un GameObject vacío llamado 'EnvironmentManager'.
/// </summary>
public class EnvironmentManager : MonoBehaviour
{
    // ─────────────────────────────────────────────
    // Configuración de Niebla
    // ─────────────────────────────────────────────
    [Header("Niebla")]
    [SerializeField] private float fogDensity = 0.015f;
    [SerializeField] private Color fogColor = new Color(0x8F / 255f, 0xA8 / 255f, 0xC0 / 255f); // #8FA8C0

    // ─────────────────────────────────────────────
    // Configuración del Sol (Directional Light)
    // ─────────────────────────────────────────────
    [Header("Luz Direccional (Sol)")]
    [SerializeField] private float lightIntensity = 1.2f;
    [SerializeField] private Color sunColor = new Color(0xFF / 255f, 0xD4 / 255f, 0xA0 / 255f); // #FFD4A0
    [SerializeField] private Vector3 sunRotation = new Vector3(35f, -30f, 0f);

    // Referencia a la luz direccional (se busca automáticamente)
    private Light _directionalLight;

    /// <summary>
    /// Se ejecuta al iniciar la escena.
    /// Busca la luz y aplica la configuración inicial.
    /// </summary>
    private void Awake()
    {
        BuscarLuzDireccional();
        ApplySettings();
    }

    /// <summary>
    /// Busca automáticamente la Directional Light en la escena.
    /// Usa FindObjectOfType para localizar la primera luz de tipo Directional.
    /// </summary>
    private void BuscarLuzDireccional()
    {
        // Buscar todas las luces en la escena
        Light[] luces = FindObjectsByType<Light>(FindObjectsSortMode.None);

        foreach (Light luz in luces)
        {
            if (luz.type == LightType.Directional)
            {
                _directionalLight = luz;
                break;
            }
        }

        if (_directionalLight == null)
        {
            Debug.LogWarning("[EnvironmentManager] No se encontró ninguna Directional Light en la escena. " +
                             "Asegurate de tener una en la Hierarchy.");
        }
        else
        {
            Debug.Log($"[EnvironmentManager] Directional Light encontrada: '{_directionalLight.gameObject.name}'");
        }
    }

    /// <summary>
    /// Aplica todos los valores del Inspector a la escena.
    /// Podés llamar este método en runtime si cambiás los valores
    /// desde otro script o mediante un botón en la UI.
    /// </summary>
    public void ApplySettings()
    {
        AplicarNiebla();
        AplicarLuz();
    }

    /// <summary>
    /// Activa y configura la niebla global de la escena.
    /// Usa el tipo Exponential Squared para un efecto más realista.
    /// </summary>
    private void AplicarNiebla()
    {
        // Activar la niebla global
        RenderSettings.fog = true;

        // Tipo de niebla: Exponential Squared (más densa en la distancia)
        RenderSettings.fogMode = FogMode.ExponentialSquared;

        // Aplicar densidad y color desde el Inspector
        RenderSettings.fogDensity = fogDensity;
        RenderSettings.fogColor = fogColor;

        Debug.Log($"[EnvironmentManager] Niebla aplicada — Densidad: {fogDensity}, Color: {fogColor}");
    }

    /// <summary>
    /// Configura la Directional Light con los valores del Inspector:
    /// intensidad, color cálido, rotación y tipo de sombras.
    /// </summary>
    private void AplicarLuz()
    {
        // Verificar que tengamos referencia a la luz antes de modificarla
        if (_directionalLight == null)
        {
            Debug.LogWarning("[EnvironmentManager] No hay Directional Light asignada. No se puede aplicar configuración de luz.");
            return;
        }

        // Intensidad de la luz
        _directionalLight.intensity = lightIntensity;

        // Color cálido del sol
        _directionalLight.color = sunColor;

        // Tipo de sombras: Soft Shadows para un look más suave
        _directionalLight.shadows = LightShadows.Soft;

        // Rotación del sol (eje X = ángulo desde horizonte, Y = dirección)
        _directionalLight.transform.rotation = Quaternion.Euler(sunRotation);

        Debug.Log($"[EnvironmentManager] Luz aplicada — Intensidad: {lightIntensity}, Rotación: {sunRotation}");
    }

    /// <summary>
    /// Permite cambiar la densidad de la niebla en runtime y aplicarla de inmediato.
    /// </summary>
    /// <param name="nuevaDensidad">Valor recomendado entre 0.005 y 0.05</param>
    public void SetFogDensity(float nuevaDensidad)
    {
        fogDensity = nuevaDensidad;
        RenderSettings.fogDensity = fogDensity;
    }
}
