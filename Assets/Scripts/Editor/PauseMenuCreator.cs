using UnityEngine;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using TMPro;

// ============================================================
// PauseMenuCreator.cs  —  SCRIPT DE EDITOR (no entra en el juego)
//
// Menú: Tools → Crear Menú de Pausa
// Crea una UI minimalista lista para usar. No requiere configuración.
// ============================================================
public static class PauseMenuCreator
{
    [MenuItem("Tools/Crear Menú de Pausa")]
    public static void CrearMenuPausa()
    {
        // ── Evitar duplicados ──────────────────────────────────
        GameObject existente = GameObject.Find("PauseMenu");
        if (existente != null)
        {
            bool ok = EditorUtility.DisplayDialog(
                "Ya existe",
                "Ya hay un 'PauseMenu' en la escena. ¿Reemplazarlo?",
                "Sí", "Cancelar");
            if (!ok) return;
            Undo.DestroyObjectImmediate(existente);
            GameObject panelViejo = GameObject.Find("PausePanel");
            if (panelViejo != null) Undo.DestroyObjectImmediate(panelViejo);
        }

        // ── EventSystem ────────────────────────────────────────
        if (Object.FindObjectOfType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            Undo.RegisterCreatedObjectUndo(es, "EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        // ── Canvas ─────────────────────────────────────────────
        Canvas canvasExistente = Object.FindObjectOfType<Canvas>();
        GameObject canvasGO;
        if (canvasExistente == null)
        {
            canvasGO = new GameObject("Canvas");
            Undo.RegisterCreatedObjectUndo(canvasGO, "Canvas");
            Canvas c = canvasGO.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 100; // Siempre encima de todo

            CanvasScaler cs = canvasGO.AddComponent<CanvasScaler>();
            cs.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.matchWidthOrHeight  = 0.5f;

            canvasGO.AddComponent<GraphicRaycaster>();
        }
        else
        {
            canvasGO = canvasExistente.gameObject;
        }

        // ── Overlay oscuro (pantalla completa) ─────────────────
        // Color muy oscuro y semitransparente, solo para oscurecer el fondo
        GameObject pausePanel = Crear<Image>(canvasGO, "PausePanel",
            img => img.color = new Color(0f, 0f, 0f, 0.82f));
        FullScreen(pausePanel.GetComponent<RectTransform>());

        // ── Tarjeta central (pequeña y oscura) ─────────────────
        // Ancho fijo 300px, alto automático según contenido
        GameObject card = Crear<Image>(pausePanel, "PauseCard",
            img => img.color = new Color(0.06f, 0.06f, 0.09f, 0.98f));

        RectTransform cardRT = card.GetComponent<RectTransform>();
        cardRT.anchorMin        = new Vector2(0.5f, 0.5f);
        cardRT.anchorMax        = new Vector2(0.5f, 0.5f);
        cardRT.pivot            = new Vector2(0.5f, 0.5f);
        cardRT.anchoredPosition = Vector2.zero;
        cardRT.sizeDelta        = new Vector2(300f, 0f); // alto = automático

        // VLG: organiza hijos en columna
        VerticalLayoutGroup vlg = card.AddComponent<VerticalLayoutGroup>();
        vlg.padding                = new RectOffset(32, 32, 36, 36);
        vlg.spacing                = 12f;
        vlg.childAlignment         = TextAnchor.MiddleCenter;
        vlg.childForceExpandWidth  = true;
        vlg.childForceExpandHeight = false;
        vlg.childControlWidth      = true;
        vlg.childControlHeight     = true;

        // ContentSizeFitter: ajusta el alto de la card al contenido
        ContentSizeFitter csf = card.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // ── Título ─────────────────────────────────────────────
        // Pequeño, con tracking amplio para look minimalista
        CrearTexto(card, "TitleText",
            tmp =>
            {
                tmp.text             = "PAUSA";
                tmp.fontSize         = 28f;
                tmp.fontStyle        = FontStyles.Bold;
                tmp.characterSpacing = 10f;  // tracking ancho = elegante
                tmp.alignment        = TextAlignmentOptions.Center;
                tmp.color            = new Color(0.88f, 0.88f, 0.92f, 1f);
            },
            preferredHeight: 46f);

        // ── Línea separadora muy sutil ─────────────────────────
        Crear<Image>(card, "Divider",
            img =>
            {
                img.color = new Color(1f, 1f, 1f, 0.07f);
                LayoutElement le = img.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 1f;
                le.flexibleWidth   = 1f;
            });

        // ── Botón Continuar (ghost claro) ──────────────────────
        GameObject btnContinuar = CrearBotonGhost(
            parent     : card,
            nombre     : "BotonContinuar",
            texto      : "Continuar",
            colorNormal: new Color(1f, 1f, 1f, 0.06f),
            colorHover : new Color(1f, 1f, 1f, 0.13f),
            colorPress : new Color(1f, 1f, 1f, 0.03f),
            colorTexto : new Color(0.90f, 0.90f, 0.95f, 1f));

        // ── Botón Salir (ghost rojo muy tenue) ────────────────
        GameObject btnSalir = CrearBotonGhost(
            parent     : card,
            nombre     : "BotonSalir",
            texto      : "Salir al escritorio",
            colorNormal: new Color(1f, 0.28f, 0.28f, 0.07f),
            colorHover : new Color(1f, 0.28f, 0.28f, 0.16f),
            colorPress : new Color(1f, 0.28f, 0.28f, 0.03f),
            colorTexto : new Color(1f, 0.60f, 0.60f, 1f));

        // ── GameObject con el script PauseMenu ─────────────────
        GameObject pauseMenuGO = new GameObject("PauseMenu");
        Undo.RegisterCreatedObjectUndo(pauseMenuGO, "PauseMenu");
        PauseMenu comp = pauseMenuGO.AddComponent<PauseMenu>();

        // Asignamos pausePanel al campo serializado
        SerializedObject so = new SerializedObject(comp);
        so.FindProperty("pausePanel").objectReferenceValue = pausePanel;
        so.ApplyModifiedProperties();

        // ── Conectar botones ───────────────────────────────────
        UnityEventTools.AddPersistentListener(
            btnContinuar.GetComponent<Button>().onClick,
            (UnityAction)comp.Continuar);

        UnityEventTools.AddPersistentListener(
            btnSalir.GetComponent<Button>().onClick,
            (UnityAction)comp.SalirAlEscritorio);

        // ── Finalizar ──────────────────────────────────────────
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = pausePanel;

        Debug.Log("[PauseMenuCreator] Menú de pausa creado. Guardá la escena con Ctrl+S.");

        EditorUtility.DisplayDialog("¡Listo!",
            "Menú de pausa creado.\nGuardá la escena con Ctrl+S.", "OK");
    }

    // ─────────────────────────────────────────────────────────
    // HELPERS
    // ─────────────────────────────────────────────────────────

    /// Crea un GameObject con el componente T y ejecuta la lambda de configuración.
    private static GameObject Crear<T>(GameObject parent, string nombre,
        System.Action<T> config = null) where T : Component
    {
        GameObject go = new GameObject(nombre);
        Undo.RegisterCreatedObjectUndo(go, "Crear " + nombre);
        go.transform.SetParent(parent.transform, false);
        T comp = go.AddComponent<T>();
        config?.Invoke(comp);
        return go;
    }

    /// Estira un RectTransform para cubrir todo el padre.
    private static void FullScreen(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    /// Crea un TextMeshProUGUI con LayoutElement de altura fija.
    private static void CrearTexto(GameObject parent, string nombre,
        System.Action<TextMeshProUGUI> config, float preferredHeight)
    {
        GameObject go = new GameObject(nombre);
        Undo.RegisterCreatedObjectUndo(go, "Crear " + nombre);
        go.transform.SetParent(parent.transform, false);
        config?.Invoke(go.AddComponent<TextMeshProUGUI>());
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = preferredHeight;
        le.flexibleWidth   = 1f;
    }

    /// Crea un botón estilo "ghost": fondo casi invisible, borde implícito por
    /// el color muy tenue, texto como elemento visual principal.
    private static GameObject CrearBotonGhost(
        GameObject parent, string nombre, string texto,
        Color colorNormal, Color colorHover, Color colorPress, Color colorTexto)
    {
        GameObject go = new GameObject(nombre);
        Undo.RegisterCreatedObjectUndo(go, "Crear " + nombre);
        go.transform.SetParent(parent.transform, false);

        // La Image usa Color.white para que el ColorBlock controle todo el color
        Image img = go.AddComponent<Image>();
        img.color = Color.white;

        Button btn = go.AddComponent<Button>();
        ColorBlock cb     = btn.colors;
        cb.normalColor      = colorNormal;
        cb.highlightedColor = colorHover;
        cb.pressedColor     = colorPress;
        cb.selectedColor    = colorNormal;
        cb.disabledColor    = new Color(1f, 1f, 1f, 0.02f);
        cb.colorMultiplier  = 1f;
        cb.fadeDuration     = 0.08f; // transición rápida = feel snappy
        btn.colors          = cb;
        btn.targetGraphic   = img;

        LayoutElement le   = go.AddComponent<LayoutElement>();
        le.preferredHeight = 44f;
        le.flexibleWidth   = 1f;

        // Texto del botón
        GameObject textGO = new GameObject("Label");
        textGO.transform.SetParent(go.transform, false);
        TextMeshProUGUI tmp = textGO.AddComponent<TextMeshProUGUI>();
        tmp.text             = texto;
        tmp.fontSize         = 15f;
        tmp.characterSpacing = 2f;
        tmp.alignment        = TextAlignmentOptions.Center;
        tmp.color            = colorTexto;

        RectTransform textRT = textGO.GetComponent<RectTransform>();
        textRT.anchorMin = Vector2.zero;
        textRT.anchorMax = Vector2.one;
        textRT.offsetMin = new Vector2(8f, 2f);
        textRT.offsetMax = new Vector2(-8f, -2f);

        return go;
    }
}
