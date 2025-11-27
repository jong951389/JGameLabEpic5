using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(LineRenderer))]
public class FallingTrail : MonoBehaviour
{
    [Header("Trail Settings")]
    [Tooltip("포인트 간 최소 거리")]
    [SerializeField] float minPointDistance = 0.1f;

    [Tooltip("최대 포인트 개수 (길이 한계)")]
    [SerializeField] int maxPoints = 30;

    [Tooltip("이 속도보다 아래로 떨어질 때만 궤적 표시")]
    [SerializeField] float minFallSpeed = -0.1f;

    Rigidbody2D rb;
    LineRenderer line;
    readonly List<Vector3> points = new();

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        line = GetComponent<LineRenderer>();

        line.positionCount = 0;
    }

    void Update()
    {
        // 아래로 떨어지는 중일 때만 궤적 그림
        if (rb.linearVelocity.y < minFallSpeed)
        {
            AddPointIfNeeded();
        }
        else
        {
            ClearTrail();
        }
    }

    void AddPointIfNeeded()
    {
        Vector3 pos = transform.position;

        if (points.Count == 0 || Vector3.Distance(points[points.Count - 1], pos) > minPointDistance)
        {
            points.Add(pos);

            // 최대 개수 넘으면 앞에서부터 삭제
            if (points.Count > maxPoints)
            {
                points.RemoveAt(0);
            }

            line.positionCount = points.Count;
            line.SetPositions(points.ToArray());
        }
    }

    void ClearTrail()
    {
        if (points.Count == 0) return;

        points.Clear();
        line.positionCount = 0;
    }
}
