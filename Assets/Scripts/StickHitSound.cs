using UnityEngine;

public class StickHitSound : MonoBehaviour
{
    [Header("타격음 오디오 소스")]
    public AudioSource hitSound;

    // Is Trigger가 체크된 스틱 콜라이더가 무언가에 닿았을 때 실행됨
    private void OnTriggerEnter(Collider other)
    {
        // 부딪힌 물체의 태그가 "Box"인지 확인
        if (other.CompareTag("Box"))
        {
            if (hitSound != null)
            {
                // 소리가 겹치지 않게 처음부터 다시 재생 (연타 방지)
                hitSound.Stop(); 
                hitSound.Play();
                Debug.Log("박스 타격! (둥~)");
            }
        }
    }
}