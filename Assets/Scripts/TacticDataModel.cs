using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class TacticSaveFile
{
    public string uniqueID;       
    public string tacticName;     
    public string saveDate;       

    public List<PlayerSaveData> players = new List<PlayerSaveData>(); 
    public List<SegmentSaveData> segments = new List<SegmentSaveData>(); 

    public TacticSaveFile()
    {
        uniqueID = System.Guid.NewGuid().ToString(); 
        saveDate = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
    }
}

[System.Serializable]
public class PlayerSaveData
{
    public string playerID;       
    public string numberText;     
    public string nameText;       
    // 🚨 Vector2 -> Vector3로 변경!
    public string positionText;   
    public Color tokenColor;
    public bool isEnemy;
    public Vector3 startPosition; 
}

[System.Serializable]
public class SegmentSaveData
{
    public string segmentID;             
    public int indentLevel;              
    public string savedTimeText;         
    public bool showPathDuringPlayback;  

    public List<MovementSaveData> movements = new List<MovementSaveData>();
    public List<EffectSaveData> effects = new List<EffectSaveData>();
    public List<StampSaveData> stamps = new List<StampSaveData>();
}

[System.Serializable]
public class MovementSaveData
{
    public string playerID;       
    // 🚨 Vector2 -> Vector3로 변경!
    public Vector3 startPosition; 
    public List<Vector3> waypoints = new List<Vector3>(); 
}

[System.Serializable]
public class EffectSaveData
{
    public string spriteName;     
    // 🚨 Vector2 -> Vector3로 변경!
    public Vector3 position;      
    public float rotationZ;       
}

[System.Serializable]
public class StampSaveData
{
    public string playerID;       
    public string spriteName;     
}