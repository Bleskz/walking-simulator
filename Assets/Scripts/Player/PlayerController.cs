using UnityEngine;
using UnityEngine.InputSystem; // Nuevo Input System de Unity

// ============================================================
// PlayerController.cs
// Controla el movimiento del jugador y la cámara en primera persona.
// Requiere: CharacterController en el mismo GameObject.
// Usa: UnityEngine.InputSystem (nuevo sistema de inputs)
// ============================================================

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    // ─────────────────────────────────────────────
    // CONFIGURACIÓN DE MOVIMIENTO
    // ─────────────────────────────────────────────
    [Header("Movimiento")]
    [SerializeField] private float walkSpeed = 4f;       // Velocidad normal caminando
    [SerializeField] private float sprintSpeed = 8f;     // Velocidad al correr (Shift izquierdo)
    [SerializeField] private float crouchSpeed = 2f;     // Velocidad al agacharse (Ctrl izquierdo)
    [SerializeField] private float gravity = -9.81f;     // Fuerza de gravedad (negativa = hacia abajo)

    [Header("Salto")]
    [SerializeField] private float jumpHeight = 1.2f;         // Altura máxima del salto en metros
    [SerializeField] private float groundCheckDistance = 0.2f; // Distancia del raycast para detectar el suelo

    // ─────────────────────────────────────────────
    // CONFIGURACIÓN DE CÁMARA
    // ─────────────────────────────────────────────
    [Header("Cámara")]
    [SerializeField] private Transform cameraTransform;     // Arrastra aquí la cámara hija en el Inspector
    [SerializeField] private float mouseSensitivity = 0.1f; // Sensibilidad del mouse (ajustable en Inspector)
    [SerializeField] private float maxLookAngle = 80f;      // Límite de grados para mirar arriba/abajo

    // ─────────────────────────────────────────────
    // VARIABLES PRIVADAS (uso interno, no se ven en Inspector)
    // ─────────────────────────────────────────────
    private CharacterController _characterController; // Referencia al CharacterController del objeto
    private Vector3 _velocity;                        // Velocidad acumulada (usada para la gravedad)
    private float _verticalRotation = 0f;             // Rotación vertical actual de la cámara
    private bool _isPaused = false;                   // Verdadero cuando el juego está pausado

    // ─────────────────────────────────────────────
    // AWAKE: Se ejecuta antes que Start, ideal para obtener componentes
    // ─────────────────────────────────────────────
    private void Awake()
    {
        // Obtenemos el CharacterController que está en este mismo objeto
        _characterController = GetComponent<CharacterController>();

        if (_characterController == null)
        {
            Debug.LogError("[PlayerController] No se encontró un CharacterController en este objeto.");
        }

        if (cameraTransform == null)
        {
            Debug.LogError("[PlayerController] No se asignó la cámara en el Inspector. Arrastra la cámara al campo 'Camera Transform'.");
        }
    }

    // ─────────────────────────────────────────────
    // START: Se ejecuta una vez al inicio del juego
    // ─────────────────────────────────────────────
    private void Start()
    {
        // Bloqueamos el cursor al centro de la pantalla y lo hacemos invisible
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // ─────────────────────────────────────────────
    // OnEnable / OnDisable: nos suscribimos y desuscribimos del evento
    // de pausa de PauseMenu para saber cuándo bloquear los inputs
    // ─────────────────────────────────────────────
    private void OnEnable()
    {
        PauseMenu.OnPauseChanged += SetPausado;
    }

    private void OnDisable()
    {
        PauseMenu.OnPauseChanged -= SetPausado;
    }

    // ─────────────────────────────────────────────
    // SetPausado: recibe true al pausar, false al reanudar.
    // PauseMenu llama a este método a través del evento OnPauseChanged.
    // ─────────────────────────────────────────────
    public void SetPausado(bool pausado)
    {
        _isPaused = pausado;
    }

    // ─────────────────────────────────────────────
    // UPDATE: Se ejecuta una vez por frame
    // ─────────────────────────────────────────────
    private void Update()
    {
        // Si el juego está pausado, no procesamos ningún input del jugador
        if (_isPaused) return;

        MoverCamara();
        MoverJugador();
        AplicarGravedad();
    }

    // ─────────────────────────────────────────────
    // Mueve la cámara según el mouse (mirar)
    // ─────────────────────────────────────────────
    private void MoverCamara()
    {
        // Solo giramos la cámara si el cursor está bloqueado
        if (Cursor.lockState != CursorLockMode.Locked) return;
        if (Mouse.current == null) return;

        // Mouse.current.delta.ReadValue() devuelve cuánto se movió el mouse este frame
        Vector2 delta = Mouse.current.delta.ReadValue();

        float mouseX = delta.x * mouseSensitivity;
        float mouseY = delta.y * mouseSensitivity;

        // Rotación horizontal: giramos el cuerpo entero del jugador (izquierda/derecha)
        transform.Rotate(Vector3.up * mouseX);

        // Rotación vertical: inclinamos la cámara (arriba/abajo)
        // Restamos mouseY porque el eje Y del mouse y el de Unity están invertidos
        _verticalRotation -= mouseY;

        // Limitamos el ángulo para que no pueda mirar demasiado arriba ni abajo
        _verticalRotation = Mathf.Clamp(_verticalRotation, -maxLookAngle, maxLookAngle);

        // Aplicamos la rotación solo a la cámara (no al cuerpo del jugador)
        if (cameraTransform != null)
        {
            cameraTransform.localRotation = Quaternion.Euler(_verticalRotation, 0f, 0f);
        }
    }

    // ─────────────────────────────────────────────
    // Mueve el jugador con WASD / flechas del teclado
    // ─────────────────────────────────────────────
    private void MoverJugador()
    {
        if (Keyboard.current == null) return;

        // Leemos cada tecla individualmente con el nuevo Input System
        // isPressed = está siendo mantenida presionada este frame
        float horizontal = 0f;
        float vertical = 0f;

        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
            horizontal += 1f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
            horizontal -= 1f;
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
            vertical += 1f;
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
            vertical -= 1f;

        // Calculamos la dirección de movimiento en relación a hacia dónde mira el jugador
        Vector3 direccion = transform.right * horizontal + transform.forward * vertical;

        // Determinamos la velocidad según el estado del jugador:
        // - Agachado (Ctrl izquierdo): más lento
        // - Corriendo (Shift izquierdo): más rápido
        // - Normal: velocidad de caminar
        bool agachado = Keyboard.current.leftCtrlKey.isPressed;
        bool corriendo = Keyboard.current.leftShiftKey.isPressed && !agachado;
        float velocidadActual = agachado ? crouchSpeed : (corriendo ? sprintSpeed : walkSpeed);

        // Movemos el personaje usando el CharacterController
        _characterController.Move(direccion * velocidadActual * Time.deltaTime);

        // Salto: solo se puede saltar si el jugador está tocando el suelo
        // Usamos wasPressedThisFrame para que sea un impulso puntual, no continuo
        if (Keyboard.current.spaceKey.wasPressedThisFrame && EstaEnElSuelo())
        {
            // Fórmula física: v = sqrt(altura * -2 * gravedad)
            // Esto da exactamente la velocidad vertical necesaria para alcanzar jumpHeight
            _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }
    }

    // ─────────────────────────────────────────────
    // Aplica gravedad para que el personaje caiga si está en el aire
    // ─────────────────────────────────────────────
    private void AplicarGravedad()
    {
        if (_characterController == null) return;

        // Si el personaje está tocando el suelo, reseteamos la velocidad vertical
        // (usamos un valor pequeño negativo para que isGrounded funcione bien)
        if (_characterController.isGrounded && _velocity.y < 0f)
        {
            _velocity.y = -2f;
        }

        // Acumulamos la gravedad a lo largo del tiempo (simula caída real)
        _velocity.y += gravity * Time.deltaTime;

        // Aplicamos la velocidad vertical al CharacterController
        _characterController.Move(_velocity * Time.deltaTime);
    }

    // ─────────────────────────────────────────────
    // Detecta si el jugador está en el suelo con un Raycast
    // (más fiable que CharacterController.isGrounded)
    // ─────────────────────────────────────────────
    private bool EstaEnElSuelo()
    {
        // Lanzamos un rayo desde el centro del jugador hacia abajo.
        // La distancia es la mitad de la altura del CharacterController más un pequeño margen.
        float distancia = (_characterController.height / 2f) + groundCheckDistance;
        Vector3 origen = transform.position + Vector3.up * _characterController.center.y;

        // Debug.DrawRay(origen, Vector3.down * distancia, Color.red); // descomenta para ver el rayo en Scene
        return Physics.Raycast(origen, Vector3.down, distancia);
    }
}
