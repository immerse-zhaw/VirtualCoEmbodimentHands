using UnityEngine;
using Unity.Networking.Transport;
using UnityEngine.UI;
using UnityEngine.XR.Hands;
using System.Collections.Generic;

public class HandDataSync : MonoBehaviour
{
    [Header("Camera Reference")]
    [SerializeField] Transform m_CameraOffset; // Reference to Camera Offset from XR Rig

    [Header("Local Hand References (auto-assigned at runtime)")]
    [SerializeField] XRHandTrackingEvents m_LocalLeftHandTrackingEvents;
    [SerializeField] XRHandTrackingEvents m_LocalRightHandTrackingEvents;
    
    [Header("Auto-Find Settings")]
    [SerializeField] bool m_AutoFindLocalHands = true;
    [SerializeField] string m_LocalHandSearchTag = ""; // Optional: specify a tag to search for
    [SerializeField] Transform m_LocalHandSearchRoot; // Optional: specify root to search under (defaults to scene)

    [Header("Foreign Hand Components (XRHandTrackingEvents should be disabled)")]
    [SerializeField] XRHandSkeletonDriver m_ForeignLeftHandSkeletonDriver;
    [SerializeField] XRHandSkeletonDriver m_ForeignRightHandSkeletonDriver;
    [SerializeField] XRHandMeshController m_ForeignLeftHandMeshController;
    [SerializeField] XRHandMeshController m_ForeignRightHandMeshController;

    [Header("Blended Hand Components (XRHandTrackingEvents should be disabled)")]
    [SerializeField] XRHandSkeletonDriver m_BlendedLeftHandSkeletonDriver;
    [SerializeField] XRHandSkeletonDriver m_BlendedRightHandSkeletonDriver;
    [SerializeField] XRHandMeshController m_BlendedLeftHandMeshController;
    [SerializeField] XRHandMeshController m_BlendedRightHandMeshController;

    [Header("Hand Joint Tracking")]
    [SerializeField] List<XRHandJointID> m_TrackedJoints = new List<XRHandJointID>
    {
        XRHandJointID.Wrist,
        XRHandJointID.Palm,
        XRHandJointID.ThumbTip,
        XRHandJointID.IndexTip,
        XRHandJointID.MiddleTip,
        XRHandJointID.RingTip,
        XRHandJointID.LittleTip
    };

    [Header("Hand Offsets")]
    [SerializeField] Vector3 m_BlendedLeftHandOffset = Vector3.zero;
    [SerializeField] Vector3 m_BlendedRightHandOffset = Vector3.zero;
    [SerializeField] Vector3 m_ForeignLeftHandOffset = Vector3.zero;
    [SerializeField] Vector3 m_ForeignRightHandOffset = Vector3.zero;

    [Header("Hand Rotation Offsets")]
    [SerializeField] Vector3 m_BlendedLeftHandRotationOffset = Vector3.zero;
    [SerializeField] Vector3 m_BlendedRightHandRotationOffset = Vector3.zero;
    [SerializeField] Vector3 m_ForeignLeftHandRotationOffset = Vector3.zero;
    [SerializeField] Vector3 m_ForeignRightHandRotationOffset = Vector3.zero;

    [Header("UI Controls")]
    [SerializeField] Slider m_RatioSlider;
    [SerializeField] Slider m_HeightAdjustmentSlider;

    private bool m_IsTeacher = false;
    private XRHandSubsystem m_HandSubsystem;
    private bool m_LocalHandsFound = false;

    // Manual hand data for foreign and blended hands
    private Dictionary<XRHandJointID, Pose> m_ForeignLeftHandJoints = new Dictionary<XRHandJointID, Pose>();
    private Dictionary<XRHandJointID, Pose> m_ForeignRightHandJoints = new Dictionary<XRHandJointID, Pose>();
    private Dictionary<XRHandJointID, Pose> m_BlendedLeftHandJoints = new Dictionary<XRHandJointID, Pose>();
    private Dictionary<XRHandJointID, Pose> m_BlendedRightHandJoints = new Dictionary<XRHandJointID, Pose>();

