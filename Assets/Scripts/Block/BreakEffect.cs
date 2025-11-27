using UnityEngine;

public class BreakEffect : MonoBehaviour
{
    private void Awake()
    {
        Destroy(gameObject,1.0f);
    }
}
