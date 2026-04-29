using UnityEngine;
using System.IO.Ports;

[System.Serializable]
public class Finger
{
    public Transform baseJoint; // أول مفصل
    public Transform midJoint;  // المفصل الأوسط
    public Transform tipJoint;  // طرف الإصبع
}

public class HandSimulator : MonoBehaviour
{
    SerialPort sp = new SerialPort("COM4", 115200);

    public Finger[] fingers = new Finger[5];

    float[] fingerValues = new float[5];

    void Start()
    {
        try
        {
            sp.Open();
            sp.ReadTimeout = 1;
        }
        catch
        {
            Debug.Log("Serial not connected");
        }
    }

    void Update()
    {
        ReadSerial();
        AnimateHand();
    }

    void ReadSerial()
    {
        if (sp == null || !sp.IsOpen) return;

        try
        {
            string data = sp.ReadLine();
            Debug.Log("Received: " + data);

            if (data.StartsWith("F:"))
            {
                string[] values = data.Substring(2).Split(',');

                for (int i = 0; i < 5; i++)
                {
                    fingerValues[i] = float.Parse(values[i]);
                }
            }
        }
        catch { }
    }

    void AnimateHand()
    {
        for (int i = 0; i < 5; i++)
        {
            float v = Mathf.Clamp01(fingerValues[i]);

            // توزيع الحركة (احترافي)
            float baseAngle = Mathf.Lerp(0, 30, v);
            float midAngle  = Mathf.Lerp(0, 50, v);
            float tipAngle  = Mathf.Lerp(0, 70, v);

            // 👇 الإبهام يحتاج محور مختلف
            if (i == 0)
            {
                fingers[i].baseJoint.localRotation = Quaternion.Euler(0, -baseAngle, 0);
                fingers[i].midJoint.localRotation  = Quaternion.Euler(0, -midAngle, 0);
                fingers[i].tipJoint.localRotation  = Quaternion.Euler(0, -tipAngle, 0);
            }
            else
            {
                fingers[i].baseJoint.localRotation = Quaternion.Euler(-baseAngle, 0, 0);
                fingers[i].midJoint.localRotation  = Quaternion.Euler(-midAngle, 0, 0);
                fingers[i].tipJoint.localRotation  = Quaternion.Euler(-tipAngle, 0, 0);
            }
        }
    }
}