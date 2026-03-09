using UnityEngine;

[ExecuteAlways]
public class MOILengthManager : MonoBehaviour
{
    [System.Serializable]
    public class LengthTarget
    {
        public string label;
        public Transform targetCylinder;
        [Tooltip("기준 길이 대비 변화율 (%). 예: 12 -> +12%, -24 -> -24%")]
        public float percentOffset;
    }

    [Header("Base Length")]
    [Tooltip("기준 길이 (cm). 예: 32")]
    public float standardLengthCm = 32f;

    [Header("Targets")]
    public LengthTarget standard;
    public LengthTarget plus12;
    public LengthTarget minus12;
    public LengthTarget plus24;
    public LengthTarget minus24;

    [Header("Optional")]
    [Tooltip("적용 시 X/Z scale은 유지하고 Y만 변경")]
    public bool updateOnlyY = true;

    [ContextMenu("Apply Lengths")]
    public void ApplyLengths()
    {
        ApplyToTarget(standard, 0f);
        ApplyToTarget(plus12, +12f);
        ApplyToTarget(minus12, -12f);
        ApplyToTarget(plus24, +24f);
        ApplyToTarget(minus24, -24f);
    }

    private void OnValidate()
    {
        ApplyLengths();
    }

    private void ApplyToTarget(LengthTarget item, float defaultPercent)
    {
        if (item == null || item.targetCylinder == null) return;

        float percent = item.percentOffset;

        // label만 쓰고 싶으면 percentOffset 안 건드려도 되지만,
        // 여기서는 standard만 0, 나머지는 기본 퍼센트 자동 반영되게 처리
        if (item == standard) percent = 0f;
        else if (Mathf.Approximately(item.percentOffset, 0f))
            percent = defaultPercent;

        float finalLengthCm = standardLengthCm * (1f + percent / 100f);
        float finalLengthM = finalLengthCm / 100f;

        // Unity Cylinder: scale.y = 실제 높이(m) / 2
        float newYScale = finalLengthM / 2f;

        Vector3 s = item.targetCylinder.localScale;

        if (updateOnlyY)
        {
            s.y = newYScale;
        }
        else
        {
            s = new Vector3(1f, newYScale, 1f);
        }

        item.targetCylinder.localScale = s;
    }

    // 디버그용: 현재 기준 길이에 대한 scale.y 반환
    public float GetYScaleFromCm(float lengthCm)
    {
        return (lengthCm / 100f) / 2f;
    }

    // 디버그용: 기준 길이 + 퍼센트 적용 후 scale.y 반환
    public float GetYScaleFromPercent(float percentOffset)
    {
        float finalLengthCm = standardLengthCm * (1f + percentOffset / 100f);
        return GetYScaleFromCm(finalLengthCm);
    }
}