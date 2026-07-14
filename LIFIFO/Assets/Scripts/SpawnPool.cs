using System.Collections.Generic;
using UnityEngine;

// 프리팹별 오브젝트 풀. 파괴/생성 반복 대신 비활성화 후 재사용한다.
// 개별 반납(Release, 예: 집기)과 전체 반납(ReturnAll, 예: 레벨 리셋) 모두 지원.
public class SpawnPool
{
    private readonly GameObject prefab;
    private readonly Transform parent;
    private readonly Stack<GameObject> idle = new();   // 비활성 대기
    private readonly List<GameObject> active = new();   // 현재 활성

    public SpawnPool(GameObject prefab, Transform parent)
    {
        this.prefab = prefab;
        this.parent = parent;
    }

    // 풀에서 하나 꺼내 활성화(없으면 새로 생성) 후 위치 지정.
    public GameObject Get(Vector3 position)
    {
        GameObject go = idle.Count > 0 ? idle.Pop() : Object.Instantiate(prefab, parent);

        go.transform.SetPositionAndRotation(position, Quaternion.identity);
        go.SetActive(true);
        active.Add(go);
        return go;
    }

    // 오브젝트 하나를 풀로 회수(비활성화). 파괴하지 않는다.
    public void Release(GameObject go)
    {
        if (go == null) return;
        go.SetActive(false);
        active.Remove(go);
        idle.Push(go);
    }

    // 활성 오브젝트 전부 회수(비활성화).
    public void ReturnAll()
    {
        foreach (GameObject go in active)
        {
            if (go == null) continue;
            go.SetActive(false);
            idle.Push(go);
        }
        active.Clear();
    }
}
