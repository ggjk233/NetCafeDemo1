using UnityEngine;

// 这是一个抽象的“效果”基类，所有的效果都继承它
public abstract class ItemEffect : ScriptableObject
{
    public abstract void Execute(GameObject user);
}
