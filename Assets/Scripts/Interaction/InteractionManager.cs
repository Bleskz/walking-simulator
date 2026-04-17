using System.Collections;
using UnityEngine;

/// <summary>
/// Manager que vive en el jugador y coordina todas las InteractableObjects de la escena.
/// Por optimización, verifica los objetos cada 0.1 segundos en lugar de cada frame.
/// La lógica de "entró/salió" la maneja cada InteractableObject por su cuenta;
/// este manager simplemente mantiene la lista actualizada.
/// </summary>
public class InteractionManager : MonoBehaviour
{
    [Header("Configuración")]
    [SerializeField] float checkInterval = 0.1f; // Segundos entre cada verificación

    // Lista cacheada de todos los InteractableObjects en la escena
    InteractableObject[] _interactables;

    void Start()
    {
        // Cacheamos todos los interactuables al iniciar
        RefreshInteractables();

        // Iniciamos la coroutine que verifica periódicamente
        StartCoroutine(VerificarInteractuables());
    }

    /// <summary>
    /// Coroutine principal. Espera checkInterval segundos entre cada ciclo.
    /// Cada InteractableObject se encarga de su propia lógica de distancia;
    /// aquí solo mostramos en consola cuántos están activos (útil para debug).
    /// </summary>
    IEnumerator VerificarInteractuables()
    {
        // Loop infinito: se ejecuta mientras el juego esté corriendo
        while (true)
        {
            // Esperamos antes de la próxima verificación
            yield return new WaitForSeconds(checkInterval);

            // Si la lista es null (p.ej. la escena cambió), la refrescamos
            if (_interactables == null)
            {
                RefreshInteractables();
                continue;
            }

            // Contamos cuántos objetos tienen al jugador cerca (útil para debug)
            // Podés eliminar este bloque cuando ya no lo necesites
            #if UNITY_EDITOR
            int cercanos = 0;
            foreach (var interactable in _interactables)
            {
                if (interactable != null && interactable.IsPlayerNear)
                    cercanos++;
            }
            // Descomenta la siguiente línea si querés ver el conteo en consola:
            // Debug.Log($"[InteractionManager] Objetos cercanos al jugador: {cercanos}");
            #endif
        }
    }

    /// <summary>
    /// Actualiza la lista de InteractableObjects buscando en toda la escena.
    /// Llamá este método si añadís objetos interactuables en runtime (por código o
    /// instanciando prefabs).
    /// </summary>
    public void RefreshInteractables()
    {
        _interactables = FindObjectsByType<InteractableObject>(FindObjectsSortMode.None);

        Debug.Log($"[InteractionManager] Interactuables encontrados en la escena: {_interactables.Length}");
    }
}