    struct TimedHandJoint
    {
        public float timestamp;
        public Vector3 position;
        public Quaternion rotation;
        public bool isTracked;
    }

    struct TimedHandData
    {
        public float timestamp;
        public Dictionary<XRHandJointID, TimedHandJoint> joints;
    }

    private TimedHandData m_LastForeignLeftHand;
    private TimedHandData m_LastForeignRightHand;

    static readonly List<XRHandSubsystem> s_HandSubsystems = new List<XRHandSubsystem>();

    void Start()
    {
        // Initialize height adjustment slider if assigned
        if (m_HeightAdjustmentSlider != null)
        {
            m_HeightAdjustmentSlider.minValue = -0.2f;
            m_HeightAdjustmentSlider.maxValue = 0.2f;
            m_HeightAdjustmentSlider.value = 0f;
        }

        // Initialize hand data dictionaries
        m_LastForeignLeftHand.joints = new Dictionary<XRHandJointID, TimedHandJoint>();
        m_LastForeignRightHand.joints = new Dictionary<XRHandJointID, TimedHandJoint>();

        foreach (var jointID in m_TrackedJoints)
        {
            m_LastForeignLeftHand.joints[jointID] = new TimedHandJoint();
            m_LastForeignRightHand.joints[jointID] = new TimedHandJoint();
        }

        // Find and subscribe to hand subsystem
        TryGetHandSubsystem();

        // Try to find local hands immediately
        if (m_AutoFindLocalHands)
        {
            TryFindLocalHands();
        }

        // Disable XR tracking on foreign and blended hands
        DisableXRTrackingOnManagedHands();

        // Initialize joint pose dictionaries
        InitializeJointDictionaries();
    }

    void Update()
    {
        // Keep trying to find local hands until successful
        if (m_AutoFindLocalHands && !m_LocalHandsFound)
        {
            TryFindLocalHands();
        }

        if (m_IsTeacher)
        {
            UpdateTeacher();
        }
        else
        {
            UpdateStudent();
        }

        // Always update foreign and blended hands in LateUpdate timing
        // This ensures we override any XR tracking that might be affecting them
        if (!m_IsTeacher)
        {
            UpdateBlendedHandData();
            UpdateForeignHandData();
        }
    }

    void LateUpdate()
    {
        // Apply our manual hand data after all XR updates are complete
        // This ensures foreign/blended hands use our data, not XR tracking
        if (!m_IsTeacher)
        {
            ApplyJointDataToSkeletonDriver(m_ForeignLeftHandSkeletonDriver, m_ForeignLeftHandJoints);
            ApplyJointDataToSkeletonDriver(m_ForeignRightHandSkeletonDriver, m_ForeignRightHandJoints);
            ApplyJointDataToSkeletonDriver(m_BlendedLeftHandSkeletonDriver, m_BlendedLeftHandJoints);
            ApplyJointDataToSkeletonDriver(m_BlendedRightHandSkeletonDriver, m_BlendedRightHandJoints);
        }
    }

