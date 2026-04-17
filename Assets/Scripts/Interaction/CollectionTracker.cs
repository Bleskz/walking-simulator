using System.Collections.Generic;
using UnityEngine;

// CollectionTracker.cs
// Lleva el registro de cuántos Collectibles hay en la escena y cuántos se recogieron.
// Debe ir en un GameObject vacío llamado "GameManager" en la escena.

public class CollectionTracker : MonoBehaviour
{
    // ── Estado interno ─────────────────────────────────────────────────────────

    private int _recogidos = 0;    // objetos recolectados durante esta sesión
    private int _totalEnEscena;    // total de Collectibles presentes al inicio

    // Lista opcional: nombres de los objetos ya recogidos
    private List<string> _nombresRecogidos = new List<string>();

    // ── Unity lifecycle ────────────────────────────────────────────────────────

    private void Awake()
    {
        // Contamos cuántos Collectibles existen en la escena al inicio
        _totalEnEscena = FindObjectsOfType<Collectible>().Length;
        Debug.Log($"[CollectionTracker] Objetos en escena: {_totalEnEscena}");
    }

    private void OnEnable()
    {
        // Suscribirse al evento estático de Collectible
        Collectible.OnCollected += AlRecoger;
    }

    private void OnDisable()
    {
        // Desuscribirse para evitar memory leaks cuando el objeto se desactiva
        Collectible.OnCollected -= AlRecoger;
    }

    // ── Lógica de tracking ─────────────────────────────────────────────────────

    /// <summary>
    /// Se llama automáticamente cada vez que un Collectible dispara OnCollected.
    /// </summary>
    /// <param name="nombreItem">Nombre del objeto recogido</param>
    private void AlRecoger(string nombreItem)
    {
        _recogidos++;
        _nombresRecogidos.Add(nombreItem);

        // Mostramos el progreso actualizado en la consola
        Debug.Log($"[CollectionTracker] Recogido: '{nombreItem}' → {GetProgress()}");

        // Comprobar si se completó la colección
        if (_recogidos >= _totalEnEscena)
        {
            Debug.Log("[CollectionTracker] ¡Colección completada!");
            // Aquí se puede conectar un evento de "nivel completado", UI, etc.
        }
    }

    // ── API pública ────────────────────────────────────────────────────────────

    /// <summary>
    /// Retorna un string con el progreso actual, por ejemplo: "3/7 coleccionados".
    /// </summary>
    public string GetProgress()
    {
        return $"{_recogidos}/{_totalEnEscena} coleccionados";
    }

    /// <summary>
    /// Retorna true si se recogieron todos los objetos de la escena.
    /// </summary>
    public bool EstaCompleto()
    {
        return _totalEnEscena > 0 && _recogidos >= _totalEnEscena;
    }

    /// <summary>
    /// Lista de nombres de los objetos ya recogidos (copia de solo lectura).
    /// </summary>
    public IReadOnlyList<string> GetNombresRecogidos()
    {
        return _nombresRecogidos.AsReadOnly();
    }
}
