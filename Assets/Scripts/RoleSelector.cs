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
    [SerializeField] Slider m_HeightAdjustmentSlider;
    [SerializeField] TMP_InputField m_IPMask;
    [SerializeField] Button m_ConnectButton;
    
    [Header("Controller Visuals")]
    [SerializeField] GameObject m_LocalLeftController;
    [SerializeField] GameObject m_LocalRightController;
    [SerializeField] GameObject m_BlendLeftController;
    [SerializeField] GameObject m_BlendRightController;
    [SerializeField] GameObject m_ForeignLeftController;
    [SerializeField] GameObject m_ForeignRightController;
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
        
        // Student cannot control ratio (teacher-controlled) but can adjust height for their own view
        m_RatioSlider.gameObject.SetActive(false);
        if (m_HeightAdjustmentSlider != null) 
        {
            m_HeightAdjustmentSlider.gameObject.SetActive(true);
            m_HeightAdjustmentSlider.interactable = true;
        }
        
        m_DataSync.SetStudent();
        
        // Student sees: BLEND (averaged) + FOREIGN (teacher's hands)
        if (m_LocalLeftController != null) m_LocalLeftController.SetActive(false);
        if (m_LocalRightController != null) m_LocalRightController.SetActive(false);
        if (m_BlendLeftController != null) m_BlendLeftController.SetActive(true);
        if (m_BlendRightController != null) m_BlendRightController.SetActive(true);
        if (m_ForeignLeftController != null) m_ForeignLeftController.SetActive(true);
        if (m_ForeignRightController != null) m_ForeignRightController.SetActive(true);

        var client = gameObject.AddComponent<ClientBehaviour>();
        client.Initialize(m_StatusText, m_DataSync, m_ServerMessage, m_BroadcastPort, m_ServerPort, m_IPMask, m_ConnectButton);
    }

    private void StartTeacher()
    {
        m_TeacherButton.gameObject.SetActive(false);
        m_StudentButton.gameObject.SetActive(false);
        
        // Teacher controls both ratio and height adjustment
        m_RatioSlider.gameObject.SetActive(true);
        m_RatioSlider.interactable = true;
        if (m_HeightAdjustmentSlider != null) 
        {
            m_HeightAdjustmentSlider.gameObject.SetActive(true);
            m_HeightAdjustmentSlider.interactable = true;
        }
        
        m_ServerAddressText.gameObject.SetActive(true);
        
        m_DataSync.SetTeacher();

        // Teacher sees: LOCAL (their natural hands) + BLEND (their own blended hands controlled by slider)
        if (m_LocalLeftController != null) m_LocalLeftController.SetActive(true);
        if (m_LocalRightController != null) m_LocalRightController.SetActive(true);
        if (m_BlendLeftController != null) m_BlendLeftController.SetActive(true);
        if (m_BlendRightController != null) m_BlendRightController.SetActive(true);
        if (m_ForeignLeftController != null) m_ForeignLeftController.SetActive(false);
        if (m_ForeignRightController != null) m_ForeignRightController.SetActive(false);

        var server = gameObject.AddComponent<ServerBehaviour>();
        server.Initialize(m_StatusText, m_DataSync, m_ServerMessage, m_BroadcastPort, m_ServerPort, m_ServerAddressText);
    }
}