    void TryFindLocalHands()
    {
        // Skip if already found or auto-find is disabled
        if (m_LocalHandsFound || !m_AutoFindLocalHands)
            return;

        // Look for Hand Visualizer in the scene
        GameObject handVisualizer = GameObject.Find("Hand Visualizer");
        if (handVisualizer == null)
        {
            Debug.Log("Hand Visualizer not found, retrying...");
            return;
        }

        // Find LeftHand(Clone) and RightHand(Clone)
        Transform leftHandTransform = handVisualizer.transform.Find("LeftHand(Clone)");
        Transform rightHandTransform = handVisualizer.transform.Find("RightHand(Clone)");

        if (leftHandTransform != null && m_LocalLeftHandTrackingEvents == null)
        {
            m_LocalLeftHandTrackingEvents = leftHandTransform.GetComponent<XRHandTrackingEvents>();
            if (m_LocalLeftHandTrackingEvents != null)
            {
                Debug.Log("Auto-assigned Left Hand Tracking Events from LeftHand(Clone)");
            }
        }

        if (rightHandTransform != null && m_LocalRightHandTrackingEvents == null)
        {
            m_LocalRightHandTrackingEvents = rightHandTransform.GetComponent<XRHandTrackingEvents>();
            if (m_LocalRightHandTrackingEvents != null)
            {
                Debug.Log("Auto-assigned Right Hand Tracking Events from RightHand(Clone)");
            }
        }

        // Check if we found both hands
        if (m_LocalLeftHandTrackingEvents != null && m_LocalRightHandTrackingEvents != null)
        {
            m_LocalHandsFound = true;
            Debug.Log("Successfully found and assigned both local hand tracking events!");
        }
    }

    bool DetermineHandSide(XRHandTrackingEvents handTrackingEvents)
    {
        // This method is no longer needed since we're finding by specific names
        // But keeping it for potential future use
        string name = handTrackingEvents.gameObject.name.ToLower();
        return name.Contains("left");
    }

    // Manual assignment methods for inspector use
    [ContextMenu("Find Local Hands Now")]
    public void ManualFindLocalHands()
    {
        m_LocalHandsFound = false;
        m_LocalLeftHandTrackingEvents = null;
        m_LocalRightHandTrackingEvents = null;
        TryFindLocalHands();
    }

    [ContextMenu("Clear Local Hand Assignments")]
    public void ClearLocalHandAssignments()
    {
        m_LocalLeftHandTrackingEvents = null;
        m_LocalRightHandTrackingEvents = null;
        m_LocalHandsFound = false;
    }

    [ContextMenu("Test Foreign Hand Movement")]
    public void TestForeignHandMovement()
    {
        // Test method to move foreign hands to a specific position near the camera
        Vector3 testPosLeft = m_CameraOffset != null ? 
            m_CameraOffset.position + m_CameraOffset.forward * 0.4f + m_CameraOffset.right * -0.15f :
            new Vector3(-0.15f, 1.2f, 0.4f);
        Vector3 testPosRight = m_CameraOffset != null ? 
            m_CameraOffset.position + m_CameraOffset.forward * 0.4f + m_CameraOffset.right * 0.15f :
            new Vector3(0.15f, 1.2f, 0.4f);
        
        Quaternion testRot = Quaternion.identity;
        
        foreach (var jointID in m_TrackedJoints)
        {
            m_ForeignLeftHandJoints[jointID] = new Pose(testPosLeft, testRot);
            m_ForeignRightHandJoints[jointID] = new Pose(testPosRight, testRot);
        }
        
        Debug.Log($"Test: Moving foreign hands to {testPosLeft} and {testPosRight}");
    }

    void OnEnable()
    {
        TryGetHandSubsystem();
    }

    void OnDisable()
    {
        if (m_HandSubsystem != null)
        {
            m_HandSubsystem.updatedHands -= OnUpdatedHands;
            m_HandSubsystem = null;
        }
    }

    bool TryGetHandSubsystem()
    {
        SubsystemManager.GetSubsystems(s_HandSubsystems);
        for (int i = 0; i < s_HandSubsystems.Count; ++i)
        {
            var handSubsystem = s_HandSubsystems[i];
            if (handSubsystem.running)
            {
                if (m_HandSubsystem != handSubsystem)
                {
                    if (m_HandSubsystem != null)
                        m_HandSubsystem.updatedHands -= OnUpdatedHands;

                    m_HandSubsystem = handSubsystem;
                    m_HandSubsystem.updatedHands += OnUpdatedHands;
                }
                return true;
            }
        }
        return false;
    }

