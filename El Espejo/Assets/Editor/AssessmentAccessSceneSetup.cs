using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class AssessmentAccessSceneSetup
{
    private static readonly Color Background = Hex("#0B1018");
    private static readonly Color Surface = Hex("#162330");
    private static readonly Color Edge = Hex("#344B60");
    private static readonly Color Primary = Hex("#344C64");
    private static readonly Color MainText = Hex("#F0F5FA");
    private static readonly Color Muted = Hex("#9FB8D0");
    private static TMP_FontAsset titleFont, bodyFont, buttonFont;
    private static GameObject previewMenu;
    private static bool previewMenuActive;
    private static GameObject previewAccess;
    private static GameObject previewDialog;

    [MenuItem("El Espejo/Preparar acceso a evaluaciones")]
    private static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().name != "SampleScene")
            throw new InvalidOperationException("Abre SampleScene en Edit Mode.");

        var scene = SceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects();
        T Find<T>() where T : Component => roots.SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();
        Transform canvas = Find<Canvas>().transform;
        if (canvas.name != "MainCanvas" || canvas.Find("AssessmentAccessPanel") != null)
            throw new InvalidOperationException("MainCanvas no está disponible o el panel ya existe.");

        Transform holder = roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Single(item => item.name == "ScriptsHolder");
        var roles = Find<RoleSelectionUIController>();
        var menu = Find<MainMenuUIController>();
        var menuRoles = Find<MainMenuRoleUI>();
        var session = Find<UserSessionManager>();
        var permissions = Find<RolePermissionManager>();
        var assessmentManager = Find<AssessmentManager_script>();
        var assessmentUI = Find<AssessmentUI>();
        var plan = Find<PersonalDevelopmentPlanManager>();
        var development = Find<DevelopmentNavigationUI>();
        var comparison = Find<ComparisonUI>();
        var privacy = Find<SessionPrivacyUIController>();
        var secondary = menu.MenuPanel.transform.Find("MainContentContainer/LeftActionsContainer/SecondaryActionsGroup");
        if (secondary == null)
            throw new InvalidOperationException("No se encontró el grupo de acciones del menú.");

        titleFont = Font("Manrope-Bold");
        bodyFont = Font("Inter-Regular");
        buttonFont = Font("Inter-SemiBold");
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Crear acceso a evaluaciones");
        try
        {
            var host = new GameObject("AssessmentAccessUIController");
            Undo.RegisterCreatedObjectUndo(host, "Crear controlador");
            Undo.SetTransformParent(host.transform, holder, "Ubicar controlador");
            var controller = Undo.AddComponent<AssessmentAccessUIController>(host);

            var panel = Box("AssessmentAccessPanel", canvas, 0, 0, 1, 1, Background, true);
            var access = Card("AccessCard", panel, .255f, .155f, .745f, .845f);
            Text("TitleText", access, .08f, .79f, .92f, .91f, "Acceder a una evaluación", 46, titleFont);
            var description = Text("ProfileDescriptionText", access, .08f, .67f, .92f, .784f,
                "Crea una evaluación o recupera una existente con su ID.", 25, bodyFont, true);
            var create = Button("CreateAssessmentButton", access, .08f, .535f, .52f, .635f,
                "Crear nueva evaluación", controller.CreateAssessment, Primary);
            Box("SectionDivider", access, .08f, .485f, .92f, .489f, Edge);
            Text("ExistingAssessmentText", access, .08f, .39f, .92f, .472f,
                "Abrir una evaluación existente", 26, titleFont);
            var id = Input("AssessmentIDInput", access, .08f, .276f, .92f, .378f, "Introduce el AssessmentID");
            Button("BackToProfilesButton", access, .08f, .07f, .43f, .17f,
                "Volver a perfiles", controller.RequestRoleSelection, Surface);
            Button("OpenAssessmentButton", access, .55f, .07f, .92f, .17f,
                "Abrir evaluación", controller.OpenAssessment, Primary);
            var feedback = Text("FeedbackText", access, .08f, .176f, .92f, .268f, "", 20, bodyFont, true);

            var confirmation = Card("ConfirmationCard", panel, .255f, .24f, .745f, .76f);
            Text("TitleText", confirmation, .08f, .74f, .92f, .9f, "Assessment creado", 46, titleFont);
            Text("ShareInstructionsText", confirmation, .08f, .54f, .92f, .735f,
                "Guarda este ID y compártelo con el jefe. Ambos lo usarán para acceder a esta evaluación.",
                25, bodyFont, true);
            var confirmed = Input("GeneratedID", confirmation, .08f, .365f, .92f, .51f, "");
            confirmed.readOnly = true;
            var copyFeedback = Text("CopyFeedbackText", confirmation, .08f, .26f, .92f, .355f, "", 20, bodyFont, true);
            Button("CopyIDButton", confirmation, .08f, .09f, .43f, .22f, "Copiar ID", controller.CopyID, Surface);
            Button("ContinueButton", confirmation, .55f, .09f, .92f, .22f, "Continuar", controller.ContinueToMenu, Primary);

            var dialog = Box("AssessmentDraftDialog", canvas, 0, 0, 1, 1, new Color(0, 0, 0, .79f), true);
            var draftCard = Card("DraftCard", dialog, .23f, .325f, .77f, .675f);
            Text("TitleText", draftCard, .07f, .705f, .93f, .9f, "Revisa los cambios", 40, titleFont);
            var draftFeedback = Text("DraftFeedbackText", draftCard, .07f, .335f, .93f, .69f, "", 24, bodyFont, true);
            var cancel = Button("CancelButton", draftCard, .07f, .1f, .29f, .285f,
                "Cancelar", controller.CancelDraftChange, Surface);
            var discard = Button("DiscardButton", draftCard, .31f, .1f, .607f, .285f,
                "Descartar cambios", controller.DiscardDraftChanges, Surface);
            var save = Button("SaveButton", draftCard, .627f, .1f, .93f, .285f,
                "Guardar y continuar", controller.SaveDraftChanges, Primary);

            var change = Button("ChangeAssessmentButton", (RectTransform)secondary, 0, 0, 1, 1,
                "Cambiar de assessment", controller.RequestAssessmentChange, Surface);
            var element = change.gameObject.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = 60;

            References(controller,
                ("session", session), ("permissions", permissions), ("assessmentManager", assessmentManager),
                ("assessmentUI", assessmentUI), ("plan", plan), ("development", development), ("comparison", comparison),
                ("privacy", privacy), ("roles", roles), ("menu", menu), ("menuRoles", menuRoles),
                ("accessPanel", panel.gameObject), ("accessCard", access.gameObject), ("confirmationCard", confirmation.gameObject),
                ("createButton", create.gameObject), ("input", id), ("description", description), ("feedback", feedback),
                ("confirmedID", confirmed), ("confirmationFeedback", copyFeedback), ("draftDialog", dialog.gameObject),
                ("draftFeedback", draftFeedback), ("cancelDraftButton", cancel), ("discardDraftButton", discard), ("saveDraftButton", save));
            References(roles, ("assessmentAccess", controller));
            References(menu, ("assessmentAccess", controller));
            References(menuRoles, ("changeAssessmentButton", change));

            panel.gameObject.SetActive(false);
            confirmation.gameObject.SetActive(false);
            dialog.gameObject.SetActive(false);
            save.gameObject.SetActive(false);
            change.gameObject.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = panel.gameObject;
            Undo.CollapseUndoOperations(group);
            Debug.Log("Acceso a evaluaciones creado y conectado. SampleScene sigue sin guardar.");
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }
    }

    [MenuItem("El Espejo/Vista previa de acceso")]
    private static void Preview()
    {
        if (previewAccess != null)
            return;

        var canvas = SceneManager.GetActiveScene().GetRootGameObjects().Single(go => go.name == "MainCanvas");
        previewMenu = canvas.transform.Find("MainMenuPanel").gameObject;
        previewAccess = canvas.transform.Find("AssessmentAccessPanel").gameObject;
        previewMenuActive = previewMenu.activeSelf;
        previewMenu.SetActive(false);
        previewAccess.SetActive(true);
        Canvas.ForceUpdateCanvases();
    }

    [MenuItem("El Espejo/Vista previa de confirmación")]
    private static void PreviewConfirmation()
    {
        Preview();
        var card = previewAccess.transform.Find("ConfirmationCard");
        previewAccess.transform.Find("AccessCard").gameObject.SetActive(false);
        card.Find("GeneratedID").GetComponent<TMP_InputField>()
            .SetTextWithoutNotify("00000000-0000-0000-0000-000000000000");
        card.gameObject.SetActive(true);
        Canvas.ForceUpdateCanvases();
    }

    [MenuItem("El Espejo/Vista previa de borrador")]
    private static void PreviewDraft()
    {
        Preview();
        var root = previewAccess.transform.parent.Find("AssessmentDraftDialog");
        previewDialog = root.gameObject;
        root.Find("DraftCard/DraftFeedbackText").GetComponent<TMP_Text>().text =
            "Hay cambios de desarrollo sin guardar. Cancela para volver a ellos o confirma que quieres descartarlos.";
        previewDialog.SetActive(true);
        Canvas.ForceUpdateCanvases();
    }

    [MenuItem("El Espejo/Finalizar vista previa")]
    private static void EndPreview()
    {
        if (previewAccess != null)
        {
            var card = previewAccess.transform.Find("ConfirmationCard");
            card.Find("GeneratedID").GetComponent<TMP_InputField>().SetTextWithoutNotify("");
            card.gameObject.SetActive(false);
            previewAccess.transform.Find("AccessCard").gameObject.SetActive(true);
            previewAccess.SetActive(false);
        }
        if (previewDialog != null)
        {
            previewDialog.transform.Find("DraftCard/DraftFeedbackText").GetComponent<TMP_Text>().text = "";
            previewDialog.SetActive(false);
        }
        if (previewMenu != null) previewMenu.SetActive(previewMenuActive);
        previewAccess = null;
        previewDialog = null;
        previewMenu = null;
    }

    [MenuItem("El Espejo/Verificar referencias de acceso")]
    private static void Verify()
    {
        var controller = SceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<AssessmentAccessUIController>(true)).Single();
        using var serialized = new SerializedObject(controller);
        using var property = serialized.GetIterator();
        int referenceCount = 0;
        bool visitChildren = true;
        while (property.NextVisible(visitChildren))
        {
            visitChildren = false;
            if (property.propertyType != SerializedPropertyType.ObjectReference || property.name == "m_Script")
                continue;
            if (property.objectReferenceValue == null)
                throw new InvalidOperationException("Falta la referencia " + property.name);
            referenceCount++;
        }
        Selection.activeObject = controller;
        Debug.Log($"{referenceCount} referencias del controlador de acceso conectadas.");
    }

    private static Color Hex(string hex)
    {
        if (!ColorUtility.TryParseHtmlString(hex, out Color color))
            throw new ArgumentException(hex);
        return color;
    }

    private static TMP_FontAsset Font(string name)
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"Assets/Fonts/TMP/{name} SDF.asset");
        return font != null ? font : throw new InvalidOperationException("Falta la fuente " + name);
    }

    private static RectTransform Rect(string name, Transform parent, float x0, float y0, float x1, float y1)
    {
        var go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Crear " + name);
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(x0, y0);
        rect.anchorMax = new Vector2(x1, y1);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static RectTransform Box(string name, Transform parent, float x0, float y0, float x1, float y1,
        Color color, bool raycast = false)
    {
        var rect = Rect(name, parent, x0, y0, x1, y1);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = raycast;
        return rect;
    }

    private static RectTransform Card(string name, Transform parent, float x0, float y0, float x1, float y1)
    {
        var border = Box(name, parent, x0, y0, x1, y1, Edge);
        var surface = Box("Surface", border, 0, 0, 1, 1, Surface);
        surface.offsetMin = new Vector2(2, 2);
        surface.offsetMax = new Vector2(-2, -2);
        return border;
    }

    private static TextMeshProUGUI Text(string name, Transform parent, float x0, float y0, float x1, float y1,
        string value, float size, TMP_FontAsset font, bool secondary = false)
    {
        var label = Rect(name, parent, x0, y0, x1, y1).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.fontSharedMaterial = font.material;
        label.fontSize = size;
        label.color = secondary ? Muted : MainText;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;
        label.richText = false;
        label.text = value;
        return label;
    }

    private static Button Button(string name, RectTransform parent, float x0, float y0, float x1, float y1,
        string label, UnityAction action, Color color)
    {
        var rect = Box(name, parent, x0, y0, x1, y1, color, true);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        button.colors = new ColorBlock
        {
            normalColor = Color.white,
            highlightedColor = Hex("#C5E1FF"),
            pressedColor = Hex("#96AAC1"),
            selectedColor = Hex("#C5E1FF"),
            disabledColor = Hex("#75828F"),
            colorMultiplier = 1,
            fadeDuration = .12f
        };
        var text = Text("Label", rect, .04f, 0, .96f, 1, label, 23, buttonFont);
        text.alignment = TextAlignmentOptions.Center;
        UnityEventTools.AddPersistentListener(button.onClick, action);
        return button;
    }

    private static TMP_InputField Input(string name, Transform parent, float x0, float y0, float x1, float y1,
        string placeholder)
    {
        var rect = Box(name, parent, x0, y0, x1, y1, Edge, true);
        var area = Box("Text Area", rect, 0, 0, 1, 1, Background);
        area.offsetMin = new Vector2(2, 2);
        area.offsetMax = new Vector2(-2, -2);
        var viewport = Rect("Viewport", area, 0, 0, 1, 1);
        viewport.offsetMin = new Vector2(18, 5);
        viewport.offsetMax = new Vector2(-18, -5);
        viewport.gameObject.AddComponent<RectMask2D>();
        var text = Text("Text", viewport, 0, 0, 1, 1, "", 26, bodyFont);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        var hint = Text("Placeholder", viewport, 0, 0, 1, 1, placeholder, 24, bodyFont, true);
        var field = rect.gameObject.AddComponent<TMP_InputField>();
        field.targetGraphic = rect.GetComponent<Image>();
        field.textViewport = viewport;
        field.textComponent = text;
        field.placeholder = hint;
        field.lineType = TMP_InputField.LineType.SingleLine;
        field.characterLimit = 242;
        field.richText = false;
        return field;
    }

    private static void References(UnityEngine.Object target, params (string Field, UnityEngine.Object Value)[] pairs)
    {
        Undo.RecordObject(target, "Conectar referencias");
        using var data = new SerializedObject(target);
        foreach (var pair in pairs)
            data.FindProperty(pair.Field).objectReferenceValue = pair.Value;
        data.ApplyModifiedProperties();
    }
}
