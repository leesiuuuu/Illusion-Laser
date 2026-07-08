using UnityEngine;

public sealed class Block : GridObject
{
    protected override void Start()
    {
        base.Start();
        spriteRenderer.color = BlockPalette.ColorOf(Type);
    }
}