    void OnUpdatedHands(XRHandSubsystem subsystem, XRHandSubsystem.UpdateSuccessFlags updateSuccessFlags, XRHandSubsystem.UpdateType updateType)
    {
        // Only process real-time updates for better performance
        if (updateType == XRHandSubsystem.UpdateType.Dynamic)
        {
            // Update our internal hand data - actual application happens in LateUpdate
            if (!m_IsTeacher)
            {
                UpdateBlendedHandData();
                UpdateForeignHandData();
            }
        }
    }

    public void SetTeacher()
    {
        m_IsTeacher = true;
    }

    public void SetStudent()
    {
        m_IsTeacher = false;
    }

    public void ReadHandData(Unity.Collections.DataStreamReader stream)
    {
        // Read left hand data
        m_LastForeignLeftHand.timestamp = stream.ReadFloat();
        int leftJointCount = stream.ReadInt();
        
        for (int i = 0; i < leftJointCount; i++)
        {
            int jointIDInt = stream.ReadInt();
            XRHandJointID jointID = (XRHandJointID)jointIDInt;
            
            TimedHandJoint joint = new TimedHandJoint
            {
                timestamp = stream.ReadFloat(),
                position = new Vector3(stream.ReadFloat(), stream.ReadFloat(), stream.ReadFloat()),
                rotation = new Quaternion(stream.ReadFloat(), stream.ReadFloat(), stream.ReadFloat(), stream.ReadFloat()),
                isTracked = stream.ReadByte() == 1
            };
            
            if (m_LastForeignLeftHand.joints.ContainsKey(jointID))
            {
                m_LastForeignLeftHand.joints[jointID] = joint;
            }
        }

        // Read right hand data
        m_LastForeignRightHand.timestamp = stream.ReadFloat();
        int rightJointCount = stream.ReadInt();
        
        for (int i = 0; i < rightJointCount; i++)
        {
            int jointIDInt = stream.ReadInt();
            XRHandJointID jointID = (XRHandJointID)jointIDInt;
            
            TimedHandJoint joint = new TimedHandJoint
            {
                timestamp = stream.ReadFloat(),
                position = new Vector3(stream.ReadFloat(), stream.ReadFloat(), stream.ReadFloat()),
                rotation = new Quaternion(stream.ReadFloat(), stream.ReadFloat(), stream.ReadFloat(), stream.ReadFloat()),
                isTracked = stream.ReadByte() == 1
            };
            
            if (m_LastForeignRightHand.joints.ContainsKey(jointID))
            {
                m_LastForeignRightHand.joints[jointID] = joint;
            }
        }
    }

