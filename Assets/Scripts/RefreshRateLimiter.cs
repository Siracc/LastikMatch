using UnityEngine;

public class RefreshRateLimiter : MonoBehaviour
{
    void Start()
    {
        double refreshRate = Screen.currentResolution.refreshRateRatio.value;

        // Cihaz 120Hz ve üzeriyse, 120 FPS'e ayarla
        if (refreshRate >= 100)
        {
            Application.targetFrameRate = 120;
        }
        else
        {
            Application.targetFrameRate = 60;
        }

        // VSync kapalı olmalı ki targetFrameRate çalışsın
        QualitySettings.vSyncCount = 0;

        Debug.Log("Target Frame Rate: " + Application.targetFrameRate);
    }
}

