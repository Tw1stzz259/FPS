using UnityEngine;

public class OnScreenLog : MonoBehaviour
{
    string logText = "";
    int maxLines = 10;
    
    void OnEnable() { Application.logMessageReceived += HandleLog; }
    void OnDisable() { Application.logMessageReceived -= HandleLog; }
    
    void HandleLog(string log, string trace, LogType type)
    {
        logText += log + "\n";
        string[] lines = logText.Split('\n');
        if (lines.Length > maxLines)
            logText = string.Join("\n", lines, lines.Length - maxLines, maxLines);
    }
    
    void OnGUI()
    {
        GUI.Label(new Rect(10, 10, Screen.width - 20, Screen.height - 20), logText);
    }
}
