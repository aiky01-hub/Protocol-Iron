using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class Gun : MonoBehaviour
{
    public FirstPersonController firstPersonController;

    [Header("Action Map")]
    [SerializeField] private InputActionAsset actionMap;

    [Header("Weapon Damage")]
    public int damage = 5;

    [Header("Muzzle Flash Settings")]
    [SerializeField] private GameObject muzzleFlashPrefab;
    [SerializeField] private Transform muzzleFlashTransform;

    [Header("Audio Settings")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip bulletSound;

    [Header("Gun Settings")]
    [SerializeField] private int magazineSize = 6;
    [SerializeField] private float delayBetweenBullets = 0.2f;
    [SerializeField] private float burstDelayBetweenBullets = 0.1f;
    [SerializeField] private float burstSpreadMultiplier = 3;

    [Header("Reload Settings")]
    [SerializeField] private bool autoReload = true;
    [SerializeField] private float reloadTime = 2f;

    [Header("Shooting Raycast Settings")]
    [SerializeField] private float fireDistance = 100f;
    [SerializeField] private float fireSpread = 1.0f;

    [Header("Hit Layers")]
    [SerializeField] private LayerMask hitLayers;

    [SerializeField] private TrailRenderer BulletTrails;

    private Animator animator;

    private InputAction shootAction;
    private InputAction reloadAction;
    private InputAction burstAction;

    private int currentBulletInMagazine;
    private bool isTryingToShoot;
    private bool canShoot = true;
    private bool isReloading;
    private bool isTryingToBurst;

    private void Awake()
    {
        InitialiseInputActions();
        animator = GetComponent<Animator>();
        currentBulletInMagazine = magazineSize;
        firstPersonController = FindObjectOfType<FirstPersonController>();
    }

    private void Update()
    {
        if (isTryingToShoot && canShoot && !isReloading)
        {
            StartCoroutine(ShootSequence());
        }
        firstPersonController.playerUIManager.currentAmmoText.text = currentBulletInMagazine.ToString();
    }

    private void onShootPerform(InputAction.CallbackContext context)
    {
        isTryingToShoot = true;
    }

    private void onShootCancelled(InputAction.CallbackContext context)
    {
        isTryingToShoot = false;
    }

    private void onBurstPerformed(InputAction.CallbackContext context)
    {
        AttemptBurst();
    }

    private void onReloadPerformed(InputAction.CallbackContext context)
    {
        AttemptReload();
    }

    private void InitialiseInputActions()
    {
        InputActionMap gunActionMap = actionMap.FindActionMap("Gun");
        shootAction = gunActionMap.FindAction("Shoot");
        reloadAction = gunActionMap.FindAction("Reload");
        burstAction = gunActionMap.FindAction("Burst");

        shootAction.performed += onShootPerform;
        shootAction.canceled += onShootCancelled;
        burstAction.performed += onBurstPerformed;
        reloadAction.performed += onReloadPerformed;

        shootAction.Enable();
        reloadAction.Enable();
        burstAction.Enable();
    }

    private void UnsubscribeFromInputActions()
    {
        shootAction.performed -= onShootPerform;
        shootAction.canceled -= onShootCancelled;
        reloadAction.performed -= onReloadPerformed;
        burstAction.performed -= onBurstPerformed;
    }

    private void OnDestroy()
    {
        UnsubscribeFromInputActions();
    }

    private bool CheckIfGunCanShoot()
    {
        if (currentBulletInMagazine <= 0)
            return false;

        if (isReloading)
        {
            return false;
        }

        return true;
    }

    private Vector3 GetRandomShootDirection()
    {
        Vector3 forward = muzzleFlashTransform.forward;

        float spreadX = UnityEngine.Random.Range(-fireSpread, +fireSpread);
        float spreadY = UnityEngine.Random.Range(-fireSpread, +fireSpread);
        if (isTryingToBurst)
        {
            spreadX *= burstSpreadMultiplier;
            spreadY *= burstSpreadMultiplier;
        }
        Quaternion spreadRotation = Quaternion.Euler(spreadX, spreadY, 0f);

        return spreadRotation * forward;
    }

    private void PerformRaycastShot()
    {
        Vector3 direction = GetRandomShootDirection();

        RaycastHit hit;
        bool hitSomething = Physics.Raycast(muzzleFlashTransform.position, direction, out hit, fireDistance, hitLayers);

        Color lineColor = hitSomething ? Color.red : Color.green;

        Debug.DrawRay(muzzleFlashTransform.position, direction * fireDistance, lineColor, 1f);

        if (hitSomething)
        {
            BossEffectsManager boss = hit.collider.gameObject.GetComponentInParent<BossEffectsManager>();

            // Drone hit
            DroneStatManager drone = hit.collider.gameObject.GetComponentInParent<DroneStatManager>();
            if (drone != null)
            {
                drone.TakeDamage(damage);
            }

            if (boss != null)
            {
                if (hit.collider.gameObject.layer == 9)
                {
                    boss.DamageBossBody(damage);
                }
                else if (hit.collider.gameObject.layer == 10)
                {
                    boss.DamageBossRightHand(damage);
                }
                else if (hit.collider.gameObject.layer == 11)
                {
                    boss.DamageBossLeftHand(damage);
                }
                else if (hit.collider.gameObject.layer == 12)
                {
                    boss.DamageBossRightLeg(damage);
                }
                else if (hit.collider.gameObject.layer == 13)
                {
                    boss.DamageBossLeftLeg(damage);
                }
            }
        }
    }

    private IEnumerator ReloadSequence()
    {
        isReloading = true;
        yield return new WaitForSeconds(reloadTime);
        currentBulletInMagazine = magazineSize;
        isReloading = false;
    }

    private void AttemptReload()
    {
        if (isReloading || currentBulletInMagazine >= magazineSize)
        {
            return;
        }
        StartCoroutine(ReloadSequence());
    }

    private void TryAutoReload()
    {
        if (currentBulletInMagazine <= 0 && autoReload && !isReloading)
        {
            StartCoroutine(ReloadSequence());
        }
    }

    private void PlayMuzzleFlash()
    {
        GameObject flashInstance = Instantiate(muzzleFlashPrefab, muzzleFlashTransform);
        Destroy(flashInstance, Math.Min(delayBetweenBullets, 0.03f));
    }

    private void ShootGun()
    {
        audioSource.PlayOneShot(bulletSound);
        animator.Play("Shoot");
        PlayMuzzleFlash();
        currentBulletInMagazine--;
        if (currentBulletInMagazine == 0)
        {
            StartCoroutine(ReloadSequence());
        }
        TryAutoReload();
        PerformRaycastShot();
    }

    private IEnumerator NormalShootRoutine()
    {
        if (CheckIfGunCanShoot())
        {
            ShootGun();
            yield return new WaitForSeconds(delayBetweenBullets);
        }
    }

    private IEnumerator BurstShootRoutine()
    {
        if (isTryingToBurst)
            yield break;

        isTryingToBurst = true;
        int burstSize = currentBulletInMagazine;
        for (int i = 0; i < burstSize; i++)
        {
            if (!CheckIfGunCanShoot())
            {
                break;
            }
            ShootGun();
            yield return new WaitForSeconds(burstDelayBetweenBullets);
        }

        StartCoroutine(ReloadSequence());
        isTryingToBurst = false;
    }

    private void AttemptBurst()
    {
        if (CheckIfGunCanShoot())
        {
            StartCoroutine(BurstSequence());
        }
    }

    private IEnumerator BurstSequence()
    {
        canShoot = false;
        yield return BurstShootRoutine();
        canShoot = true;
    }

    private IEnumerator ShootSequence()
    {
        canShoot = false;
        yield return NormalShootRoutine();
        canShoot = true;
    }
}
