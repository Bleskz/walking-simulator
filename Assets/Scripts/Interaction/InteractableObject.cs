using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Componente que convierte cualquier objeto del mundo en "interactuable".
/// Detecta si el jugador está dentro del radio triggerDistance y dispara
/// eventos cuando entra o sale de ese rango.
/// No usa físicas ni Colliders especiales: calcula distancia cada frame.
/// </summary>
public class InteractableObject : MonoBehaviour
{
    [Header("Configuración de distancia")]
    [SerializeField] float triggerDistance = 3f;   // Radio de activación en metros
    [SerializeField] bool activateOnlyOnce = false; // Si es true, los eventos solo se disparan una vez

    [Header("Eventos")]
    [SerializeField] UnityEvent onPlayerEnter; // Se llama cuando el jugador entra al rango
    [SerializeField] UnityEvent onPlayerExit;  // Se llama cuando el jugador sale del rango

    // Referencia cacheada al Transform del jugador (se busca una sola vez)
    Transform _playerTransform;

    // Estado interno: si el jugador estaba cerca en el frame anterior
    bool _wasPlayerNear = false;

    // Si ya se activó (para el modo activateOnlyOnce)
    bool _hasActivated = false;

    // Propiedad pública de solo lectura: indica si el jugador está cerca ahora mismo
    public bool IsPlayerNear { get; private set; }

    void Start()
    {
        // Busca al jugador por tag al iniciar la escena
        BuscarJugador();
    }

    void Update()
    {
        // Si no se encontró el jugador, no hacemos nada
        if (_playerTransform == null)
        {
            // Reintentamos encontrarlo por si aún no estaba cargado en Start()
            BuscarJugador();
            return;
        }

        // Calculamos la distancia entre este objeto y el jugador
        float distancia = Vector3.Distance(transform.position, _playerTransform.position);

        // Actualizamos la propiedad pública
        IsPlayerNear = distancia <= triggerDistance;

        // Detectamos cambio de estado: el jugador ENTRÓ al rango
        if (IsPlayerNear && !_wasPlayerNear)
        {
            // Si es de un solo uso y ya se activó, no hacemos nada más
            if (activateOnlyOnce && _hasActivated) return;

            _hasActivated = true;
            onPlayerEnter?.Invoke(); // El ?. evita error si el evento no tiene listeners
        }
        // Detectamos cambio de estado: el jugador SALIÓ del rango
        else if (!IsPlayerNear && _wasPlayerNear)
        {
            // Si es de un solo uso, no disparamos el evento de salida tampoco
            if (activateOnlyOnce && _hasActivated) return;

            onPlayerExit?.Invoke();
        }

        // Guardamos el estado actual para compararlo en el próximo frame
        _wasPlayerNear = IsPlayerNear;
    }

    /// <summary>
    /// Busca y cachea el Transform del jugador usando el tag "Player".
    /// </summary>
    void BuscarJugador()
    {
        GameObject jugador = GameObject.FindWithTag("Player");

        if (jugador != null)
        {
            _playerTransform = jugador.transform;
        }
        else
        {
            Debug.LogWarning($"[InteractableObject] No se encontró ningún GameObject con el tag 'Player'. " +
                             $"Asegurate de asignar el tag al jugador. (Objeto: {gameObject.name})", this);
        }
    }

    /// <summary>
    /// Dibuja una esfera wireframe amarilla en el editor para visualizar el radio de activación.
    /// Solo es visible cuando el objeto está seleccionado en la Hierarchy.
    /// </summary>
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, triggerDistance);
    }
}
