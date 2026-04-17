using System.Collections;
using TMPro;
using UnityEngine;

// CollectNotification.cs
// Muestra en pantalla el mensaje del Collectible cuando se recoge un objeto.
// Hace fade-in, espera, y luego fade-out automáticamente.
// Debe estar en el mismo GameObject que un TextMeshProUGUI.

[RequireComponent(typeof(TextMeshProUGUI))]
public class CollectNotification : MonoBehaviour
{
    [Header("Animación")]
    [SerializeField] private float fadeDuration = 0.3f;   // tiempo de fade in / out
    [SerializeField] private float displayDuration = 2f;  // tiempo que permanece visible

    // Referencia al componente de texto
    private TextMeshProUGUI _label;

    // Guardamos la coroutine activa para cancelarla si llega otro mensaje antes
    private Coroutine _coroutineActiva;

    // ── Unity lifecycle ────────────────────────────────────────────────────────

    private void Awake()
    {
        _label = GetComponent<TextMeshProUGUI>();

        // Empezamos completamente invisible
        SetAlpha(0f);
    }

    private void OnEnable()
    {
        // Escuchamos el evento estático de Collectible
        Collectible.OnCollected += MostrarMensaje;
    }

    private void OnDisable()
    {
        // Nos desuscribimos para evitar errores si el objeto se desactiva
        Collectible.OnCollected -= MostrarMensaje;
    }

    // ── Lógica de notificación ─────────────────────────────────────────────────

    /// <summary>
    /// Recibe el nombre del item recogido y lo muestra en pantalla.
    /// </summary>
    private void MostrarMensaje(string nombreItem)
    {
        string mensaje = $"Recogiste: {nombreItem}";

        // Si había una notificación en curso la cortamos y mostramos la nueva
        if (_coroutineActiva != null)
            StopCoroutine(_coroutineActiva);

        _coroutineActiva = StartCoroutine(MostrarYOcultar(mensaje));
    }

    /// <summary>
    /// Coroutine: fade-in → esperar → fade-out
    /// </summary>
    private IEnumerator MostrarYOcultar(string mensaje)
    {
        _label.text = mensaje;

        // ── Fade in ──────────────────────────────────────────────────────────
        yield return StartCoroutine(FadeHacia(1f));

        // ── Esperar visible ──────────────────────────────────────────────────
        yield return new WaitForSeconds(displayDuration);

        // ── Fade out ─────────────────────────────────────────────────────────
        yield return StartCoroutine(FadeHacia(0f));
    }

    /// <summary>
    /// Anima el alpha del texto desde su valor actual hasta targetAlpha.
    /// </summary>
    private IEnumerator FadeHacia(float targetAlpha)
    {
        float alphaInicial = _label.color.a;
        float tiempo = 0f;

        while (tiempo < fadeDuration)
        {
            tiempo += Time.deltaTime;
            float t = tiempo / fadeDuration;
            SetAlpha(Mathf.Lerp(alphaInicial, targetAlpha, t));
            yield return null;
        }

        // Aseguramos que llegue exactamente al valor final
        SetAlpha(targetAlpha);
    }

    // ── Helper ─────────────────────────────────────────────────────────────────

    private void SetAlpha(float alpha)
    {
        Color c = _label.color;
        c.a = alpha;
        _label.color = c;
    }
}
