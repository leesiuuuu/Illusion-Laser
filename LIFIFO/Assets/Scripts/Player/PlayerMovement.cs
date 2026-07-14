using DG.Tweening;
using System;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float jumpHeight = 0.5f;
    [SerializeField] private float jumpDuration = 0.5f;
    [SerializeField] private Ease jumpEase;

    // 진행 중이던 이동 트윈 정리 (재시작/전환 시)
    public void Stop() => transform.DOKill();

    public void MoveTo(Vector3 to, Action onComplete)
    {
        Vector3 vector = new Vector3
        {
            x = to.x,
            y = transform.position.y,
            z = to.z
        };
        transform.DOJump(vector, jumpHeight, 1, jumpDuration)
            .SetEase(jumpEase)
            .OnComplete(() => onComplete?.Invoke());
    }
}
