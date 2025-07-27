using System;
using UnityEngine;
using UnityEngine.XR.Hands;
using Unity.Collections;
using Unity.Networking.Transport;

namespace VRHands.CoEmb
{
    /// <summary>
    /// Data structure for transmitting hand joint information over network
    /// </summary>
    [Serializable]
    public struct HandJointData
    {
        public float timestamp;
        public Vector3 position;
        public Quaternion rotation;
        public XRHandJointID jointID;
        
        public HandJointData(float timestamp, Vector3 position, Quaternion rotation, XRHandJointID jointID)
        {
            this.timestamp = timestamp;
            this.position = position;
            this.rotation = rotation;
            this.jointID = jointID;
        }
    }

    /// <summary>
    /// Complete hand data structure containing all joints for one hand
    /// </summary>
    [Serializable]
    public struct HandData
    {
        public float timestamp;
        public Handedness handedness;
        public bool isTracked;
        
        // Wrist position/rotation for overall hand placement
        public Vector3 wristPosition;
        public Quaternion wristRotation;
        
        // Joint rotations only (positions derived from hierarchy)
        public FixedList4096Bytes<HandJointData> joints;
        
        public HandData(float timestamp, Handedness handedness, bool isTracked, 
                       Vector3 wristPosition, Quaternion wristRotation)
        {
            this.timestamp = timestamp;
            this.handedness = handedness;
            this.isTracked = isTracked;
            this.wristPosition = wristPosition;
            this.wristRotation = wristRotation;
            this.joints = new FixedList4096Bytes<HandJointData>();
        }
        
        public void AddJoint(XRHandJointID jointID, Vector3 position, Quaternion rotation)
        {
            if (joints.Length < joints.Capacity)
            {
                joints.Add(new HandJointData(timestamp, position, rotation, jointID));
            }
        }
        
        public bool TryGetJoint(XRHandJointID jointID, out HandJointData jointData)
        {
            for (int i = 0; i < joints.Length; i++)
            {
                if (joints[i].jointID == jointID)
                {
                    jointData = joints[i];
                    return true;
                }
            }
            jointData = default;
            return false;
        }
    }

    /// <summary>
    /// Network packet containing both hands data
    /// </summary>
    [Serializable]
    public struct HandNetworkPacket
    {
        public float timestamp;
        public bool hasLeftHand;
        public bool hasRightHand;
        public HandData leftHand;
        public HandData rightHand;
        
        public HandNetworkPacket(float timestamp)
        {
            this.timestamp = timestamp;
            this.hasLeftHand = false;
            this.hasRightHand = false;
            this.leftHand = default;
            this.rightHand = default;
        }
        
        public void SetLeftHand(HandData handData)
        {
            leftHand = handData;
            hasLeftHand = true;
        }
        
        public void SetRightHand(HandData handData)
        {
            rightHand = handData;
            hasRightHand = true;
        }
    }

    /// <summary>
    /// Utility class for serializing/deserializing hand data for network transmission
    /// </summary>
    public static class HandDataSerializer
    {
        /// <summary>
        /// Write HandJointData to DataStreamWriter
        /// </summary>
        public static void WriteJointData(ref DataStreamWriter writer, HandJointData jointData)
        {
            writer.WriteFloat(jointData.timestamp);
            writer.WriteFloat(jointData.position.x);
            writer.WriteFloat(jointData.position.y);
            writer.WriteFloat(jointData.position.z);
            writer.WriteFloat(jointData.rotation.x);
            writer.WriteFloat(jointData.rotation.y);
            writer.WriteFloat(jointData.rotation.z);
            writer.WriteFloat(jointData.rotation.w);
            writer.WriteInt((int)jointData.jointID);
        }
        