    public void SendHandData(NetworkDriver driver, NetworkConnection connection)
    {
        if (m_HandSubsystem == null || !m_HandSubsystem.running)
            return;

        driver.BeginSend(connection, out var writer);

        // Send left hand data
        writer.WriteFloat(Time.time);
        writer.WriteInt(m_TrackedJoints.Count);

        foreach (var jointID in m_TrackedJoints)
        {
            writer.WriteInt((int)jointID);
            
            var leftJoint = m_HandSubsystem.leftHand.GetJoint(jointID);
            bool isTracked = leftJoint.trackingState != XRHandJointTrackingState.None;
            
            if (isTracked && leftJoint.TryGetPose(out var pose))
            {
                // Convert to camera-relative coordinates
                Vector3 relativePos = m_CameraOffset.InverseTransformPoint(pose.position);
                Quaternion relativeRot = Quaternion.Inverse(m_CameraOffset.rotation) * pose.rotation;
                
                writer.WriteFloat(Time.time);
                writer.WriteFloat(relativePos.x);
                writer.WriteFloat(relativePos.y);
                writer.WriteFloat(relativePos.z);
                writer.WriteFloat(relativeRot.x);
                writer.WriteFloat(relativeRot.y);
                writer.WriteFloat(relativeRot.z);
                writer.WriteFloat(relativeRot.w);
                writer.WriteByte((byte)1); // isTracked = true
            }
            else
            {
                // Send default values for untracked joints
                writer.WriteFloat(Time.time);
                writer.WriteFloat(0f); writer.WriteFloat(0f); writer.WriteFloat(0f); // position
                writer.WriteFloat(0f); writer.WriteFloat(0f); writer.WriteFloat(0f); writer.WriteFloat(1f); // rotation
                writer.WriteByte((byte)0); // isTracked = false
            }
        }

        // Send right hand data
        writer.WriteFloat(Time.time);
        writer.WriteInt(m_TrackedJoints.Count);

        foreach (var jointID in m_TrackedJoints)
        {
            writer.WriteInt((int)jointID);
            
            var rightJoint = m_HandSubsystem.rightHand.GetJoint(jointID);
            bool isTracked = rightJoint.trackingState != XRHandJointTrackingState.None;
            
            if (isTracked && rightJoint.TryGetPose(out var pose))
            {
                // Convert to camera-relative coordinates
                Vector3 relativePos = m_CameraOffset.InverseTransformPoint(pose.position);
                Quaternion relativeRot = Quaternion.Inverse(m_CameraOffset.rotation) * pose.rotation;
                
                writer.WriteFloat(Time.time);
                writer.WriteFloat(relativePos.x);
                writer.WriteFloat(relativePos.y);
                writer.WriteFloat(relativePos.z);
                writer.WriteFloat(relativeRot.x);
                writer.WriteFloat(relativeRot.y);
                writer.WriteFloat(relativeRot.z);
                writer.WriteFloat(relativeRot.w);
                writer.WriteByte((byte)1); // isTracked = true
            }
            else
            {
                // Send default values for untracked joints
                writer.WriteFloat(Time.time);
                writer.WriteFloat(0f); writer.WriteFloat(0f); writer.WriteFloat(0f); // position
                writer.WriteFloat(0f); writer.WriteFloat(0f); writer.WriteFloat(0f); writer.WriteFloat(1f); // rotation
                writer.WriteByte((byte)0); // isTracked = false
            }
        }

        driver.EndSend(writer);
    }

    void UpdateTeacher()
    {
        // Teacher sees their actual hands (local tracking handles this automatically)
        // Show local hands, hide foreign and blended
        SetHandVisibility(true, false, false);
    }

    void UpdateStudent()
    {
        // Student sees blended hands and optionally foreign hands
        SetHandVisibility(false, true, true);
        
        // Update the blended and foreign hand data
        UpdateBlendedHandData();
        UpdateForeignHandData();
    }

    void SetHandVisibility(bool showLocal, bool showForeign, bool showBlended)
    {
        // Control foreign hand visibility
        if (m_ForeignLeftHandMeshController != null)
            m_ForeignLeftHandMeshController.handMeshRenderer.enabled = showForeign;
        if (m_ForeignRightHandMeshController != null)
            m_ForeignRightHandMeshController.handMeshRenderer.enabled = showForeign;
            
        // Control blended hand visibility
        if (m_BlendedLeftHandMeshController != null)
            m_BlendedLeftHandMeshController.handMeshRenderer.enabled = showBlended;
        if (m_BlendedRightHandMeshController != null)
            m_BlendedRightHandMeshController.handMeshRenderer.enabled = showBlended;

        // Control local hand visibility
        if (m_LocalLeftHandTrackingEvents != null)
        {
            var meshController = m_LocalLeftHandTrackingEvents.GetComponent<XRHandMeshController>();
            if (meshController != null)
                meshController.handMeshRenderer.enabled = showLocal;
        }
        
        if (m_LocalRightHandTrackingEvents != null)
        {
            var meshController = m_LocalRightHandTrackingEvents.GetComponent<XRHandMeshController>();
            if (meshController != null)
                meshController.handMeshRenderer.enabled = showLocal;
        }
    }

