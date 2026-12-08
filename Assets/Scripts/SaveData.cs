using System;
using System.Collections.Generic;

[Serializable]
public class SaveData
{
    public string lastChapelId = "";
    public string lastSceneName = "";
    public int resources = 0;
    public List<string> clearedZones = new List<string>();
    public List<string> collectedPages = new List<string>();
}
