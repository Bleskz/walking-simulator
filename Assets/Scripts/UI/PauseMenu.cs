using UnityEngine;
using UnityEngine.InputSystem; // Nuevo Input System de Unity

// ============================================================
// PauseMenu.cs
// Maneja el menú de pausa del juego.
// Al pausar: detiene el tiempo, muestra el panel y libera el cursor.
// Al reanudar: restaura el tiempo, oculta el panel y bloquea el cursor.
//
// Dónde colocar este script:
//   En un GameObject vacío llamado "PauseMenu" en la escena (o en el Canvas).
//
// Qué asignar en el Inspector:
//   - pausePanel: arrastra el Panel de UI que contiene los botones de pausa.
// ============================================================
public class PauseMenu : MonoBehaviour
{
    // ─────────────────────────────────────────────
    // REFERENCIAS DE UI
    // ─────────────────────────────────────────────
    [Header("UI del Menú de Pausa")]
    [SerializeField] private GameObject pausePanel; // El panel con los botones Continuar / Salir

    // ─────────────────────────────────────────────
    // EVENTO ESTÁTICO
    // Permite que otros scripts (como PlayerController) sean notificados
    // cuando el juego se pausa o reanuda, sin necesidad de una referencia directa.
    // Uso: PauseMenu.OnPauseChanged += MiMetodo;
    // ─────────────────────────────────────────────
    public static System.Action<bool> OnPauseChanged;

    // ─────────────────────────────────────────────
    // ESTADO INTERNO
    // ─────────────────────────────────────────────
    private bool _isPaused = false; // Guarda si el juego está pausado actualmente

    // ─────────────────────────────────────────────
    // START: Se ejecuta una vez al inicio del juego
    // ─────────────────────────────────────────────
    private void Start()
    {
        // El panel de pausa empieza desactivado (invisible)
        if (pausePanel != null)
            pausePanel.SetActive(false);
        else
            Debug.LogError("[PauseMenu] No se asignó 'pausePanel' en el Inspector.");
    }

    // ─────────────────────────────────────────────
    // UPDATE: Detecta si el jugador presiona Escape cada frame
    // ─────────────────────────────────────────────
    private void Update()
    {
        if (Keyboard.current == null) return;

        // wasPressedThisFrame = verdadero solo el frame exacto en que se presionó la tecla
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            AlternarPausa();
        }
    }

    // ─────────────────────────────────────────────
    // AlternarPausa: cambia entre pausado y no pausado
    // ─────────────────────────────────────────────
    private void AlternarPausa()
    {
        if (_isPaused)
            Reanudar();
        else
            Pausar();
    }

    // ─────────────────────────────────────────────
    // Pausar: detiene el tiempo y muestra el menú
    // ─────────────────────────────────────────────
    private void Pausar()
    {
        _isPaused = true;

        // Time.timeScale = 0 congela todas las animaciones y físicas del juego
        Time.timeScale = 0f;

        // Mostramos el panel de pausa
        if (pausePanel != null)
            pausePanel.SetActive(true);

        // Liberamos el cursor para que el jugador pueda hacer clic en los botones
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Notificamos al PlayerController (y a quien esté suscrito) que el juego se pausó
        OnPauseChanged?.Invoke(true);
    }

    // ─────────────────────────────────────────────
    // Reanudar: restaura el tiempo y oculta el menú
    // ─────────────────────────────────────────────
    private void Reanudar()
    {
        _isPaused = false;

        // Time.timeScale = 1 restaura la velocidad normal del juego
        Time.timeScale = 1f;

        // Ocultamos el panel de pausa
        if (pausePanel != null)
            pausePanel.SetActive(false);

        // Bloqueamos el cursor nuevamente para el control de cámara
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Notificamos que el juego se reanudó
        OnPauseChanged?.Invoke(false);
    }

    // ─────────────────────────────────────────────
    // Continuar: método público para el botón "Continuar" de la UI
    // En el Inspector del botón: OnClick → este objeto → PauseMenu.Continuar
    // ─────────────────────────────────────────────
    public void Continuar()
    {
        Reanudar();
    }

    // ─────────────────────────────────────────────
    // SalirAlEscritorio: cierra el juego por completo
    // En el Inspector del botón: OnClick → este objeto → PauseMenu.SalirAlEscritorio
    // ─────────────────────────────────────────────
    public void SalirAlEscritorio()
    {
        // Restauramos el timeScale antes de salir (buena práctica)
        Time.timeScale = 1f;

#if UNITY_EDITOR
        // En el Editor de Unity, esto detiene el modo Play en vez de cerrar la app
        UnityEditor.EditorApplication.isPlaying = false;
#else
        // En el juego compilado (.exe), cierra la aplicación
        Application.Quit();
#endif
    }

    // ─────────────────────────────────────────────
    // OnDestroy: buena práctica — limpiar el evento estático cuando
    // este objeto se destruye, para evitar errores en otras escenas
    // ─────────────────────────────────────────────
    private void OnDestroy()
    {
        OnPauseChanged = null;
    }
}
