using UnityEngine;
using UnityEngine.XR.Hands;
using System.Collections.Generic;

[RequireComponent(typeof(XRHandSkeletonDriver))]
public class AdvancedHandBlender : MonoBehaviour
{
    [Header("SETUP INSTRUCTIONS")]
    [Header("1. Attach this script to your BLENDED hand GameObject")]
    [Header("2. Set the path to find your local hand (auto-finds at runtime)")]
    [Header("3. Drag your FOREIGN hand's XRHandSkeletonDriver below")]
    [Space(10)]
    
    [Header("Local Hand Auto-Find (Runtime)")]
    [SerializeField] string m_LocalHandPath = "RightHand(Clone)";  // Change to "LeftHand(Clone)" for left hand
    
    [Header("Foreign Hand (DRAG FROM SCENE)")]
    [SerializeField] XRHandSkeletonDriver m_ForeignHandDriver;  // DRAG the foreign hand's XRHandSkeletonDriver here
    
    [Header("Blend Settings")]
    [Range(0, 1)]
    public float blendFactor = 0.5f;  // 0 = all local, 1 = all foreign
    
    [Header("Debug Info (Read Only)")]
    [SerializeField] bool m_LocalHandFound = false;
    [SerializeField] bool m_ForeignHandAssigned = false;
    [SerializeField] bool m_IsBlending = false;
    
    private XRHandSkeletonDriver blendedHandDriver;
    private XRHandTrackingEvents localHandEvents;
    
    private Dictionary<XRHandJointID, Pose> localJointPoses = new Dictionary<XRHandJointID, Pose>();
    private Dictionary<XRHandJointID, Pose> foreignJointPoses = new Dictionary<XRHandJointID, Pose>();
    private bool hasLocalData = false;
    private bool hasForeignData = false;
    
    private void Awake()
    {
        blendedHandDriver = GetComponent<XRHandSkeletonDriver>();
        Debug.Log($"✅ Blended hand driver found: {blendedHandDriver != null}");
        
        // CRITICAL: The blended hand's XRHandSkeletonDriver should have "Use XR Hand Tracking Events" UNCHECKED
        // This must be done manually in the inspector since the property isn't accessible via script
        Debug.LogWarning("⚠️ IMPORTANT: Make sure to UNCHECK 'Use XR Hand Tracking Events' on the blended hand's XRHandSkeletonDriver component!");
    }
    
    private void Start()
    {
        TryFindLocalHand();
        CheckForeignHandAssignment();
    }
    
    private void Update()
    {
        // Keep trying to find local hand until successful
        if (!m_LocalHandFound)
        {
            TryFindLocalHand();
        }
        
        // Update debug info
        m_ForeignHandAssigned = (m_ForeignHandDriver != null);
        m_IsBlending = (hasLocalData && hasForeignData);
    }
    
    private void CheckForeignHandAssignment()
    {
        if (m_ForeignHandDriver == null)
        {
            Debug.LogWarning("⚠️ SETUP NEEDED: Drag your Foreign Hand's XRHandSkeletonDriver to the inspector!");
        }
        else
        {
            Debug.Log($"✅ Foreign hand driver assigned: {m_ForeignHandDriver.name}");
        }
    }
    
    private void TryFindLocalHand()
    {
        // Skip if already found
        if (m_LocalHandFound) return;
        
        // Look for Hand Visualizer
        GameObject handVisualizer = GameObject.Find("Hand Visualizer");
        if (handVisualizer == null)
        {
            Debug.Log("⏳ Hand Visualizer not found, retrying...");
            return;
        }
        
        Debug.Log($"🔍 Hand Visualizer found! Looking for local hand: {m_LocalHandPath}");
        
        // Find local hand using the path
        Transform localHandTransform = handVisualizer.transform.Find(m_LocalHandPath);
        if (localHandTransform != null)
        {
            Debug.Log($"✅ Found hand transform: {localHandTransform.name}");
            
            if (localHandEvents == null)
            {
                localHandEvents = localHandTransform.GetComponent<XRHandTrackingEvents>();
                if (localHandEvents != null)
                {
                    Debug.Log($"✅ SUCCESS: Found local hand tracking events at: {m_LocalHandPath}");
                    localHandEvents.jointsUpdated.AddListener(OnLocalJointsUpdated);
                    m_LocalHandFound = true;
                }
                else
                {
                    Debug.LogWarning($"❌ XRHandTrackingEvents component not found on {m_LocalHandPath}");
                }
            }
        }
        else
        {
            Debug.LogWarning($"❌ Could not find hand transform: {m_LocalHandPath} under Hand Visualizer");
            
            // List all children to help debug
            Debug.Log("📋 Available children under Hand Visualizer:");
            for (int i = 0; i < handVisualizer.transform.childCount; i++)
            {
                Debug.Log($"  - {handVisualizer.transform.GetChild(i).name}");
            }
        }
    }

    private void OnEnable()
    {
        if (localHandEvents != null)
        {
            localHandEvents.jointsUpdated.AddListener(OnLocalJointsUpdated);
        }
    }
    
