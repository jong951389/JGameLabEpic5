using System.Collections.Generic;
using UnityEngine;

public class BlockGridSpawner : MonoBehaviour
{
    [Header("Block Prefabs")]
    [SerializeField] GameObject grayBlockPrefab;
    [SerializeField] GameObject blackBlockPrefab;

    [Header("Walls")]
    [SerializeField] Transform leftWall;
    [SerializeField] Transform rightWall;

    [Header("Spawn Settings")]
    [SerializeField] int blockCount = 20;
    [Range(0f, 1f)]
    [SerializeField] float blackBlockRatio = 0.3f;

    [Header("Margins")] // 벽에서 조금 띄우기
    [SerializeField] float horizontalMargin = 0.1f;
    [SerializeField] float verticalMargin = 0.1f;

    [Header("Minimum Spacing Between Blocks")]
    [SerializeField] float minHorizontalSpacing = 0.3f;  // 최소 좌우 거리
    [SerializeField] float minVerticalSpacing = 0.3f;    // 최소 상하 간격

    [Header("Random Placement Retry Limit")]
    [SerializeField] int maxAttempts = 40;

    List<Bounds> spawnedBounds = new();

    void Start()
    {
        GenerateBlocks();
    }

    [ContextMenu("Generate Blocks")]
    public void GenerateBlocks()
    {
        ClearChildren();
        spawnedBounds.Clear();

        // 벽 Bounds 가져오기
        Bounds leftBounds = GetBounds(leftWall);
        Bounds rightBounds = GetBounds(rightWall);

        // 통로 범위 계산
        float leftX = leftBounds.max.x;
        float rightX = rightBounds.min.x;

        float topY = Mathf.Max(leftBounds.max.y, rightBounds.max.y);
        float bottomY = Mathf.Min(leftBounds.min.y, rightBounds.min.y);

        for (int i = 0; i < blockCount; i++)
        {
            GameObject prefab = (Random.value < blackBlockRatio)
                ? blackBlockPrefab
                : grayBlockPrefab;

            Bounds prefabBounds = GetPrefabBounds(prefab);

            if (TryGetNonOverlappingPosition(
                leftX, rightX, bottomY, topY, prefabBounds, out Vector3 spawnPos))
            {
                GameObject obj = Instantiate(prefab, spawnPos, Quaternion.identity, transform);
                spawnedBounds.Add(obj.GetComponent<Collider2D>().bounds);
            }
            else
            {
                Debug.LogWarning($"[BlockSpawner] {i}번째 블럭 위치 찾기 실패");
            }
        }
    }

    bool TryGetNonOverlappingPosition(
        float leftX, float rightX, float bottomY, float topY,
        Bounds blockBounds,
        out Vector3 result)
    {
        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            float x = Random.Range(leftX + horizontalMargin, rightX - horizontalMargin);
            float y = Random.Range(bottomY + verticalMargin, topY - verticalMargin);

            Vector3 pos = new Vector3(x, y, 0f);
            Bounds newBound = new Bounds(pos, blockBounds.size);

            if (IsTooCloseToOthers(newBound))
                continue;  // 가까운 블럭이 있으면 다시 시도

            result = pos;
            return true;
        }

        result = Vector3.zero;
        return false;
    }

    bool IsTooCloseToOthers(Bounds newBound)
    {
        foreach (var b in spawnedBounds)
        {
            // 블럭 간 간격 계산 (겹침 + 추가 거리)
            float horizontalGap = Mathf.Abs(b.center.x - newBound.center.x)
                                  - (b.extents.x + newBound.extents.x);
            float verticalGap = Mathf.Abs(b.center.y - newBound.center.y)
                                - (b.extents.y + newBound.extents.y);

            // 겹치거나 최소 거리보다 가까우면 배치 X
            if (horizontalGap < minHorizontalSpacing && verticalGap < minVerticalSpacing)
            {
                return true;
            }
        }

        return false;
    }

    Bounds GetPrefabBounds(GameObject prefab)
    {
        var col = prefab.GetComponent<Collider2D>();
        return col != null
            ? col.bounds
            : new Bounds(Vector3.zero, Vector3.one);
    }

    Bounds GetBounds(Transform t)
    {
        var sr = t.GetComponent<SpriteRenderer>();
        if (sr != null) return sr.bounds;

        var col = t.GetComponent<Collider2D>();
        if (col != null) return col.bounds;

        return new Bounds(t.position, Vector3.one);
    }

    void ClearChildren()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var child = transform.GetChild(i);
#if UNITY_EDITOR
            if (!Application.isPlaying)
                DestroyImmediate(child.gameObject);
            else
                Destroy(child.gameObject);
#else
            Destroy(child.gameObject);
#endif
        }
    }
}
