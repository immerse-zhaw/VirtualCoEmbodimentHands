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
    
    [Header("Hand Visuals (Auto-populated from HandDataSync)")]
    [SerializeField] GameObject m_LocalLeftHand;
    [SerializeField] GameObject m_LocalRightHand;
    [SerializeField] GameObject m_BlendedLeftHand;
    [SerializeField] GameObject m_BlendedRightHand;
    [SerializeField] GameObject m_ForeignLeftHand;
    [SerializeField] GameObject m_ForeignRightHand;
    
    [Header("Network Settings")]
    [SerializeField] string m_ServerMessage = "SERVER_IP";
    [SerializeField] ushort m_BroadcastPort = 8888;
    [SerializeField] ushort m_ServerPort = 7777;

    private void Start()
    {
        m_TeacherButton.onClick.AddListener(StartTeacher);
        m_StudentButton.onClick.AddListener(StartStudent);
        
        // Auto-populate hand objects from HandJointDataSync
        PopulateHandObjectsFromDataSync();
    }
    
    /// <summary>
    /// Automatically populate hand object references from the HandJointDataSync component
    /// </summary>
    private void PopulateHandObjectsFromDataSync()
    {
        if (m_HandDataSync == null)
        {
            Debug.LogWarning("[RoleSelector] HandJointDataSync not assigned. Hand visibility control will not work.");
            return;
        }
        
        Debug.Log("[RoleSelector] Starting hand object population...");
        
        // Wait for HandJointDataSync to initialize and find hand objects
        StartCoroutine(WaitForHandDataSyncInitialization());
    }
    
    private System.Collections.IEnumerator WaitForHandDataSyncInitialization()
    {
        // Keep retrying until hand objects are actually populated
        int maxRetries = 300; // 5 seconds at 60fps
        int retryCount = 0;
        
        while (retryCount < maxRetries)
        {
            Debug.Log($"[RoleSelector] Attempting to populate hand objects... (attempt {retryCount + 1}/{maxRetries})");
            
            // Try to get the hand objects
            var leftHands = m_HandDataSync.GetLeftHandObjects();
            var rightHands = m_HandDataSync.GetRightHandObjects();
            
            // Check if we actually got some hand objects
            bool hasAnyHandObjects = leftHands.local != null || leftHands.foreign != null || leftHands.blended != null ||
                                   rightHands.local != null || rightHands.foreign != null || rightHands.blended != null;
            
            if (hasAnyHandObjects)
            {
                // Successfully found hand objects, populate them
                PopulateHandObjectReferences(leftHands, rightHands);
                Debug.Log("[RoleSelector] Hand objects successfully populated!");
                yield break; // Exit the coroutine
            }
            
            // Wait and try again
            yield return new WaitForSeconds(0.1f); // Check every 100ms
            retryCount++;
        }
        
        // If we get here, we failed to populate after all retries
        Debug.LogWarning("[RoleSelector] Failed to populate hand objects after maximum retries. Hand visibility control may not work properly.");
    }
    
    private void PopulateHandObjectReferences()
    {
        // Get hand objects from HandJointDataSync
        var leftHands = m_HandDataSync.GetLeftHandObjects();
        var rightHands = m_HandDataSync.GetRightHandObjects();
        PopulateHandObjectReferences(leftHands, rightHands);
    }
    
    private void PopulateHandObjectReferences((GameObject local, GameObject foreign, GameObject blended) leftHands, 
                                            (GameObject local, GameObject foreign, GameObject blended) rightHands)
    {
        Debug.Log("[RoleSelector] Populating hand object references...");
        
        // Populate the references
        m_LocalLeftHand = leftHands.local;
        m_LocalRightHand = rightHands.local;
        m_ForeignLeftHand = leftHands.foreign;
        m_ForeignRightHand = rightHands.foreign;
        m_BlendedLeftHand = leftHands.blended;
        m_BlendedRightHand = rightHands.blended;
        
        Debug.Log($"[RoleSelector] Hand object population complete:");
        Debug.Log($"  Local Left: {(m_LocalLeftHand != null ? m_LocalLeftHand.name : "NULL")}");
        Debug.Log($"  Local Right: {(m_LocalRightHand != null ? m_LocalRightHand.name : "NULL")}");
        Debug.Log($"  Foreign Left: {(m_ForeignLeftHand != null ? m_ForeignLeftHand.name : "NULL")}");
        Debug.Log($"  Foreign Right: {(m_ForeignRightHand != null ? m_ForeignRightHand.name : "NULL")}");
        Debug.Log($"  Blended Left: {(m_BlendedLeftHand != null ? m_BlendedLeftHand.name : "NULL")}");
        Debug.Log($"  Blended Right: {(m_BlendedRightHand != null ? m_BlendedRightHand.name : "NULL")}");
        
        // Force inspector update in editor
        #if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
        #endif
    }

    /// <summary>
    /// Manually refresh hand object references from HandJointDataSync
    /// </summary>
    [ContextMenu("Refresh Hand Objects")]
    public void RefreshHandObjects()
    {
        PopulateHandObjectReferences();
    }
    
    /// <summary>
    /// Debug method to check current state
    /// </summary>
    [ContextMenu("Debug Current State")]
    public void DebugCurrentState()
    {
        Debug.Log("[RoleSelector] === CURRENT STATE ===");
        Debug.Log($"  HandJointDataSync: {(m_HandDataSync != null ? m_HandDataSync.name : "NULL")}");
        Debug.Log($"  HandJointDataSync Ready: {(m_HandDataSync != null ? m_HandDataSync.IsSystemReady() : false)}");
        Debug.Log($"  Local Left Hand: {(m_LocalLeftHand != null ? m_LocalLeftHand.name : "NULL")}");
        Debug.Log($"  Local Right Hand: {(m_LocalRightHand != null ? m_LocalRightHand.name : "NULL")}");
        Debug.Log($"  Foreign Left Hand: {(m_ForeignLeftHand != null ? m_ForeignLeftHand.name : "NULL")}");
        Debug.Log($"  Foreign Right Hand: {(m_ForeignRightHand != null ? m_ForeignRightHand.name : "NULL")}");
        Debug.Log($"  Blended Left Hand: {(m_BlendedLeftHand != null ? m_BlendedLeftHand.name : "NULL")}");
        Debug.Log($"  Blended Right Hand: {(m_BlendedRightHand != null ? m_BlendedRightHand.name : "NULL")}");
        
        if (m_HandDataSync != null)
        {
            Debug.Log($"  HandJointDataSync Debug Info: {m_HandDataSync.GetDebugInfo()}");
        }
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
        m_RatioSlider.gameObject.SetActive(true);
        m_RatioSlider.interactable = true;
        
        m_HandDataSync.SetTeacher();

        // Teacher sees: LOCAL + BLENDED + FOREIGN (to see student's hands too)
        if (m_LocalLeftHand != null) m_LocalLeftHand.SetActive(true);
        if (m_LocalRightHand != null) m_LocalRightHand.SetActive(true);
        if (m_BlendedLeftHand != null) m_BlendedLeftHand.SetActive(true);
        if (m_BlendedRightHand != null) m_BlendedRightHand.SetActive(true);
        if (m_ForeignLeftHand != null) m_ForeignLeftHand.SetActive(true);
        if (m_ForeignRightHand != null) m_ForeignRightHand.SetActive(true);

        var server = gameObject.AddComponent<ServerBehaviour>();
        server.Initialize(m_StatusText, m_HandDataSync, m_ServerMessage, m_BroadcastPort, m_ServerPort, m_ServerAddressText);
    }
}