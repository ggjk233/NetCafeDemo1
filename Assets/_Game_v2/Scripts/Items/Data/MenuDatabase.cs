using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewMenu", menuName = "NetCafe/Menu Data")]
public class MenuDatabase : ScriptableObject
{
    public List<ItemData> availableFoods;
}
