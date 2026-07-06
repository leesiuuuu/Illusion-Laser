using System.Collections.Generic;

public enum ContainerForm
{
    Stack,
    Queue
}

public class Container
{
    public int Capacity { get; private set; }
    public ContainerForm Form { get; private set; } = ContainerForm.Stack;
    public int Count => blocks.Count;
    public bool IsDeque => HasTag(BlockTag.S) && HasTag(BlockTag.Q);

    private readonly LinkedList<Block> blocks = new LinkedList<Block>();

    public Container(int capacity)
    {
        Capacity = capacity;
    }

    public Block Push(Block block)
    {
        Block overflow = null;
        if (blocks.Count >= Capacity)
            overflow = RemoveOppositeInput();

        AddInput(block);
        return overflow;
    }

    public Block PopLeft()
    {
        if (blocks.Count == 0) return null;

        Block b = blocks.First.Value;
        blocks.RemoveFirst();
        return b;
    }

    public Block PopRight()
    {
        if (!IsDeque || blocks.Count == 0) return null;

        Block b = blocks.Last.Value;
        blocks.RemoveLast();
        return b;
    }

    public void ToggleForm()
    {
        Form = Form == ContainerForm.Stack ? ContainerForm.Queue : ContainerForm.Stack;
    }

    public void IncreaseCapacity(int amount = 1)
    {
        Capacity += amount;
    }

    private void AddInput(Block block)
    {
        if (Form == ContainerForm.Stack) blocks.AddFirst(block);
        else blocks.AddLast(block);
    }

    private Block RemoveOppositeInput()
    {
        if (blocks.Count == 0) return null;

        Block b;
        if (Form == ContainerForm.Stack)
        {
            b = blocks.Last.Value;
            blocks.RemoveLast();
        }
        else
        {
            b = blocks.First.Value;
            blocks.RemoveFirst();
        }
        return b;
    }

    private bool HasTag(BlockTag tag)
    {
        foreach (Block b in blocks)
            if (b.Tag == tag) return true;
        return false;
    }
}
