using UnityEngine;

// BlockType → 색 매핑. 블록·HUD·길 고스트가 공유하는 단일 색 소스
public static class BlockPalette
{
    public static Color ColorOf(BlockType type) => type switch
    {
        BlockType.Red    => new Color(0.90f, 0.27f, 0.27f),
        BlockType.Green  => new Color(0.30f, 0.78f, 0.38f),
        BlockType.Blue   => new Color(0.27f, 0.53f, 0.95f),
        BlockType.Yellow => new Color(0.95f, 0.83f, 0.27f),
        _                => new Color(0.7f, 0.7f, 0.7f),   // None: 무채색
    };
}
