using UnityEngine;

public sealed class ChapterOneSite : Interactable
{
    internal ChapterOnePrototype owner;
    internal int index;

    public override void Interact()
    {
        owner.Inspect(index);
    }
}
