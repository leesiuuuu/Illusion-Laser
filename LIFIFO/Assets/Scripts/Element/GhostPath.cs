using DG.Tweening;
using UnityEngine;

// 고스트 길: 박스를 놓아야 걸을 수 있는 칸(OnlyBlock)의 비주얼.
// 놓기 전엔 반투명, 맞는 박스를 놓으면 해당 색으로 자연스럽게(트윈) 채워진다.
[DisallowMultipleComponent]
public class GhostPath : MonoBehaviour
{
    private Renderer rend;
    private Material originalMaterial;   // 고스트로 바꾸기 전의 원본(재사용 시 복원용)
    private Color ghostTint;             // 반투명 고스트 색 (Undo 복원용)
    private float ghostAlpha;            // 반투명 정도
    private bool isSolid;

    public bool IsSolid => isSolid;

    private void EnsureRenderer()
    {
        if (rend == null) rend = GetComponentInChildren<Renderer>();
        if (originalMaterial == null && rend != null) originalMaterial = rend.sharedMaterial;
    }

    // 반투명 고스트 상태로 초기화.
    // ghostMat이 있으면 그걸 타일별 인스턴스로 쓰고, 없으면 런타임에 투명 머티리얼을 만들어
    // 항상 반투명(요구 색 틴트)으로 표현한다. 요구 색(tint)은 그 칸에 놓아야 하는 박스 색.
    public void InitGhost(Material ghostMat, Color tint, float alpha)
    {
        EnsureRenderer();
        if (rend == null) return;

        isSolid = false;   // 재사용 대비 상태 초기화
        ghostTint = tint;
        ghostAlpha = alpha;

        rend.material = ghostMat != null
            ? new Material(ghostMat)          // 타일마다 독립 인스턴스
            : CreateTransparentFallback();    // 지정 없으면 투명 머티리얼 자동 생성

        Color c = tint;
        c.a = alpha;
        rend.material.color = c;
    }

    // ghostMaterial 미지정 시 폴백: 빌트인 Standard 셰이더를 Fade(반투명) 모드로 세팅한 인스턴스.
    private static Material CreateTransparentFallback()
    {
        Material m = new Material(Shader.Find("Standard"));
        m.SetFloat("_Mode", 2f);   // 0 Opaque / 1 Cutout / 2 Fade / 3 Transparent
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.DisableKeyword("_ALPHATEST_ON");
        m.EnableKeyword("_ALPHABLEND_ON");
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        return m;
    }

    // 트윈 없이 즉시 해당 색·불투명으로 채움 (Undo 복원용).
    public void SolidifyInstant(Color color)
    {
        EnsureRenderer();
        if (rend == null) return;

        isSolid = true;
        color.a = 1f;
        rend.material.DOKill();
        rend.material.color = color;
    }

    // 반투명 고스트 상태로 되돌림 (채웠던 걸 무를 때, Undo용).
    public void ShowGhost()
    {
        EnsureRenderer();
        if (rend == null) return;

        isSolid = false;
        rend.material.DOKill();
        Color c = ghostTint;
        c.a = ghostAlpha;
        rend.material.color = c;
    }

    // 풀에서 재사용된 바닥을 일반 바닥 모습으로 되돌린다(원본 머티리얼 복원).
    public void SetPlain()
    {
        EnsureRenderer();
        if (rend != null && originalMaterial != null)
            rend.material = originalMaterial;
        isSolid = false;
    }

    // 맞는 박스를 놓았을 때: 해당 색·불투명으로 부드럽게 전환.
    public void Solidify(Color color, float duration = 0.2f)
    {
        if (isSolid) return;
        isSolid = true;

        if (rend == null) return;
        color.a = 1f;
        rend.material.DOColor(color, duration);   // _Color를 목표 색으로 트윈 (알파 포함)
    }
}
