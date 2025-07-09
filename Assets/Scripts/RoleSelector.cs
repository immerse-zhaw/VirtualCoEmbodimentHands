using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class RoleSelector : MonoBehaviour
{
    [SerializeField] Button m_TeacherButton;
    [SerializeField] Button m_StudentButton;
    [SerializeField] TMP_Text m_StatusText;
    [SerializeField] TMP_Text m_ServerAddressText;
    [SerializeField] DataSync m_DataSync;
    [SerializeField] Slider m_RatioSlider;
    [SerializeField] TMP_InputField m_IPMask;
    [SerializeField] Button m_ConnectButton;
    [SerializeField] GameObject m_LeftControllerVisual;
    [SerializeField] GameObject m_RightControllerVisual;
    [SerializeField] GameObject m_ForeignLeftControllerVisual;
    [SerializeField] GameObject m_ForeignRightControllerVisual;
    [SerializeField] string m_ServerMessage = "SERVER_IP";
    [SerializeField] ushort m_BroadcastPort = 8888;
    [SerializeField] ushort m_ServerPort = 7777;

    private void Start()
    {
        m_TeacherButton.onClick.AddListener(StartTeacher);
        m_StudentButton.onClick.AddListener(StartStudent);
    }

    private void StartStudent()
    {
        m_TeacherButton.gameObject.SetActive(false);
        m_StudentButton.gameObject.SetActive(false);
        m_RatioSlider.gameObject.SetActive(true);
        m_RatioSlider.interactable = true;
        
        // Activate controller visuals for student
        if (m_LeftControllerVisual != null) m_LeftControllerVisual.SetActive(true);
        if (m_RightControllerVisual != null) m_RightControllerVisual.SetActive(true);
        if (m_ForeignLeftControllerVisual != null) m_ForeignLeftControllerVisual.SetActive(true);
        if (m_ForeignRightControllerVisual != null) m_ForeignRightControllerVisual.SetActive(true);

        var client = gameObject.AddComponent<ClientBehaviour>();
        client.Initialize(m_StatusText, m_DataSync, m_ServerMessage, m_BroadcastPort, m_ServerPort, m_IPMask, m_ConnectButton);
    }

    private void StartTeacher()
    {
        m_TeacherButton.gameObject.SetActive(false);
        m_StudentButton.gameObject.SetActive(false);
        m_ServerAddressText.gameObject.SetActive(true);
        
        // Activate only native controller visuals for teacher
        if (m_LeftControllerVisual != null) m_LeftControllerVisual.SetActive(true);
        if (m_RightControllerVisual != null) m_RightControllerVisual.SetActive(true);

        m_DataSync.SetTeacher();

        var server = gameObject.AddComponent<ServerBehaviour>();
        server.Initialize(m_StatusText, m_DataSync, m_ServerMessage, m_BroadcastPort, m_ServerPort, m_ServerAddressText);
    }
}