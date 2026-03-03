using UnityEngine;

public class StickManager : MonoBehaviour
{
    [Header("1. 소리 설정")]
    public AudioSource hitSound; // 방금 추가한 AudioSource 넣는 곳

    [Header("2. 시각적 길이 조건 (Scale Y값)")]
    // 논문의 12~15% JND(차이 식별 역치) 참고: -15% 짧음, 원본, +15% 길음
    public float[] visualLengths = { 0.5f, 0.75f, 1.0f, 1.25f, 1.5f }; 
    
    [Header("3. 스틱 모델")]
    public Transform stickVisualModel; // Stick_Visual 본체

    void Update()
    {
        // 연구자가 키보드 숫자 1, 2, 3을 누르면 즉시 시각적 길이가 변함!
        if (Input.GetKeyDown(KeyCode.Alpha1)) ChangeLength(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) ChangeLength(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) ChangeLength(2);
        if (Input.GetKeyDown(KeyCode.Alpha4)) ChangeLength(3);
        if (Input.GetKeyDown(KeyCode.Alpha5)) ChangeLength(4);
    }

    void ChangeLength(int index)
    {
        float newLength = visualLengths[index];
        // 스케일 Y값만 변경해서 막대기 길이를 조절
        stickVisualModel.localScale = new Vector3(0.1f, newLength * 0.3f, 0.1f); // X, Z는 현재 스틱 굵기에 맞추고 Y만 변수 적용
        Debug.Log("🎯 현재 시각적 길이: " + newLength);
    }

    // 막대기가 'Box' 태그를 가진 녀석과 닿았을 때 자동으로 실행됨
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Box"))
        {
            if (hitSound != null)
            {
                hitSound.Play(); // 퉁! 소리 재생
                Debug.Log("박스 타격!");
            }
        }
    }
}