using UnityEngine;

public class UltimateStickCalibration : MonoBehaviour
{
    [Header("1. 트래킹 대상 할당")]
    public Transform trackedSensor; // 마커가 달린 스틱 끝 (OptitrackRigidBody가 있는 곳)
    public Transform vrRightHand;   // VR 오른손 컨트롤러
    public Transform stickVisual;   // 눈에 보이는 하얀 막대기 모델 (Stick_Visual)

    [Header("2. 물리적 길이 세팅 (미터 단위)")]
    [Tooltip("센서(스틱 끝)에서 손잡이까지의 거리.\n예: 센서가 맨 앞이고 50cm 뒤를 잡는다면 Z를 -0.5로 설정")]
    public Vector3 sensorToGripOffset = new Vector3(0, 0, -0.5f);

    [Header("3. 시각적 모양 보정 (스틱 눕혀짐/반전)")]
    [Tooltip("가상 스틱이 눕혀져 있거나 거꾸로일 때 시각적인 모델만 돌려줍니다.\n예: X축으로 90도 세우고 싶으면 (90, 0, 0)")]
    public Vector3 visualRotationCorrection = new Vector3(90, 0, 0);

    [Header("4. 공간 축 반전 보정 (앞뒤/좌우 반대일 때)")]
    [Tooltip("손을 앞으로 뻗었는데 스틱이 뒤로 갈 때 Y축 전체 공간을 돌립니다. (보통 0 또는 180)")]
    public float spaceYRotationCorrection = 180f;

    void Update()
    {
        // 에디터에서 값을 실시간으로 테스트할 수 있도록 시각적 보정값 즉시 적용
        if (stickVisual != null)
        {
            stickVisual.localEulerAngles = visualRotationCorrection;
        }

        if (Input.GetKeyDown(KeyCode.C))
        {
            Calibrate();
            Debug.Log("🎉 완벽한 길이 및 중심축 캘리브레이션 완료!");
        }
    }

    public void Calibrate()
    {
        if (trackedSensor == null || vrRightHand == null) return;

        // 1. 계산 꼬임 방지를 위해 최상위 부모 공간 초기화
        transform.position = Vector3.zero;
        transform.rotation = Quaternion.identity;

        // 2. 핵심 로직: 센서의 위치와 방향을 기반으로 '트래킹되지 않는 손잡이'의 실제 월드 좌표를 역산!
        Vector3 worldGripPos = trackedSensor.TransformPoint(sensorToGripOffset);

        // 3. 센서의 원래 회전값에 앞뒤 반전 보정(180도 등)을 적용
        Quaternion correctedSensorRot = trackedSensor.rotation * Quaternion.Euler(0, spaceYRotationCorrection, 0);

        // 4. VR 손(타겟)과 계산된 손잡이(현재 위치) 간의 차이(오프셋) 계산
        Quaternion offsetRot = vrRightHand.rotation * Quaternion.Inverse(correctedSensorRot);
        Vector3 offsetPos = vrRightHand.position - (offsetRot * worldGripPos);

        // 5. Optitrack 공간 전체(최상위 부모)에 적용하여 두 세계를 완벽히 포갬
        transform.position = offsetPos;
        transform.rotation = offsetRot;
    }
}