using UnityEngine;

public class BreakableBlock : MonoBehaviour
{
    [SerializeField] GameObject breakEffectPrefab;

    Vector2 cachedPos;

    void Awake()
    {
        // 파괴 전에 사용할 좌표 미리 저장
        cachedPos = transform.position;
    }

    void OnDestroy()
    {
        // 씬 종료 중, 리로드 중에도 호출되므로 이런 체크 필수
        if (!Application.isPlaying) return;

        if (breakEffectPrefab != null)
        {
            Instantiate(breakEffectPrefab, cachedPos, Quaternion.identity);
        }
    }
}
