
using UnityEngine;

public class SniperDeathEffects : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SpriteRenderer enemyRenderer;

    [Header("Death Picture")]
    [SerializeField] private Sprite deathSprite;
    [SerializeField, Min(0.1f)]
    private float pictureDuration = 3f;

    [SerializeField, Min(0.01f)]
    private float pictureScale = 1f;

    [Header("Death Sound")]
    [SerializeField] private AudioClip deathSound;

    [SerializeField, Range(0f, 1f)]
    private float volume = 0.7f;

    private bool hasPlayed = false;

    private void Awake()
    {
        if (enemyRenderer == null)
        {
            enemyRenderer =
                GetComponentInChildren<SpriteRenderer>();
        }
    }

    public void PlayDeathEffects()
    {
        if (hasPlayed)
            return;

        hasPlayed = true;

        CreateDeathPicture();
        PlayDeathSound();
    }

    private void CreateDeathPicture()
    {
        if (deathSprite == null || enemyRenderer == null)
            return;

        GameObject corpse =
            new GameObject("Sniper Death Picture");

        corpse.transform.SetPositionAndRotation(
            enemyRenderer.transform.position,
            enemyRenderer.transform.rotation
        );

        SpriteRenderer renderer =
            corpse.AddComponent<SpriteRenderer>();

        renderer.sprite = deathSprite;
        renderer.sharedMaterial = enemyRenderer.sharedMaterial;
        renderer.sortingLayerID = enemyRenderer.sortingLayerID;
        renderer.sortingOrder = enemyRenderer.sortingOrder;
        renderer.flipX = enemyRenderer.flipX;
        renderer.flipY = enemyRenderer.flipY;

        float sizeRatio = 1f;

        if (enemyRenderer.sprite != null &&
            deathSprite.bounds.size.x > 0f)
        {
            sizeRatio =
                enemyRenderer.sprite.bounds.size.x /
                deathSprite.bounds.size.x;
        }

        corpse.transform.localScale =
            enemyRenderer.transform.lossyScale *
            sizeRatio *
            pictureScale;

        Destroy(corpse, pictureDuration);
    }

    private void PlayDeathSound()
    {
        if (deathSound == null)
            return;

        AudioSource.PlayClipAtPoint(
            deathSound,
            transform.position,
            volume
        );
    }
}
    