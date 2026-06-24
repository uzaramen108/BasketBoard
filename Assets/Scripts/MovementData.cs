using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class MovementData
{
    public PlayerToken token;
    public Vector3 startPosition; // 🌟 추가: 이 구간이 시작될 때 선수의 초기 위치
    public List<Vector3> waypoints = new List<Vector3>(); 
    public float duration; 
    public float velocity; 

    // 생성자 수정
    public MovementData(PlayerToken token, Vector3 startPos)
    {
        this.token = token;
        this.startPosition = startPos;
    }
}