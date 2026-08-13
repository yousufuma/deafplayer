using UnityEngine;
using System.IO.Ports; // 必须引用这个命名空间
using System;

public class ArduinoTiltControl : MonoBehaviour
{
    // 请根据你的设备管理器修改串口号，Mac通常是 "/dev/cu.usbmodem..."，Windows是 "COM3", "COM4" 等
    public string portName = "/dev/cu.usbmodem11201"; 
    public int baudRate = 9600;

    SerialPort sp;
    
    // 目标角度
    private float targetPitch = 0;
    private float targetRoll = 0;

    // 平滑参数，数值越小越平滑但会有延迟
    public float smoothSpeed = 10f; 

    void Start()
    {
        OpenConnection();
    }

    void Update()
    {
        // 1. 读取串口数据
        if (sp != null && sp.IsOpen)
        {
            try
            {
                // 读取一行数据
                string data = sp.ReadLine();
                ParseData(data);
            }
            catch (System.Exception)
            {
                // 串口读取超时或错误是常态，直接忽略即可
            }
        }

        // 2. 平滑旋转物体
        // 使用 Lerp 进行插值，让动作看起来不卡顿
        // 注意：Arduino的坐标系和Unity不同，可能需要根据实际情况交换 X/Z 轴或取反
        Quaternion targetRotation = Quaternion.Euler(targetPitch, 0, -targetRoll);
        transform.localRotation = Quaternion.Lerp(transform.localRotation, targetRotation, Time.deltaTime * smoothSpeed);
    }

    // 打开串口
    void OpenConnection() 
    {
        sp = new SerialPort(portName, baudRate);
        sp.ReadTimeout = 50; // 设置超时时间，防止Unity卡死
        try {
            sp.Open();
            Debug.Log("Serial Port Opened");
        }
        catch (System.Exception e) {
            Debug.LogError("Could not open serial port: " + e.Message);
        }
    }

    // 解析数据 "Pitch,Roll"
    void ParseData(string dataString)
    {
        string[] splitData = dataString.Split(',');

        if (splitData.Length == 2)
        {
            try
            {
                // 解析字符串为浮点数
                float p = float.Parse(splitData[0]);
                float r = float.Parse(splitData[1]);

                // 更新目标角度
                targetPitch = p;
                targetRoll = r;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Parse Error: " + e.Message);
            }
        }
    }

    // 只有在游戏结束时才关闭串口
    void OnApplicationQuit() 
    {
        if (sp != null && sp.IsOpen)
        {
            sp.Close();
        }
    }
}