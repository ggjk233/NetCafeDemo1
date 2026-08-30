using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewItem", menuName = "NetCafe/Item Data")]
public class ItemData : ScriptableObject
{
    public int id = 0;
    public string itemName;

    public GameObject itemPrefab;// 视觉上的道具模型
    public List<ItemEffect> effects = new List<ItemEffect>();// 道具的所有效果

    public void UseItem(GameObject user)
    {
        foreach (var effect in effects)
        {
            if (effect != null)
            {
                effect.Execute(user);
            }
        }
    }
}