        /// <summary>
        /// Read HandJointData from DataStreamReader
        /// </summary>
        public static HandJointData ReadJointData(ref DataStreamReader reader)
        {
            var timestamp = reader.ReadFloat();
            var position = new Vector3(reader.ReadFloat(), reader.ReadFloat(), reader.ReadFloat());
            var rotation = new Quaternion(reader.ReadFloat(), reader.ReadFloat(), reader.ReadFloat(), reader.ReadFloat());
            var jointID = (XRHandJointID)reader.ReadInt();
            
            return new HandJointData(timestamp, position, rotation, jointID);
        }
        
        /// <summary>
        /// Write HandData to DataStreamWriter
        /// </summary>
        public static void WriteHandData(ref DataStreamWriter writer, HandData handData)
        {
            writer.WriteFloat(handData.timestamp);
            writer.WriteInt((int)handData.handedness);
            writer.WriteByte((byte)(handData.isTracked ? 1 : 0));
            
            // Write wrist data
            writer.WriteFloat(handData.wristPosition.x);
            writer.WriteFloat(handData.wristPosition.y);
            writer.WriteFloat(handData.wristPosition.z);
            writer.WriteFloat(handData.wristRotation.x);
            writer.WriteFloat(handData.wristRotation.y);
            writer.WriteFloat(handData.wristRotation.z);
            writer.WriteFloat(handData.wristRotation.w);
            
            // Write joint count and joints
            writer.WriteInt(handData.joints.Length);
            for (int i = 0; i < handData.joints.Length; i++)
            {
                WriteJointData(ref writer, handData.joints[i]);
            }
        }
        
        /// <summary>
        /// Read HandData from DataStreamReader
        /// </summary>
        public static HandData ReadHandData(ref DataStreamReader reader)
        {
            var timestamp = reader.ReadFloat();
            var handedness = (Handedness)reader.ReadInt();
            var isTracked = reader.ReadByte() == 1;
            
            // Read wrist data
            var wristPosition = new Vector3(reader.ReadFloat(), reader.ReadFloat(), reader.ReadFloat());
            var wristRotation = new Quaternion(reader.ReadFloat(), reader.ReadFloat(), reader.ReadFloat(), reader.ReadFloat());
            
            var handData = new HandData(timestamp, handedness, isTracked, wristPosition, wristRotation);
            
            // Read joints
            var jointCount = reader.ReadInt();
            for (int i = 0; i < jointCount; i++)
            {
                var jointData = ReadJointData(ref reader);
                handData.joints.Add(jointData);
            }
            
            return handData;
        }
        
        /// <summary>
        /// Write HandNetworkPacket to DataStreamWriter
        /// </summary>
        public static void WriteHandPacket(ref DataStreamWriter writer, HandNetworkPacket packet)
        {
            // Safety check: ensure writer is valid
            if (!writer.IsCreated)
            {
                Debug.LogError("[HandDataSerializer] Attempted to write to invalid DataStreamWriter");
                return;
            }
            
            try
            {
                writer.WriteFloat(packet.timestamp);
                writer.WriteByte((byte)(packet.hasLeftHand ? 1 : 0));
                writer.WriteByte((byte)(packet.hasRightHand ? 1 : 0));
                
                if (packet.hasLeftHand)
                {
                    WriteHandData(ref writer, packet.leftHand);
                }
                
                if (packet.hasRightHand)
                {
                    WriteHandData(ref writer, packet.rightHand);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[HandDataSerializer] Error writing packet: {e.Message}");
                throw; // Re-throw so calling code can handle it
            }
        }
        
        /// <summary>
        /// Read HandNetworkPacket from DataStreamReader
        /// </summary>
        public static HandNetworkPacket ReadHandPacket(ref DataStreamReader reader)
        {
            var packet = new HandNetworkPacket(reader.ReadFloat());
            packet.hasLeftHand = reader.ReadByte() == 1;
            packet.hasRightHand = reader.ReadByte() == 1;
            
            if (packet.hasLeftHand)
            {
                packet.leftHand = ReadHandData(ref reader);
            }
            
            if (packet.hasRightHand)
            {
                packet.rightHand = ReadHandData(ref reader);
            }
            
            return packet;
        }
    }
}
