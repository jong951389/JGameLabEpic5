using UnityEngine;

public class Helmet : MonoBehaviour
{
    PlayerController player;

    void Awake()
    {
        // 부모에서 PlayerController 찾기
        player = GetComponentInParent<PlayerController>();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if(!player.isDive) return;

        if (collision.CompareTag("Breakable") || collision.CompareTag("Monster"))
        {
            Destroy(collision.gameObject);

            // 플레이어에게 “헬멧 히트” 알리기
            if (player != null)
            {
                player.OnHelmetHit();
            }
        }
    }
}
