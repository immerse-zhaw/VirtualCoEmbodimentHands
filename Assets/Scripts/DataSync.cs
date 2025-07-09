using UnityEngine;
using Unity.Networking.Transport;
using UnityEngine.UI;

public class DataSync : MonoBehaviour
{
    [Header("Local (Native) Controllers")]
    [SerializeField] Transform m_LocalLeftController;
    [SerializeField] Transform m_LocalRightController;

    [Header("Foreign (Received) Controller Visuals")]
    [SerializeField] Transform m_ForeignLeftController;
    [SerializeField] Transform m_ForeignRightController;

    [Header("Blended Output Controllers (what student sees)")]
    [SerializeField] Transform m_OutputLeftController;
    [SerializeField] Transform m_OutputRightController;

    [SerializeField] Slider m_RatioSlider;

    private bool m_IsTeacher = false;

    struct TimedTransform
    {
        public float timestamp;
        public Vector3 position;
        public Quaternion rotation;
    }

    private TimedTransform m_LastLeft;
    private TimedTransform m_LastRight;

    public void SetTeacher()
    {
        m_IsTeacher = true;
    }

    public void SetStudent()
    {
        m_IsTeacher = false;
    }

    public void ReadData(Unity.Collections.DataStreamReader stream)
    {
        m_LastLeft.timestamp = stream.ReadFloat();
        m_LastLeft.position = new Vector3(stream.ReadFloat(), stream.ReadFloat(), stream.ReadFloat());
        m_LastLeft.rotation = new Quaternion(stream.ReadFloat(), stream.ReadFloat(), stream.ReadFloat(), stream.ReadFloat());

        m_LastRight.timestamp = stream.ReadFloat();
        m_LastRight.position = new Vector3(stream.ReadFloat(), stream.ReadFloat(), stream.ReadFloat());
        m_LastRight.rotation = new Quaternion(stream.ReadFloat(), stream.ReadFloat(), stream.ReadFloat(), stream.ReadFloat());
    }

    public void SendData(NetworkDriver driver, NetworkConnection connection)
    {
        driver.BeginSend(connection, out var writer);

        // LEFT controller
        writer.WriteFloat(Time.time);
        writer.WriteFloat(m_LocalLeftController.position.x);
        writer.WriteFloat(m_LocalLeftController.position.y);
        writer.WriteFloat(m_LocalLeftController.position.z);

        writer.WriteFloat(m_LocalLeftController.rotation.x);
        writer.WriteFloat(m_LocalLeftController.rotation.y);
        writer.WriteFloat(m_LocalLeftController.rotation.z);
        writer.WriteFloat(m_LocalLeftController.rotation.w);

        // RIGHT controller
        writer.WriteFloat(Time.time);
        writer.WriteFloat(m_LocalRightController.position.x);
        writer.WriteFloat(m_LocalRightController.position.y);
        writer.WriteFloat(m_LocalRightController.position.z);

        writer.WriteFloat(m_LocalRightController.rotation.x);
        writer.WriteFloat(m_LocalRightController.rotation.y);
        writer.WriteFloat(m_LocalRightController.rotation.z);
        writer.WriteFloat(m_LocalRightController.rotation.w);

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
        // Teacher sees their actual controllers (already done via input)
        m_OutputLeftController.position = m_LocalLeftController.position;
        m_OutputLeftController.rotation = m_LocalLeftController.rotation;

        m_OutputRightController.position = m_LocalRightController.position;
        m_OutputRightController.rotation = m_LocalRightController.rotation;
    }

    void UpdateStudent()
    {
        float w = m_RatioSlider.value;

        // Validate quaternions before blending
        Quaternion localLeftRot = m_LocalLeftController.rotation;
        Quaternion localRightRot = m_LocalRightController.rotation;
        Quaternion foreignLeftRot = m_LastLeft.rotation;
        Quaternion foreignRightRot = m_LastRight.rotation;

        // Ensure quaternions are valid (not zero)
        if (localLeftRot.x == 0 && localLeftRot.y == 0 && localLeftRot.z == 0 && localLeftRot.w == 0)
            localLeftRot = Quaternion.identity;
        if (localRightRot.x == 0 && localRightRot.y == 0 && localRightRot.z == 0 && localRightRot.w == 0)
            localRightRot = Quaternion.identity;
        if (foreignLeftRot.x == 0 && foreignLeftRot.y == 0 && foreignLeftRot.z == 0 && foreignLeftRot.w == 0)
            foreignLeftRot = Quaternion.identity;
        if (foreignRightRot.x == 0 && foreignRightRot.y == 0 && foreignRightRot.z == 0 && foreignRightRot.w == 0)
            foreignRightRot = Quaternion.identity;

        // Blend left
        Vector3 blendedLeftPos = Vector3.Lerp(m_LocalLeftController.position, m_LastLeft.position, w);
        Quaternion blendedLeftRot = Quaternion.Lerp(localLeftRot, foreignLeftRot, w);
        m_OutputLeftController.position = blendedLeftPos;
        m_OutputLeftController.rotation = blendedLeftRot;

        // Blend right
        Vector3 blendedRightPos = Vector3.Lerp(m_LocalRightController.position, m_LastRight.position, w);
        Quaternion blendedRightRot = Quaternion.Lerp(localRightRot, foreignRightRot, w);
        m_OutputRightController.position = blendedRightPos;
        m_OutputRightController.rotation = blendedRightRot;

        // Also visualize foreign controllers (optional)
        if (m_ForeignLeftController)
        {
            m_ForeignLeftController.position = m_LastLeft.position;
            m_ForeignLeftController.rotation = foreignLeftRot;
        }

        if (m_ForeignRightController)
        {
            m_ForeignRightController.position = m_LastRight.position;
            m_ForeignRightController.rotation = foreignRightRot;
        }
    }
}
