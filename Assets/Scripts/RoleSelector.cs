using UnityEngine;
using UnityEngine.UI;
using TMPro;
using VRHands.CoEmb;

public class RoleSelector : MonoBehaviour
{
    [SerializeField] Button m_TeacherButton;
    [SerializeField] Button m_StudentButton;
    [SerializeField] TMP_Text m_StatusText;
    [SerializeField] TMP_Text m_ServerAddressText;
    [SerializeField] HandJointDataSync m_HandDataSync;
    [SerializeField] Slider m_RatioSlider;
    [SerializeField] TMP_InputField m_IPMask;
    [SerializeField] Button m_ConnectButton;
    
    [Header("Hand Visuals")]
    [SerializeField] GameObject m_LocalLeftHand;
    [SerializeField] GameObject m_LocalRightHand;
    [SerializeField] GameObject m_BlendedLeftHand;
    [SerializeField] GameObject m_BlendedRightHand;
    [SerializeField] GameObject m_ForeignLeftHand;
    [SerializeField] GameObject m_ForeignRightHand;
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
        
        m_HandDataSync.SetStudent();
        
        // Student sees: BLENDED (averaged) + FOREIGN (teacher's hands)
        if (m_LocalLeftHand != null) m_LocalLeftHand.SetActive(false);
        if (m_LocalRightHand != null) m_LocalRightHand.SetActive(false);
        if (m_BlendedLeftHand != null) m_BlendedLeftHand.SetActive(true);
        if (m_BlendedRightHand != null) m_BlendedRightHand.SetActive(true);
        if (m_ForeignLeftHand != null) m_ForeignLeftHand.SetActive(true);
        if (m_ForeignRightHand != null) m_ForeignRightHand.SetActive(true);

        var client = gameObject.AddComponent<ClientBehaviour>();
        client.Initialize(m_StatusText, m_HandDataSync, m_ServerMessage, m_BroadcastPort, m_ServerPort, m_IPMask, m_ConnectButton);
    }

    private void StartTeacher()
    {
        m_TeacherButton.gameObject.SetActive(false);
        m_StudentButton.gameObject.SetActive(false);
        m_ServerAddressText.gameObject.SetActive(true);
        
        m_HandDataSync.SetTeacher();

        // Teacher sees: LOCAL (their natural hands) only
        if (m_LocalLeftHand != null) m_LocalLeftHand.SetActive(true);
        if (m_LocalRightHand != null) m_LocalRightHand.SetActive(true);
        if (m_BlendedLeftHand != null) m_BlendedLeftHand.SetActive(false);
        if (m_BlendedRightHand != null) m_BlendedRightHand.SetActive(false);
        if (m_ForeignLeftHand != null) m_ForeignLeftHand.SetActive(false);
        if (m_ForeignRightHand != null) m_ForeignRightHand.SetActive(false);

        var server = gameObject.AddComponent<ServerBehaviour>();
        server.Initialize(m_StatusText, m_HandDataSync, m_ServerMessage, m_BroadcastPort, m_ServerPort, m_ServerAddressText);
    }
}