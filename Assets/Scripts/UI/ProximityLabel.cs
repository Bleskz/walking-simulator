using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Muestra un texto en pantalla con fade-in y fade-out suave.
/// Se conecta a los eventos onPlayerEnter / onPlayerExit de InteractableObject.
/// Requiere un componente TextMeshProUGUI en el mismo GameObject.
/// </summary>
[RequireComponent(typeof(TextMeshProUGUI))]
public class ProximityLabel : MonoBehaviour
{
    [Header("Texto")]
    [SerializeField] string message = "ugh, its just a tree...";

    [Header("Animación")]
    [SerializeField] float fadeDuration = 0.4f; // Segundos que tarda en aparecer/desaparecer

    // Referencia al componente de texto
    TextMeshProUGUI _label;

    // Guardamos la coroutine activa para poder cancelarla si hace falta
    Coroutine _fadeCoroutine;

    void Awake()
    {
        _label = GetComponent<TextMeshProUGUI>();

        // Cargamos el mensaje y empezamos invisible
        _label.text = message;
        _label.color = new Color(_label.color.r, _label.color.g, _label.color.b, 0f);
    }

    /// <summary>
    /// Llamá este método desde el evento onPlayerEnter del InteractableObject.
    /// </summary>
    public void Mostrar()
    {
        // Si había un fade en curso lo cancelamos para no pisarnos
        if (_fadeCoroutine != null)
            StopCoroutine(_fadeCoroutine);

        _fadeCoroutine = StartCoroutine(FadeHacia(1f));
    }

    /// <summary>
    /// Llamá este método desde el evento onPlayerExit del InteractableObject.
    /// </summary>
    public void Ocultar()
    {
        if (_fadeCoroutine != null)
            StopCoroutine(_fadeCoroutine);

        _fadeCoroutine = StartCoroutine(FadeHacia(0f));
    }

    /// <summary>
    /// Anima el alpha del texto desde su valor actual hasta targetAlpha.
    /// </summary>
    IEnumerator FadeHacia(float targetAlpha)
    {
        float alphaInicial = _label.color.a;
        float tiempo = 0f;

        while (tiempo < fadeDuration)
        {
            tiempo += Time.deltaTime;
            float progreso = tiempo / fadeDuration;
            float nuevoAlpha = Mathf.Lerp(alphaInicial, targetAlpha, progreso);
            _label.color = new Color(_label.color.r, _label.color.g, _label.color.b, nuevoAlpha);
            yield return null;
        }

        // Aseguramos que llegue exactamente al valor final
        _label.color = new Color(_label.color.r, _label.color.g, _label.color.b, targetAlpha);
    }
}
