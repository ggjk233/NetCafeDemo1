using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CoinsCollectorModifier : MonoBehaviour
{
    public float pullRadius = 3f; // 吸引范围
    public float pullForce = 50f; // 吸引力大小
    private LayerMask coinLayer; // 只检测金币层

    private readonly HashSet<Rigidbody> processedCoins = new HashSet<Rigidbody>();

    private void Awake()
    {
        coinLayer = LayerMask.GetMask("Money");
    }

    private void FixedUpdate()
    {
        Collider[] coins = Physics.OverlapSphere(transform.position, pullRadius, coinLayer);
        processedCoins.Clear();

        foreach (Collider coin in coins)
        {
            // Rigidbody 可能位于金币 Collider 的父物体上
            Rigidbody coinBody = coin.GetComponentInParent<Rigidbody>();

            if (coinBody == null || coinBody.isKinematic || !processedCoins.Add(coinBody))
            {
                continue;
            }

            Vector3 direction = transform.position - coinBody.worldCenterOfMass;
            if (direction.sqrMagnitude > 0f)
            {
                coinBody.AddForce(direction.normalized * pullForce, ForceMode.Force);
            }
        }
    }
}
