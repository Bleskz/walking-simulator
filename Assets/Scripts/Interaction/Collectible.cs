using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Collectible.cs
// Objeto que el jugador puede recoger al acercarse.
// Anima una escala a cero y luego se desactiva (no se destruye).

public class Collectible : MonoBehaviour
{
    // ── Inspector ──────────────────────────────────────────────────────────────

    [Header("Identificación")]
    [SerializeField] private string itemName = "Objeto";
    [SerializeField] private string collectMessage = "Recogiste un objeto";

    [Header("Efecto Visual (opcional)")]
    [SerializeField] private ParticleSystem collectEffect;

    [Header("Configuración")]
    [SerializeField] private float collectRadius = 2f;
    [SerializeField] private float collectDuration = 0.4f;

    // ── Propiedades públicas (usadas por CollectNotification) ──────────────────

    public string ItemName => itemName;
    public string CollectMessage => collectMessage;

    // ── Eventos y contadores estáticos ─────────────────────────────────────────

    /// <summary>
    /// Se dispara cuando este objeto es recogido. Pasa el itemName como parámetro.
    /// </summary>
    public static event Action<string> OnCollected;

    /// <summary>
    /// Cantidad total de objetos recogidos durante esta sesión de juego.
    /// </summary>
    public static int TotalCollected { get; set; }

    /// <summary>
    /// Dispara el evento OnCollected desde scripts externos (como SimpleCollectibleScript).
    /// </summary>
    public static void DispararEvento(string nombre)
    {
        OnCollected?.Invoke(nombre);
    }

    // ── Estado interno ─────────────────────────────────────────────────────────

    private bool _collected = false;          // evita recoger el mismo objeto dos veces
    private Transform _playerTransform;       // referencia al transform del jugador
    private Vector3 _originalScale;          // escala inicial para restaurar si se reactiva

    // ── Unity lifecycle ────────────────────────────────────────────────────────

    private void Awake()
    {
        // Guardamos la escala original por si este objeto se reactiva más adelante
        _originalScale = transform.localScale;
    }

    private void Start()
    {
        // Buscamos al jugador por tag; asegurarse de que el GameObject del jugador
        // tenga el tag "Player" en Unity (Inspector > Tag)
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            _playerTransform = playerObj.transform;
        }
        else
        {
            Debug.LogWarning($"[Collectible] '{itemName}': No se encontró un GameObject con tag 'Player'.");
        }
    }

    private void Update()
    {
        // No hacer nada si ya fue recogido o no encontramos al jugador
        if (_collected || _playerTransform == null) return;

        // Comprobamos distancia al jugador cada frame
        float distancia = Vector3.Distance(transform.position, _playerTransform.position);
        if (distancia <= collectRadius)
        {
            StartCoroutine(AnimarRecoleccion());
        }
    }

    // ── Lógica de recolección ──────────────────────────────────────────────────

    /// <summary>
    /// Coroutine: escala el objeto a cero en 'collectDuration' segundos,
    /// dispara partículas y el evento, luego desactiva el GameObject.
    /// </summary>
    private IEnumerator AnimarRecoleccion()
    {
        // Marcamos inmediatamente para no entrar dos veces
        _collected = true;

        // Reproducir partículas si hay un ParticleSystem asignado
        if (collectEffect != null)
        {
            // Desprendemos las partículas del objeto para que no desaparezcan con él
            collectEffect.transform.SetParent(null);
            collectEffect.Play();
        }

        // Mostrar mensaje en consola (luego puede conectarse a una UI)
        Debug.Log($"[Collectible] {collectMessage}");

        // ── Animación de escala ──────────────────────────────────────────────
        float tiempoTranscurrido = 0f;
        Vector3 escalaInicial = transform.localScale;

        while (tiempoTranscurrido < collectDuration)
        {
            tiempoTranscurrido += Time.deltaTime;
            float t = tiempoTranscurrido / collectDuration;

            // Mathf.Lerp interpola linealmente entre la escala original y cero
            float escala = Mathf.Lerp(1f, 0f, t);
            transform.localScale = escalaInicial * escala;

            yield return null; // esperar al siguiente frame
        }

        // Aseguramos que quede exactamente en cero
        transform.localScale = Vector3.zero;

        // ── Tracking ──────────────────────────────────────────────────────────
        TotalCollected++;
        OnCollected?.Invoke(itemName); // disparar evento con el nombre del objeto

        // Desactivar (NO destruir) para poder reutilizarlo
        gameObject.SetActive(false);
    }

    /// <summary>
    /// Restaura el objeto a su estado original (útil si se reactiva desde código).
    /// </summary>
    public void Restablecer()
    {
        _collected = false;
        transform.localScale = _originalScale;
        gameObject.SetActive(true);
    }

    // ── Gizmo de depuración ────────────────────────────────────────────────────

    // Dibuja el radio de recolección en el Editor para facilitar el diseño de niveles
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, collectRadius);
    }
}