    void UpdateBlendedHandData()
    {
        if (m_RatioSlider == null || m_HandSubsystem == null || !m_HandSubsystem.running)
            return;

        float w = m_RatioSlider.value;

        // Update left hand blending
        UpdateBlendedHandJoints(m_HandSubsystem.leftHand, m_LastForeignLeftHand, m_BlendedLeftHandJoints, w, m_BlendedLeftHandOffset, m_BlendedLeftHandRotationOffset);
        
        // Update right hand blending
        UpdateBlendedHandJoints(m_HandSubsystem.rightHand, m_LastForeignRightHand, m_BlendedRightHandJoints, w, m_BlendedRightHandOffset, m_BlendedRightHandRotationOffset);

        // Application of data happens in LateUpdate to override XR tracking
    }

    void UpdateForeignHandData()
    {
        // Convert foreign hand data to joint poses 
        ConvertForeignDataToJoints(m_LastForeignLeftHand, m_ForeignLeftHandJoints, m_ForeignLeftHandOffset, m_ForeignLeftHandRotationOffset);
        ConvertForeignDataToJoints(m_LastForeignRightHand, m_ForeignRightHandJoints, m_ForeignRightHandOffset, m_ForeignRightHandRotationOffset);

        // Application of data happens in LateUpdate to override XR tracking
    }

    void UpdateBlendedHandJoints(XRHand localHand, TimedHandData foreignHandData, Dictionary<XRHandJointID, Pose> blendedJoints, float blendRatio, Vector3 positionOffset, Vector3 rotationOffset)
    {
        foreach (var jointID in m_TrackedJoints)
        {
            var localJoint = localHand.GetJoint(jointID);
            
            if (localJoint.TryGetPose(out var localPose))
            {
                // Convert local pose to camera-relative space
                Vector3 localRelativePos = m_CameraOffset.InverseTransformPoint(localPose.position);
                Quaternion localRelativeRot = Quaternion.Inverse(m_CameraOffset.rotation) * localPose.rotation;

                Vector3 blendedPos;
                Quaternion blendedRot;

                // Check if we have foreign data for this joint
                if (foreignHandData.joints.ContainsKey(jointID) && foreignHandData.joints[jointID].isTracked)
                {
                    // Get foreign pose (already in camera-relative space)
                    var foreignJoint = foreignHandData.joints[jointID];
                    
                    // Blend with foreign data
                    blendedPos = Vector3.Lerp(localRelativePos, foreignJoint.position, blendRatio);
                    blendedRot = Quaternion.Lerp(localRelativeRot, foreignJoint.rotation, blendRatio);
                }
                else
                {
                    // No foreign data: blend with the stored foreign joint position (stationary)
                    if (m_ForeignLeftHandJoints.ContainsKey(jointID) || m_ForeignRightHandJoints.ContainsKey(jointID))
                    {
                        // Use the existing foreign joint position (from the appropriate hand)
                        var foreignJoints = (localHand == m_HandSubsystem.leftHand) ? m_ForeignLeftHandJoints : m_ForeignRightHandJoints;
                        
                        if (foreignJoints.ContainsKey(jointID))
                        {
                            var foreignPose = foreignJoints[jointID];
                            // Convert foreign world pose back to camera-relative space
                            Vector3 foreignRelativePos = m_CameraOffset.InverseTransformPoint(foreignPose.position);
                            Quaternion foreignRelativeRot = Quaternion.Inverse(m_CameraOffset.rotation) * foreignPose.rotation;
                            
                            // Blend with stationary foreign position
                            blendedPos = Vector3.Lerp(localRelativePos, foreignRelativePos, blendRatio);
                            blendedRot = Quaternion.Lerp(localRelativeRot, foreignRelativeRot, blendRatio);
                        }
                        else
                        {
                            // Fall back to local pose if no foreign data exists yet
                            blendedPos = localRelativePos;
                            blendedRot = localRelativeRot;
                        }
                    }
                    else
                    {
                        // Fall back to local pose if no foreign data exists yet
                        blendedPos = localRelativePos;
                        blendedRot = localRelativeRot;
                    }
                }

                // Apply offsets
                blendedPos += positionOffset;
                
                // Apply height adjustment
                if (m_HeightAdjustmentSlider != null)
                {
                    blendedPos.y += m_HeightAdjustmentSlider.value;
                }

                blendedRot = blendedRot * Quaternion.Euler(rotationOffset);

                // Convert back to world space
                Vector3 worldPos = m_CameraOffset.TransformPoint(blendedPos);
                Quaternion worldRot = m_CameraOffset.rotation * blendedRot;

                blendedJoints[jointID] = new Pose(worldPos, worldRot);
            }
        }
    }

