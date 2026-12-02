using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class ExplosiveBullet : MonoBehaviour
{
    [Header("Flight")]
    [SerializeField, Min(0.01f)] private float lifetime = 4f;

    [Header("Explosion")]
    [SerializeField, Min(0.1f)] private float explosionRadius = 2f;
    [SerializeField] private GameObject explosionEffect;
    [SerializeField] private LayerMask hittableLayers = ~0;
    [SerializeField] private LayerMask passThroughLayers;

    private Rigidbody2D rb;
    private Transform ownerRoot;
    private bool hasExploded;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public void Launch(Vector2 direction, float speed, Transform owner)
    {
        ownerRoot = owner;
        hasExploded = false;

        direction.Normalize();
        rb.gravityScale = 0f;
        rb.linearVelocity = direction * speed;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        rb.rotation = angle;

        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasExploded || IsOwner(other.transform))
            return;

        int otherLayer = 1 << other.gameObject.layer;

        if ((passThroughLayers.value & otherLayer) != 0)
            return;

        Explode();
    }

    private bool IsOwner(Transform other)
    {
        return ownerRoot != null &&
               (other == ownerRoot || other.IsChildOf(ownerRoot));
    }

    private void Explode()
    {
        if (hasExploded)
            return;

        hasExploded = true;
        rb.linearVelocity = Vector2.zero;

        foreach (Collider2D bulletCollider
                 in GetComponentsInChildren<Collider2D>())
        {
            bulletCollider.enabled = false;
        }

        if (explosionEffect != null)
            Instantiate(explosionEffect, transform.position, Quaternion.identity);

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position,
            explosionRadius,
            hittableLayers
        );

        HashSet<Transform> damagedTargets = new HashSet<Transform>();

        foreach (Collider2D hit in hits)
        {
            if (IsOwner(hit.transform))
                continue;

            Transform targetRoot = hit.transform.root;

            if (damagedTargets.Add(targetRoot))
            {
                hit.SendMessageUpwards(
                    "TakeHit",
                    SendMessageOptions.DontRequireReceiver
                );
            }
        }

        Destroy(gameObject);
    }
}