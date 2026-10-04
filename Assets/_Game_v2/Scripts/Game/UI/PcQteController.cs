using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PcQteController : MonoBehaviour
{
    public RectTransform qteBeforeHit;
    public RectTransform qteAfterHit;

    private void Awake()
    {
        InitQTE();
    }

    private void InitQTE()
    {
        qteAfterHit.gameObject.SetActive(false);
        qteBeforeHit.gameObject.SetActive(true);
    }

    public void OnHitQTE()
    {
        qteAfterHit.gameObject.SetActive(true);
        qteBeforeHit.gameObject.SetActive(false);
    }
}