    void ConvertForeignDataToJoints(TimedHandData foreignHandData, Dictionary<XRHandJointID, Pose> jointPoses, Vector3 positionOffset, Vector3 rotationOffset)
    {
        foreach (var jointID in m_TrackedJoints)
        {
            // Only update foreign joints if we have recent valid data
            if (foreignHandData.joints.ContainsKey(jointID) && 
                foreignHandData.joints[jointID].isTracked &&
                foreignHandData.timestamp > 0)
            {
                var foreignJoint = foreignHandData.joints[jointID];
                
                // Apply offsets
                Vector3 adjustedPos = foreignJoint.position + positionOffset;
                
                // Apply height adjustment
                if (m_HeightAdjustmentSlider != null)
                {
                    adjustedPos.y += m_HeightAdjustmentSlider.value;
                }

                Quaternion adjustedRot = foreignJoint.rotation * Quaternion.Euler(rotationOffset);

                // Convert to world space
                Vector3 worldPos = m_CameraOffset.TransformPoint(adjustedPos);
                Quaternion worldRot = m_CameraOffset.rotation * adjustedRot;

                // Update the stored foreign joint pose
                jointPoses[jointID] = new Pose(worldPos, worldRot);
            }
            // If no valid foreign data, keep the existing pose in jointPoses (foreign hands stay still)
        }
    }

    void ApplyJointDataToSkeletonDriver(XRHandSkeletonDriver skeletonDriver, Dictionary<XRHandJointID, Pose> jointPoses)
    {
        if (skeletonDriver == null) return;

        // Disable the XRHandTrackingEvents component temporarily to prevent interference
        var trackingEvents = skeletonDriver.GetComponent<XRHandTrackingEvents>();
        bool wasEnabled = false;
        if (trackingEvents != null)
        {
            wasEnabled = trackingEvents.enabled;
            trackingEvents.enabled = false;
        }

        // Force the skeleton driver to use our manual poses instead of XR tracking
        foreach (var jointRef in skeletonDriver.jointTransformReferences)
        {
            if (jointPoses.ContainsKey(jointRef.xrHandJointID) && jointRef.jointTransform != null)
            {
                var pose = jointPoses[jointRef.xrHandJointID];
                
                // Override the transform set by XR tracking
                jointRef.jointTransform.position = pose.position;
                jointRef.jointTransform.rotation = pose.rotation;
            }
        }

        // Also override the root transform
        if (skeletonDriver.rootTransform != null && jointPoses.ContainsKey(XRHandJointID.Wrist))
        {
            var wristPose = jointPoses[XRHandJointID.Wrist];
            skeletonDriver.rootTransform.position = wristPose.position;
            skeletonDriver.rootTransform.rotation = wristPose.rotation;
        }

        // Re-enable tracking events only for local hands (not foreign/blended)
        if (trackingEvents != null && 
            (skeletonDriver == m_LocalLeftHandTrackingEvents?.GetComponent<XRHandSkeletonDriver>() ||
             skeletonDriver == m_LocalRightHandTrackingEvents?.GetComponent<XRHandSkeletonDriver>()))
        {
            trackingEvents.enabled = wasEnabled;
        }
    }

    // Public methods for getting hand data (for networking integration)
    public bool GetLeftHandWristPose(out Pose pose)
    {
        pose = Pose.identity;
        if (m_HandSubsystem?.leftHand != null)
        {
            return m_HandSubsystem.leftHand.GetJoint(XRHandJointID.Wrist).TryGetPose(out pose);
        }
        return false;
    }

