using UnityEngine;

// 오브젝트를 바닥 윗면에 얹는 배치 유틸.
public static class PlacementUtil
{
    // 바닥 윗면 y. groundPrefab이 스케일 1 기본 큐브를 y=0에 놓는 현재 세팅 기준(-0.5~+0.5 → 윗면 +0.5).
    // ⚠ 바닥 프리팹 크기/배치를 바꾸면 이 값도 맞춰야 함.
    public const float GroundTopY = 0.5f;

    // 오브젝트(자식 포함)의 렌더러 경계 하단이 바닥 윗면에 닿도록 y를 올린다.
    // 프리팹 높이가 제각각이어도 알아서 바닥 위에 앉는다.
    public static void SnapOnGround(GameObject obj)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        float lift = GroundTopY - bounds.min.y;
        obj.transform.position += new Vector3(0f, lift, 0f);
    }
}

public static class ElementColorExtensions
{
    public static Color ToUnityColor(this ElementColor c) => c switch
    {
        ElementColor.Red => Color.red,
        ElementColor.Blue => Color.blue,
        ElementColor.Yellow => Color.yellow,
        ElementColor.Green => Color.green,
        ElementColor.Pink => new Color(1f, 0.5f, 0.7f),
        ElementColor.Orange => new Color(1f, 0.55f, 0f),
        ElementColor.Cyan => Color.cyan,
        ElementColor.Purple => new Color(0.6f, 0.2f, 0.8f),
        ElementColor.White => Color.white,
        _ => Color.white,
    };
}

// 렌더러 머티리얼에 색을 '파이프라인 무관'하게 칠한다.
// URP/HDRP(_BaseColor)면 그걸 쓰고, 없으면 빌트인 Standard(_Color/.color)로 폴백.
// 색 반영(박스·버킷 등)은 전부 이걸 거치게 해서, 파이프라인을 바꿔도 조용히 안 먹는 일이 없게 한다.
public static class MaterialUtil
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    public static void SetColor(Renderer renderer, Color color)
    {
        if (renderer == null) return;

        Material mat = renderer.material;   // 개별 인스턴스화(요소마다 다른 색)
        if (mat.HasProperty(BaseColorId))
            mat.SetColor(BaseColorId, color);
        else
            mat.color = color;              // 빌트인 _Color
    }
}