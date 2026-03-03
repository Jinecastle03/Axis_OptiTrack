using UnityEngine;

public class OneButtonOptitrackCalibration : MonoBehaviour
{
    public Transform trackedStick;   
    public Transform rightHand;      

    // 인스펙터에서 보정 각도를 조절할 수 있게 변수 추가
    [Header("축 반전 해결 (앞뒤/좌우가 반대일 때 180)")]
    public float yRotationCorrection = 180f;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.C))
        {
            Calibrate();
            Debug.Log("공간 동기화 완료! (180도 축 반전 보정됨)");
        }
    }

    public void Calibrate()
    {
        if (trackedStick == null || rightHand == null) return;

        Vector3 stickPos = trackedStick.position;
        Quaternion stickRot = trackedStick.rotation;

        Vector3 targetPos = rightHand.position;
        Quaternion targetRot = rightHand.rotation;

        // 1. 기존 회전 오프셋 계산
        Quaternion offsetRot = targetRot * Quaternion.Inverse(stickRot);
        
        // ★ 2. Y축 기준으로 공간 전체를 180도 휙 돌려버림 (앞뒤/좌우 반전 해결)
        Quaternion correction = Quaternion.Euler(0, yRotationCorrection, 0);
        offsetRot = correction * offsetRot; 

        // 3. 위치 오프셋 계산 (보정된 회전값 기준)
        Vector3 offsetPos = targetPos - (offsetRot * stickPos);

        // 4. 적용
        transform.SetPositionAndRotation(offsetPos, offsetRot);
    }
}