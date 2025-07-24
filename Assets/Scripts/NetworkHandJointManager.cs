using UnityEngine;
using TMPro;
using UnityEngine.UI;
using VRHands.CoEmb;

/// <summary>
/// Manager script that sets up the networking and hand joint data synchronization
/// Supports both legacy controller sync and new hand joint sync
/// </summary>
public class NetworkHandJointManager : MonoBehaviour
{
    [Header("Network Components")]
    [SerializeField] private EnhancedServerBehaviour m_ServerBehaviour;
    [SerializeField] private EnhancedClientBehaviour m_ClientBehaviour;

    [Header("Data Sync Components")]
    [SerializeField] private DataSync m_LegacyDataSync;
    [SerializeField] private HandJointDataSync m_HandJointDataSync;

    [Header("UI References")]
    [SerializeField] private TMP_Text m_StatusText;
    [SerializeField] private TMP_Text m_ServerAddressText;
    [SerializeField] private TMP_InputField m_IPMask;
    [SerializeField] private Button m_TeacherButton;
    [SerializeField] private Button m_StudentButton;
    [SerializeField] private Button m_ConnectButton;
    [SerializeField] private Toggle m_UseHandJointSyncToggle;

    [Header("Network Settings")]
    [SerializeField] private string m_ServerMessage = "VR_Hand_CoEmb_Server";
    [SerializeField] private ushort m_BroadcastPort = 8888;  // Changed to lower, more reliable port
    [SerializeField] private ushort m_ServerPort = 7777;     // Changed to common Unity networking port
    [SerializeField] private bool m_UseHandJointSync = true;

    [Header("Debug")]
    [SerializeField] private bool m_EnableDebugLogging = true;

    private bool m_IsInitialized = false;

    void Start()
    {
        SetupUI();
        
        if (m_EnableDebugLogging)
            Debug.Log("[NetworkHandJointManager] Manager started");
    }

    /// <summary>
    /// Setup UI event handlers
    /// </summary>
    private void SetupUI()
    {
        if (m_TeacherButton != null)
            m_TeacherButton.onClick.AddListener(StartAsTeacher);
        
        if (m_StudentButton != null)
            m_StudentButton.onClick.AddListener(StartAsStudent);

        if (m_UseHandJointSyncToggle != null)
        {
            m_UseHandJointSyncToggle.isOn = m_UseHandJointSync;
            m_UseHandJointSyncToggle.onValueChanged.AddListener(OnSyncModeToggle);
        }

        // Initially disable some UI elements
        if (m_ConnectButton != null)
            m_ConnectButton.gameObject.SetActive(false);
        if (m_IPMask != null)
            m_IPMask.gameObject.SetActive(false);
    }

    /// <summary>
    /// Handle sync mode toggle
    /// </summary>
    private void OnSyncModeToggle(bool useHandJointSync)
    {
        m_UseHandJointSync = useHandJointSync;
        
        if (m_EnableDebugLogging)
            Debug.Log($"[NetworkHandJointManager] Sync mode changed to: {(m_UseHandJointSync ? "Hand Joint" : "Legacy")}");

        // Update existing components if already initialized
        if (m_IsInitialized)
        {
            if (m_ServerBehaviour != null)
                m_ServerBehaviour.ToggleSyncMode();
            if (m_ClientBehaviour != null)
                m_ClientBehaviour.ToggleSyncMode();
        }
    }