    public bool GetRightHandWristPose(out Pose pose)
    {
        pose = Pose.identity;
        if (m_HandSubsystem?.rightHand != null)
        {
            return m_HandSubsystem.rightHand.GetJoint(XRHandJointID.Wrist).TryGetPose(out pose);
        }
        return false;
    }

    // Helper method to initialize joint dictionaries
    void InitializeJointDictionaries()
    {
        // Try to get current local hand positions for better initialization
        Vector3 leftHandPos = Vector3.zero;
        Vector3 rightHandPos = Vector3.zero;
        
        if (m_HandSubsystem?.leftHand != null)
        {
            var wristJoint = m_HandSubsystem.leftHand.GetJoint(XRHandJointID.Wrist);
            if (wristJoint.TryGetPose(out var leftPose))
            {
                leftHandPos = leftPose.position;
            }
        }
        
        if (m_HandSubsystem?.rightHand != null)
        {
            var wristJoint = m_HandSubsystem.rightHand.GetJoint(XRHandJointID.Wrist);
            if (wristJoint.TryGetPose(out var rightPose))
            {
                rightHandPos = rightPose.position;
            }
        }
        
        // If we couldn't get hand positions, use reasonable defaults near the camera
        if (leftHandPos == Vector3.zero)
            leftHandPos = m_CameraOffset != null ? m_CameraOffset.position + m_CameraOffset.forward * 0.3f + m_CameraOffset.right * -0.2f : new Vector3(-0.2f, 1.2f, 0.3f);
        if (rightHandPos == Vector3.zero)
            rightHandPos = m_CameraOffset != null ? m_CameraOffset.position + m_CameraOffset.forward * 0.3f + m_CameraOffset.right * 0.2f : new Vector3(0.2f, 1.2f, 0.3f);
        
        foreach (var jointID in m_TrackedJoints)
        {
            // Initialize foreign hands to stay at the current local hand positions
            m_ForeignLeftHandJoints[jointID] = new Pose(leftHandPos, Quaternion.identity);
            m_ForeignRightHandJoints[jointID] = new Pose(rightHandPos, Quaternion.identity);
            m_BlendedLeftHandJoints[jointID] = new Pose(leftHandPos, Quaternion.identity);
            m_BlendedRightHandJoints[jointID] = new Pose(rightHandPos, Quaternion.identity);
        }
    }

    void DisableXRTrackingOnManagedHands()
    {
        // Disable XR tracking events on foreign hands so we can control them manually
        if (m_ForeignLeftHandSkeletonDriver != null)
        {
            var trackingEvents = m_ForeignLeftHandSkeletonDriver.GetComponent<XRHandTrackingEvents>();
            if (trackingEvents != null)
            {
                trackingEvents.enabled = false;
                Debug.Log("Disabled XR tracking on foreign left hand");
            }
        }

        if (m_ForeignRightHandSkeletonDriver != null)
        {
            var trackingEvents = m_ForeignRightHandSkeletonDriver.GetComponent<XRHandTrackingEvents>();
            if (trackingEvents != null)
            {
                trackingEvents.enabled = false;
                Debug.Log("Disabled XR tracking on foreign right hand");
            }
        }

        // Disable XR tracking events on blended hands so we can control them manually
        if (m_BlendedLeftHandSkeletonDriver != null)
        {
            var trackingEvents = m_BlendedLeftHandSkeletonDriver.GetComponent<XRHandTrackingEvents>();
            if (trackingEvents != null)
            {
                trackingEvents.enabled = false;
                Debug.Log("Disabled XR tracking on blended left hand");
            }
        }

        if (m_BlendedRightHandSkeletonDriver != null)
        {
            var trackingEvents = m_BlendedRightHandSkeletonDriver.GetComponent<XRHandTrackingEvents>();
            if (trackingEvents != null)
            {
                trackingEvents.enabled = false;
                Debug.Log("Disabled XR tracking on blended right hand");
            }
        }
    }
}
