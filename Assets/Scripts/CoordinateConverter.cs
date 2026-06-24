using UnityEngine;

public static class CoordinateConverter
{
    /// <summary>
    /// 💾 [Save 할 때] 유니티 로컬 좌표를 상대 좌표(0.0 ~ 1.0)로 변환
    /// 코트 왼쪽 아래가 (0,0), 오른쪽 위가 (1,1)이 됨.
    /// </summary>
    public static Vector2 ToNormalizedPosition(RectTransform courtPanel, Vector2 localPosition)
    {
        if (courtPanel == null) return Vector2.zero;

        Rect rect = courtPanel.rect;
        
        // Pivot(중심점)이 어디에 있든 상관없이 정확하게 0~1 비율을 계산하는 수학 공식
        float normalizedX = (localPosition.x - rect.xMin) / rect.width;
        float normalizedY = (localPosition.y - rect.yMin) / rect.height;

        return new Vector2(normalizedX, normalizedY);
    }

    /// <summary>
    /// 📂 [Load 할 때] 상대 좌표(0.0 ~ 1.0)를 다시 유니티 로컬 좌표로 변환
    /// 현재 화면의 코트 크기에 맞게 실제 픽셀 위치를 반환.
    /// </summary>
    public static Vector2 ToLocalPosition(RectTransform courtPanel, Vector2 normalizedPosition)
    {
        if (courtPanel == null) return Vector2.zero;

        Rect rect = courtPanel.rect;

        // 0~1 비율을 현재 코트의 실제 픽셀 너비/높이에 곱해서 위치 복원
        float localX = rect.xMin + (normalizedPosition.x * rect.width);
        float localY = rect.yMin + (normalizedPosition.y * rect.height);

        return new Vector2(localX, localY);
    }
}