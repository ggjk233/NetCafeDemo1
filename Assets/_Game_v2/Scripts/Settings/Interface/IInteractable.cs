using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface IInteractable
{
    AudioClip interactSound { get; } // 交互音效
    void OnInteract(PlayerActionHandler player);
}