    /// <summary>
    /// Start as teacher (server)
    /// </summary>
    public void StartAsTeacher()
    {
        if (m_IsInitialized)
            return;

        if (m_EnableDebugLogging)
            Debug.Log($"[NetworkHandJointManager] Starting as Teacher on ports {m_ServerPort} (TCP) / {m_BroadcastPort} (UDP)");

        // Disable student controls
        if (m_StudentButton != null)
            m_StudentButton.interactable = false;
        if (m_TeacherButton != null)
            m_TeacherButton.interactable = false;

        // Initialize server
        if (m_ServerBehaviour != null)
        {
            try
            {
                m_ServerBehaviour.Initialize(
                    m_StatusText, 
                    m_ServerMessage, 
                    m_BroadcastPort, 
                    m_ServerPort, 
                    m_ServerAddressText,
                    m_LegacyDataSync,
                    m_HandJointDataSync,
                    m_UseHandJointSync
                );
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[NetworkHandJointManager] Failed to initialize server: {e.Message}");
                if (m_StatusText != null)
                    m_StatusText.text = $"[Teacher] Error: {e.Message}";
                return;
            }
        }
        else
        {
            Debug.LogError("[NetworkHandJointManager] ServerBehaviour not assigned!");
            return;
        }

        m_IsInitialized = true;

        if (m_EnableDebugLogging)
            Debug.Log("[NetworkHandJointManager] Teacher initialization complete");
    }

    /// <summary>
    /// Start as student (client)
    /// </summary>
    public void StartAsStudent()
    {
        if (m_IsInitialized)
            return;

        if (m_EnableDebugLogging)
            Debug.Log("[NetworkHandJointManager] Starting as Student");

        // Disable teacher controls, enable student controls
        if (m_TeacherButton != null)
            m_TeacherButton.interactable = false;
        if (m_StudentButton != null)
            m_StudentButton.interactable = false;
        if (m_ConnectButton != null)
            m_ConnectButton.gameObject.SetActive(true);
        if (m_IPMask != null)
            m_IPMask.gameObject.SetActive(true);

        // Initialize client
        if (m_ClientBehaviour != null)
        {
            m_ClientBehaviour.Initialize(
                m_StatusText,
                m_ServerMessage,
                m_BroadcastPort,
                m_ServerPort,
                m_IPMask,
                m_ConnectButton,
                m_LegacyDataSync,
                m_HandJointDataSync,
                m_UseHandJointSync
            );
        }
        else
        {
            Debug.LogError("[NetworkHandJointManager] ClientBehaviour not assigned!");
            return;
        }

        m_IsInitialized = true;

        if (m_EnableDebugLogging)
            Debug.Log("[NetworkHandJointManager] Student initialization complete");
    }

    /// <summary>
    /// Get comprehensive debug information
    /// </summary>
    public string GetDebugInfo()
    {
        string baseInfo = $"Initialized: {m_IsInitialized}, SyncMode: {(m_UseHandJointSync ? "HandJoint" : "Legacy")}";
        
        if (m_ServerBehaviour != null)
            baseInfo += $", Server: {m_ServerBehaviour.GetDebugInfo()}";
        
        if (m_ClientBehaviour != null)
            baseInfo += $", Client: {m_ClientBehaviour.GetDebugInfo()}";

        return baseInfo;
    }

    #region Editor Utilities
#if UNITY_EDITOR
    [ContextMenu("Log Manager Status")]
    private void LogManagerStatusEditor()
    {
        Debug.Log($"[NetworkHandJointManager] {GetDebugInfo()}");
    }

    [ContextMenu("Reset Manager")]
    private void ResetManagerEditor()
    {
        m_IsInitialized = false;
        
        if (m_TeacherButton != null)
            m_TeacherButton.interactable = true;
        if (m_StudentButton != null)
            m_StudentButton.interactable = true;
        if (m_ConnectButton != null)
            m_ConnectButton.gameObject.SetActive(false);
        if (m_IPMask != null)
            m_IPMask.gameObject.SetActive(false);

        Debug.Log("[NetworkHandJointManager] Manager reset");
    }

    [ContextMenu("Test Hand Joint Sync")]
    private void TestHandJointSyncEditor()
    {
        if (m_HandJointDataSync != null)
        {
            Debug.Log($"[NetworkHandJointManager] HandJointDataSync Status: {m_HandJointDataSync.GetDebugInfo()}");
        }
        else
        {
            Debug.LogWarning("[NetworkHandJointManager] HandJointDataSync not assigned");
        }
    }
#endif
    #endregion
}