    private void OnDisable()
    {
        if (localHandEvents != null)
        {
            localHandEvents.jointsUpdated.RemoveListener(OnLocalJointsUpdated);
        }
    }
    
    private void OnLocalJointsUpdated(XRHandJointsUpdatedEventArgs args)
    {
        Debug.Log($"📱 Local joints updated! Processing hand data...");
        
        // Store local hand joint poses
        int validJoints = 0;
        foreach (var jointID in System.Enum.GetValues(typeof(XRHandJointID)))
        {
            XRHandJointID id = (XRHandJointID)jointID;
            if (id == XRHandJointID.Invalid || id == XRHandJointID.EndMarker) continue;
            
            var joint = args.hand.GetJoint(id);
            if (joint.trackingState != XRHandJointTrackingState.None && joint.TryGetPose(out Pose pose))
            {
                localJointPoses[id] = pose;
                validJoints++;
            }
        }
        
        Debug.Log($"📊 Stored {validJoints} valid local joint poses");
        hasLocalData = true;
        UpdateForeignJointsFromDriver();
        BlendHands();
    }

    private void UpdateForeignJointsFromDriver()
    {
        if (m_ForeignHandDriver == null) 
        {
            Debug.LogWarning("⚠️ Foreign hand driver is not assigned!");
            return;
        }
        
        Debug.Log($"🔄 Updating foreign joints from driver: {m_ForeignHandDriver.name}");
        
        foreignJointPoses.Clear();
        
        // Extract poses from foreign hand skeleton driver
        int validForeignJoints = 0;
        foreach (var jointRef in m_ForeignHandDriver.jointTransformReferences)
        {
            if (jointRef.jointTransform != null)
            {
                Pose pose = new Pose(jointRef.jointTransform.position, jointRef.jointTransform.rotation);
                foreignJointPoses[jointRef.xrHandJointID] = pose;
                validForeignJoints++;
            }
        }
        
        hasForeignData = foreignJointPoses.Count > 0;
        Debug.Log($"📊 Extracted {validForeignJoints} foreign joint poses. Has foreign data: {hasForeignData}");
    }

    private void BlendHands()
    {
        if (!hasLocalData)
        {
            Debug.LogWarning("⚠️ No local hand data for blending");
            return;
        }
        
        if (!hasForeignData)
        {
            Debug.LogWarning("⚠️ No foreign hand data for blending");
            return;
        }
        
        if (blendedHandDriver == null)
        {
            Debug.LogError("❌ Blended hand driver is null!");
            return;
        }
        
        Debug.Log($"🎨 Blending hands with factor: {blendFactor}");
        
        int blendedJoints = 0;
        // Blend joints and apply to skeleton driver
        foreach (var jointRef in blendedHandDriver.jointTransformReferences)
        {
            if (jointRef.jointTransform == null) continue;
            
            XRHandJointID jointID = jointRef.xrHandJointID;
            
            if (localJointPoses.ContainsKey(jointID) && foreignJointPoses.ContainsKey(jointID))
            {
                var localPose = localJointPoses[jointID];
                var foreignPose = foreignJointPoses[jointID];
                
                // Blend position and rotation
                Vector3 blendedPosition = Vector3.Lerp(localPose.position, foreignPose.position, blendFactor);
                Quaternion blendedRotation = Quaternion.Slerp(localPose.rotation, foreignPose.rotation, blendFactor);
                
                // Apply to joint transform
                jointRef.jointTransform.position = blendedPosition;
                jointRef.jointTransform.rotation = blendedRotation;
                blendedJoints++;
            }
            else if (localJointPoses.ContainsKey(jointID))
            {
                // Use local pose if no foreign data
                var localPose = localJointPoses[jointID];
                jointRef.jointTransform.position = localPose.position;
                jointRef.jointTransform.rotation = localPose.rotation;
                blendedJoints++;
            }
        }
        
        Debug.Log($"✅ Successfully blended {blendedJoints} joints");
        
        // Update root transform if available
        if (blendedHandDriver.rootTransform != null && 
            localJointPoses.ContainsKey(XRHandJointID.Wrist) && 
            foreignJointPoses.ContainsKey(XRHandJointID.Wrist))
        {
            var localWrist = localJointPoses[XRHandJointID.Wrist];
            var foreignWrist = foreignJointPoses[XRHandJointID.Wrist];
            
            blendedHandDriver.rootTransform.position = Vector3.Lerp(localWrist.position, foreignWrist.position, blendFactor);
            blendedHandDriver.rootTransform.rotation = Quaternion.Slerp(localWrist.rotation, foreignWrist.rotation, blendFactor);
            
            Debug.Log("✅ Updated root transform");
        }
    }
    
    // Context menu helpers for testing
    [ContextMenu("Find Local Hand Now")]
    public void ManualFindLocalHand()
    {
        m_LocalHandFound = false;
        localHandEvents = null;
        TryFindLocalHand();
    }
}