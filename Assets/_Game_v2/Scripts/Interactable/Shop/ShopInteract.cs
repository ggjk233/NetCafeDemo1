using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShopInteract : MonoBehaviour, IInteractable
{
    [Header("音效设置")]
    [SerializeField] private AudioClip _interactSound;
    public AudioClip interactSound => _interactSound;

    public void OnInteract(PlayerActionHandler player)
    {
        UIManager.Instance.OpenPanel(UIManager.Instance.shopPanel).currentPlayer = player;
    }
}
