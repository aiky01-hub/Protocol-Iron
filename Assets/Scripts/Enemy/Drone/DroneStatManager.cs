using UnityEngine;

/// Handles health and death for a single drone.
/// Follows the same pattern as BossStatManager.
public class DroneStatManager : MonoBehaviour{
    DroneController droneController;
    private Renderer[] cachedRenderers;
    private Vector3 originalScale;
    private Coroutine hitFeedbackRoutine;
    private Color[][] originalMaterialColors;
    private Color[][] originalMaterialBaseColors;

    [Header("Health")]
    public int health = 30;

    [Header("Damage Feedback")]
    [Tooltip("Renderers to flash when damaged. If empty, auto-finds child renderers.")]
    public Renderer[] damageRenderers;

    [Tooltip("Color used for the damage flash.")]
    public Color damageFlashColor = Color.red;

    [Tooltip("Duration of the damage flash in seconds.")]
    public float damageFlashDuration = 0.08f;

    [Tooltip("Temporary scale increase when taking damage.")]
    public float hitScaleMultiplier = 1.08f;

    [Tooltip("Optional one-shot sound when damaged.")]
    public AudioClip hitSound;

    [Tooltip("Optional prefab spawned when the drone dies (explosion, sparks, etc).")]
    public GameObject deathVfxPrefab;

    [Header("Hitbox")]
    [Tooltip("If true, scales child Box/Sphere/Capsule colliders on Awake.")]
    public bool autoScaleHitboxes = true;

    [Tooltip("Multiplier applied to Box/Sphere/Capsule collider size/radius/height.")]
    public float hitboxSizeMultiplier = 1.25f;

    void Awake(){
        droneController = GetComponent<DroneController>();
        originalScale = transform.localScale;

        cachedRenderers = (damageRenderers != null && damageRenderers.Length > 0)
            ? damageRenderers
            : GetComponentsInChildren<Renderer>();

        if (autoScaleHitboxes)
            ApplyHitboxScale();

        CacheOriginalMaterialColors();
    }

    public void TakeDamage(int damage){
        health -= damage;

        if (hitSound != null && droneController != null)
            droneController.PlaySound(hitSound);

        if (hitFeedbackRoutine != null)
            StopCoroutine(hitFeedbackRoutine);
        hitFeedbackRoutine = StartCoroutine(PlayHitFeedback());

        CheckForDeath();
    }

    private System.Collections.IEnumerator PlayHitFeedback(){
        transform.localScale = originalScale * hitScaleMultiplier;

        for (int i = 0; i < cachedRenderers.Length; i++){
            Renderer r = cachedRenderers[i];
            if (r == null) continue;

            Material[] mats = r.materials;
            for (int m = 0; m < mats.Length; m++){
                if (mats[m] == null) continue;
                if (mats[m].HasProperty("_Color"))
                    mats[m].SetColor("_Color", damageFlashColor);
                if (mats[m].HasProperty("_BaseColor"))
                    mats[m].SetColor("_BaseColor", damageFlashColor);
            }
        }

        yield return new WaitForSeconds(damageFlashDuration);

        // Revert scale and material colors
        transform.localScale = originalScale;
        for (int i = 0; i < cachedRenderers.Length; i++){
            Renderer r = cachedRenderers[i];
            if (r == null) continue;

            Material[] mats = r.materials;
            for (int m = 0; m < mats.Length; m++){
                if (mats[m] == null) continue;

                if (mats[m].HasProperty("_Color")
                    && originalMaterialColors != null
                    && i < originalMaterialColors.Length
                    && originalMaterialColors[i] != null
                    && m < originalMaterialColors[i].Length){
                    mats[m].SetColor("_Color", originalMaterialColors[i][m]);
                }

                if (mats[m].HasProperty("_BaseColor")
                    && originalMaterialBaseColors != null
                    && i < originalMaterialBaseColors.Length
                    && originalMaterialBaseColors[i] != null
                    && m < originalMaterialBaseColors[i].Length){
                    mats[m].SetColor("_BaseColor", originalMaterialBaseColors[i][m]);
                }
            }
        }
        hitFeedbackRoutine = null;
    }

    private void CheckForDeath(){
        if (health <= 0){
            health = 0;
    
            if (deathVfxPrefab != null)
                Instantiate(deathVfxPrefab, transform.position, Quaternion.identity);

            // Notify manager so it removes this drone from its pool
            if (droneController != null && droneController.manager != null)
                droneController.manager.OnDroneDestroyed(droneController);

            Destroy(gameObject);
        }
    }

    private void CacheOriginalMaterialColors(){
        originalMaterialColors = new Color[cachedRenderers.Length][];
        originalMaterialBaseColors = new Color[cachedRenderers.Length][];

        for (int i = 0; i < cachedRenderers.Length; i++){
            Renderer r = cachedRenderers[i];
            if (r == null){
                originalMaterialColors[i] = null;
                originalMaterialBaseColors[i] = null;
                continue;
            }

            Material[] mats = r.materials;
            originalMaterialColors[i] = new Color[mats.Length];
            originalMaterialBaseColors[i] = new Color[mats.Length];

            for (int m = 0; m < mats.Length; m++){
                if (mats[m] != null && mats[m].HasProperty("_Color"))
                    originalMaterialColors[i][m] = mats[m].GetColor("_Color");
                else
                    originalMaterialColors[i][m] = Color.white;

                if (mats[m] != null && mats[m].HasProperty("_BaseColor"))
                    originalMaterialBaseColors[i][m] = mats[m].GetColor("_BaseColor");
                else
                    originalMaterialBaseColors[i][m] = Color.white;
            }
        }
    }

    private void ApplyHitboxScale(){
        if (hitboxSizeMultiplier <= 0f || Mathf.Approximately(hitboxSizeMultiplier, 1f))
            return;

        BoxCollider[] boxColliders = GetComponentsInChildren<BoxCollider>();
        for (int i = 0; i < boxColliders.Length; i++)
            boxColliders[i].size *= hitboxSizeMultiplier;

        SphereCollider[] sphereColliders = GetComponentsInChildren<SphereCollider>();
        for (int i = 0; i < sphereColliders.Length; i++)
            sphereColliders[i].radius *= hitboxSizeMultiplier;

        CapsuleCollider[] capsuleColliders = GetComponentsInChildren<CapsuleCollider>();
        for (int i = 0; i < capsuleColliders.Length; i++){
            capsuleColliders[i].radius *= hitboxSizeMultiplier;
            capsuleColliders[i].height *= hitboxSizeMultiplier;
        }
    }
}
