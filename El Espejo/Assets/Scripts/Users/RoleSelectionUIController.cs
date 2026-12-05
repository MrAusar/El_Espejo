using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RoleSelectionUIController : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private UserSessionManager sessionManager;

    [Header("Panels")]
    [SerializeField]
    private GameObject roleSelectionPanel;

    [SerializeField]
    private GameObject mainMenuPanel;
    [SerializeField] private AssessmentAccessUIController assessmentAccess;

    [Header("Buttons")]
    [SerializeField]
    private Button managerButton;

    [SerializeField]
    private Button bossButton;

    [SerializeField]
    private Button hrButton;

    [Header("Feedback")]
    [SerializeField]
    private TMP_Text feedbackText;

    public event Action<UserRole> OnRoleSelected;

    private void Awake()
    {
        if (managerButton != null)
            managerButton.onClick.AddListener(SelectManager);

        if (bossButton != null)
            bossButton.onClick.AddListener(SelectBoss);

        if (hrButton != null)
            hrButton.onClick.AddListener(SelectHR);
    }

    private void OnDestroy()
    {
        if (managerButton != null)
            managerButton.onClick.RemoveListener(SelectManager);

        if (bossButton != null)
            bossButton.onClick.RemoveListener(SelectBoss);

        if (hrButton != null)
            hrButton.onClick.RemoveListener(SelectHR);
    }

    public void OpenRoleSelection()
    {
        if (assessmentAccess != null)
            assessmentAccess.RequestRoleSelection();
        else
            Debug.LogError("Falta conectar el controlador de acceso a evaluaciones.");
    }

    internal void ShowRoleSelectionAfterClose()
    {
        if (roleSelectionPanel == null || sessionManager == null)
        {
            Debug.LogWarning( "Faltan referencias para cambiar de perfil.");
            return;
        }

        if (sessionManager.HasActiveSession)
        {
            sessionManager.EndSession();
        }

        if (feedbackText != null)
            feedbackText.text = "";

        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(false);

        roleSelectionPanel.SetActive(true);

        Debug.Log("Selector de perfiles abierto.");
    }
    private void SelectManager()
    {
        SelectRole(UserRole.Manager);
    }

    private void SelectBoss()
    {
        SelectRole(UserRole.Boss);
    }

    private void SelectHR()
    {
        SelectRole(UserRole.HR);
    }

    private void SelectRole(UserRole role)
    {
        if (assessmentAccess == null || sessionManager == null ||
            sessionManager.HasActiveSession || (role != UserRole.Manager && role != UserRole.Boss))
        {
            if (feedbackText != null)
                feedbackText.text = "No se pudo iniciar el perfil seleccionado.";
            return;
        }

        bool started = sessionManager.StartSession(role);

        if (!started)
        {
            if (feedbackText != null)
                feedbackText.text =
                    "No se pudo iniciar la sesión.";

            return;
        }

        if (feedbackText != null)
            feedbackText.text = "";

        roleSelectionPanel.SetActive(false);

        assessmentAccess.ShowForCurrentRole();

        OnRoleSelected?.Invoke(role);
    }
}
