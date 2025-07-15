using UnityEngine;
using Unity.Networking.Transport;
using UnityEngine.UI;
using UnityEngine.XR.Hands;
using System.Collections.Generic;

public class HandDataSync : MonoBehaviour
{
    [Header("Camera Reference")]
    [SerializeField] Transform m_CameraOffset; // Reference to Camera Offset from XR Rig

    [Header("Hand Visualization")]
    [SerializeField] Transform m_LocalLeftHandVisual;
    [SerializeField] Transform m_LocalRightHandVisual;
    [SerializeField] Transform m_ForeignLeftHandVisual;
    [SerializeField] Transform m_ForeignRightHandVisual;
    [SerializeField] Transform m_BlendedLeftHandVisual;
    [SerializeField] Transform m_BlendedRightHandVisual;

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
        // Update hand visualizations in real-time
        if (updateType == XRHandSubsystem.UpdateType.Dynamic)
        {
            UpdateHandVisuals();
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

    void Update()
    {
        if (m_IsTeacher)
        {
            UpdateTeacher();
        }
        else
        {
            UpdateStudent();
        }
    }

    void UpdateTeacher()
    {
        // Teacher sees their actual hands
        UpdateHandVisuals();
    }

    void UpdateStudent()
    {
        // Student sees blended hands based on ratio slider
        UpdateHandVisuals();
    }

    void UpdateHandVisuals()
    {
        if (m_HandSubsystem == null || !m_HandSubsystem.running)
            return;

        if (m_IsTeacher)
        {
            // Teacher mode: show local hands
            UpdateLocalHandVisuals();
        }
        else
        {
            // Student mode: show blended hands
            UpdateBlendedHandVisuals();
            UpdateForeignHandVisuals();
        }
    }

    void UpdateLocalHandVisuals()
    {
        // Update local hand visuals with current tracking data
        UpdateHandVisual(m_HandSubsystem.leftHand, m_LocalLeftHandVisual, Vector3.zero, Vector3.zero);
        UpdateHandVisual(m_HandSubsystem.rightHand, m_LocalRightHandVisual, Vector3.zero, Vector3.zero);
    }

    void UpdateBlendedHandVisuals()
    {
        if (m_RatioSlider == null) return;

        float w = m_RatioSlider.value;

        // Get wrist positions for blending (main reference point)
        var localLeftWrist = m_HandSubsystem.leftHand.GetJoint(XRHandJointID.Wrist);
        var localRightWrist = m_HandSubsystem.rightHand.GetJoint(XRHandJointID.Wrist);

        if (localLeftWrist.TryGetPose(out var localLeftPose) && 
            m_LastForeignLeftHand.joints.ContainsKey(XRHandJointID.Wrist) &&
            m_LastForeignLeftHand.joints[XRHandJointID.Wrist].isTracked)
        {
            // Blend left hand
            Vector3 localPos = m_CameraOffset.InverseTransformPoint(localLeftPose.position);
            Quaternion localRot = Quaternion.Inverse(m_CameraOffset.rotation) * localLeftPose.rotation;
            
            var foreignJoint = m_LastForeignLeftHand.joints[XRHandJointID.Wrist];
            Vector3 blendedPos = Vector3.Lerp(localPos, foreignJoint.position, w);
            Quaternion blendedRot = Quaternion.Lerp(localRot, foreignJoint.rotation, w);

            // Apply blended offsets
            blendedPos += m_BlendedLeftHandOffset;
            
            // Apply height adjustment
            if (m_HeightAdjustmentSlider != null)
            {
                blendedPos.y += m_HeightAdjustmentSlider.value;
            }

            // Apply rotation offset
            blendedRot = blendedRot * Quaternion.Euler(m_BlendedLeftHandRotationOffset);

            // Convert back to world space
            Vector3 worldPos = m_CameraOffset.TransformPoint(blendedPos);
            Quaternion worldRot = m_CameraOffset.rotation * blendedRot;

            if (m_BlendedLeftHandVisual != null)
            {
                m_BlendedLeftHandVisual.position = worldPos;
                m_BlendedLeftHandVisual.rotation = worldRot;
            }
        }

        if (localRightWrist.TryGetPose(out var localRightPose) && 
            m_LastForeignRightHand.joints.ContainsKey(XRHandJointID.Wrist) &&
            m_LastForeignRightHand.joints[XRHandJointID.Wrist].isTracked)
        {
            // Blend right hand
            Vector3 localPos = m_CameraOffset.InverseTransformPoint(localRightPose.position);
            Quaternion localRot = Quaternion.Inverse(m_CameraOffset.rotation) * localRightPose.rotation;
            
            var foreignJoint = m_LastForeignRightHand.joints[XRHandJointID.Wrist];
            Vector3 blendedPos = Vector3.Lerp(localPos, foreignJoint.position, w);
            Quaternion blendedRot = Quaternion.Lerp(localRot, foreignJoint.rotation, w);

            // Apply blended offsets
            blendedPos += m_BlendedRightHandOffset;
            
            // Apply height adjustment
            if (m_HeightAdjustmentSlider != null)
            {
                blendedPos.y += m_HeightAdjustmentSlider.value;
            }

            // Apply rotation offset
            blendedRot = blendedRot * Quaternion.Euler(m_BlendedRightHandRotationOffset);

            // Convert back to world space
            Vector3 worldPos = m_CameraOffset.TransformPoint(blendedPos);
            Quaternion worldRot = m_CameraOffset.rotation * blendedRot;

            if (m_BlendedRightHandVisual != null)
            {
                m_BlendedRightHandVisual.position = worldPos;
                m_BlendedRightHandVisual.rotation = worldRot;
            }
        }
    }

    void UpdateForeignHandVisuals()
    {
        // Update foreign hand visuals with received data
        if (m_LastForeignLeftHand.joints.ContainsKey(XRHandJointID.Wrist) &&
            m_LastForeignLeftHand.joints[XRHandJointID.Wrist].isTracked)
        {
            var foreignJoint = m_LastForeignLeftHand.joints[XRHandJointID.Wrist];
            Vector3 foreignPos = foreignJoint.position + m_ForeignLeftHandOffset;
            
            // Apply height adjustment
            if (m_HeightAdjustmentSlider != null)
            {
                foreignPos.y += m_HeightAdjustmentSlider.value;
            }
            
            Quaternion foreignRot = foreignJoint.rotation * Quaternion.Euler(m_ForeignLeftHandRotationOffset);
            
            Vector3 worldPos = m_CameraOffset.TransformPoint(foreignPos);
            Quaternion worldRot = m_CameraOffset.rotation * foreignRot;
            
            if (m_ForeignLeftHandVisual != null)
            {
                m_ForeignLeftHandVisual.position = worldPos;
                m_ForeignLeftHandVisual.rotation = worldRot;
            }
        }

        if (m_LastForeignRightHand.joints.ContainsKey(XRHandJointID.Wrist) &&
            m_LastForeignRightHand.joints[XRHandJointID.Wrist].isTracked)
        {
            var foreignJoint = m_LastForeignRightHand.joints[XRHandJointID.Wrist];
            Vector3 foreignPos = foreignJoint.position + m_ForeignRightHandOffset;
            
            // Apply height adjustment
            if (m_HeightAdjustmentSlider != null)
            {
                foreignPos.y += m_HeightAdjustmentSlider.value;
            }
            
            Quaternion foreignRot = foreignJoint.rotation * Quaternion.Euler(m_ForeignRightHandRotationOffset);
            
            Vector3 worldPos = m_CameraOffset.TransformPoint(foreignPos);
            Quaternion worldRot = m_CameraOffset.rotation * foreignRot;
            
            if (m_ForeignRightHandVisual != null)
            {
                m_ForeignRightHandVisual.position = worldPos;
                m_ForeignRightHandVisual.rotation = worldRot;
            }
        }
    }

    void UpdateHandVisual(XRHand hand, Transform visual, Vector3 offset, Vector3 rotationOffset)
    {
        if (visual == null) return;

        var wristJoint = hand.GetJoint(XRHandJointID.Wrist);
        if (wristJoint.TryGetPose(out var pose))
        {
            visual.position = pose.position + offset;
            visual.rotation = pose.rotation * Quaternion.Euler(rotationOffset);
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
}
