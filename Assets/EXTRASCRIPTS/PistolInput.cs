using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PistolInput : MonoBehaviour
{
    private enum WeaponKind
    {
        Pistol,
        Rifle,
        Shotgun,
        Launcher
    }

    [System.Serializable]
    private class WeaponSlot
    {
        public string displayName = "Weapon";
        public WeaponKind kind;
        public WeaponData data = new WeaponData();

        [Header("Visual")]
        public GameObject visual;

        [Header("Projectile")]
        public Projectile projectilePrefab;
        public GameObject launcherProjectilePrefab;
        [Min(0f)] public float projectileSpeed = 15f;

        [Header("Weapon-Specific Settings")]
        [Min(0.01f)] public float pistolBurstDelay = 0.25f;
        public float rifleRecoilAmount = 0.5f;
        [Min(1)] public int shotgunPelletCount = 8;
        [Min(0f)] public float shotgunSpreadDegrees = 18f;
    }

    [Header("Weapon Slots: 1=Pistol, 2=Rifle, 3=Shotgun, 4=Launcher")]
    [SerializeField] private List<WeaponSlot> weaponSlots =
        new List<WeaponSlot>
        {
            new WeaponSlot
            {
                displayName = "Pistol",
                kind = WeaponKind.Pistol,
                data = new WeaponData
                {
                    weaponName = "Pistol",
                    damage = 10,
                    range = 5f,
                    cooldown = 0.25f,
                    magazineSize = 12,
                    reloadTime = 1.5f
                }
            },
            new WeaponSlot
            {
                displayName = "Rifle",
                kind = WeaponKind.Rifle,
                data = new WeaponData
                {
                    weaponName = "Rifle",
                    damage = 8,
                    range = 8f,
                    cooldown = 0.15f,
                    magazineSize = 30,
                    reloadTime = 1.8f
                }
            },
            new WeaponSlot
            {
                displayName = "Shotgun",
                kind = WeaponKind.Shotgun,
                data = new WeaponData
                {
                    weaponName = "Shotgun",
                    damage = 6,
                    range = 4f,
                    cooldown = 0.8f,
                    magazineSize = 8,
                    reloadTime = 2f
                }
            },
            new WeaponSlot
            {
                displayName = "Launcher",
                kind = WeaponKind.Launcher,
                data = new WeaponData
                {
                    weaponName = "Launcher",
                    damage = 25,
                    range = 10f,
                    cooldown = 1f,
                    magazineSize = 1,
                    reloadTime = 2.5f
                }
            }
        };

    [Header("Shared References")]
    [SerializeField] private Transform muzzle;
    [SerializeField] private ParticleSystem muzzleFlash;
    [SerializeField] private Transform playerRoot;

    [Header("Reload Prompt")]
    [SerializeField, Range(0f, 1f)] private float reloadPromptX = 0.5f;
    [SerializeField, Range(0f, 1f)] private float reloadPromptY = 0.9f;
    [SerializeField, Min(1)] private int reloadPromptFontSize = 16;
    [SerializeField] private Color reloadPromptColor = Color.yellow;
    [SerializeField, Min(0.05f)]
    private float reloadPromptBlinkInterval = 0.5f;

    private WeaponBase[] runtimeWeapons;
    private int currentIndex;
    private bool isReloading;
    private bool fireInputReady;
    private float reloadPromptStartTime = -1f;
    private Coroutine reloadRoutine;

    private WeaponBase CurrentWeapon
    {
        get
        {
            if (runtimeWeapons == null ||
                currentIndex < 0 ||
                currentIndex >= runtimeWeapons.Length)
            {
                return null;
            }

            return runtimeWeapons[currentIndex];
        }
    }

    private void Awake()
    {
        if (weaponSlots == null || weaponSlots.Count == 0)
        {
            Debug.LogError("Add at least one weapon slot in the Inspector.", this);
            return;
        }

        runtimeWeapons = new WeaponBase[weaponSlots.Count];

        for (int i = 0; i < weaponSlots.Count; i++)
        {
            WeaponSlot slot = weaponSlots[i];

            if (slot.data == null)
                slot.data = new WeaponData();

            switch (slot.kind)
            {
                case WeaponKind.Pistol:
                    runtimeWeapons[i] =
                        new PistolWeapon(slot.data, slot.pistolBurstDelay);
                    break;

                case WeaponKind.Rifle:
                    runtimeWeapons[i] =
                        new RifleWeapon(slot.data, slot.rifleRecoilAmount);
                    break;

                case WeaponKind.Shotgun:
                    runtimeWeapons[i] =
                        new ShotgunWeapon(
                            slot.data,
                            slot.shotgunPelletCount
                        );
                    break;

                case WeaponKind.Launcher:
                    runtimeWeapons[i] =
                        new LauncherWeapon(
                            slot.data,
                            slot.launcherProjectilePrefab
                        );
                    break;
            }
        }

        if (muzzleFlash != null)
        {
            var main = muzzleFlash.main;
            main.playOnAwake = false;

            muzzleFlash.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );
        }

        EquipWeapon(0);
    }

    private void Update()
    {
        if (runtimeWeapons == null || runtimeWeapons.Length == 0)
            return;

        // Wait for the mouse button to be released before accepting input.
        if (!fireInputReady)
        {
            if (Mouse.current != null &&
                !Mouse.current.leftButton.isPressed &&
                !Mouse.current.leftButton.wasPressedThisFrame)
            {
                fireInputReady = true;
            }

            return;
        }

        if (isReloading)
            return;

        HandleWeaponSwitching();

        if (Keyboard.current != null &&
            Keyboard.current.rKey.wasPressedThisFrame)
        {
            WeaponSlot slot = weaponSlots[currentIndex];

            if (CurrentWeapon.CurrentAmmo < slot.data.magazineSize)
            {
                reloadRoutine = StartCoroutine(ReloadRoutine());
                return;
            }
        }

        if (Mouse.current == null)
            return;

        WeaponSlot selectedSlot = weaponSlots[currentIndex];

        // Hold the mouse button to fire the rifle.
        // Other weapons fire once per click.
        bool shouldFire = selectedSlot.kind == WeaponKind.Rifle
            ? Mouse.current.leftButton.isPressed
            : Mouse.current.leftButton.wasPressedThisFrame;

        if (shouldFire)
            FireCurrentWeapon();
    }

    private void HandleWeaponSwitching()
    {
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.digit1Key.wasPressedThisFrame)
            EquipWeapon(0);
        else if (Keyboard.current.digit2Key.wasPressedThisFrame)
            EquipWeapon(1);
        else if (Keyboard.current.digit3Key.wasPressedThisFrame)
            EquipWeapon(2);
        else if (Keyboard.current.digit4Key.wasPressedThisFrame)
            EquipWeapon(3);
    }

    private void EquipWeapon(int index)
    {
        if (index < 0 || index >= weaponSlots.Count)
            return;

        currentIndex = index;

        for (int i = 0; i < weaponSlots.Count; i++)
        {
            GameObject visual = weaponSlots[i].visual;

            if (visual != null)
                visual.SetActive(i == currentIndex);
        }

        Debug.Log($"Equipped {weaponSlots[currentIndex].displayName}", this);
    }

    private void FireCurrentWeapon()
    {
        WeaponSlot slot = weaponSlots[currentIndex];

        if (muzzle == null)
        {
            Debug.LogError("Assign the shared muzzle in the Inspector.", this);
            return;
        }

        if (slot.kind == WeaponKind.Launcher)
        {
            if (slot.launcherProjectilePrefab == null)
            {
                Debug.LogError(
                    "Assign the launcher's projectile prefab in its weapon slot.",
                    this
                );
                return;
            }
        }
        else if (slot.projectilePrefab == null)
        {
            Debug.LogError(
                $"Assign a projectile prefab for {slot.displayName}.",
                this
            );
            return;
        }

        Camera aimCamera = Camera.main;

        if (aimCamera == null)
        {
            Debug.LogError("Tag the gameplay camera as MainCamera.", this);
            return;
        }

        Vector2 mouseScreen = Mouse.current.position.ReadValue();

        float distance = Mathf.Abs(
            aimCamera.transform.position.z - muzzle.position.z
        );

        Vector3 mouseWorld = aimCamera.ScreenToWorldPoint(
            new Vector3(mouseScreen.x, mouseScreen.y, distance)
        );

        Vector2 direction =
            (Vector2)mouseWorld - (Vector2)muzzle.position;

        if (direction.sqrMagnitude < 0.0001f)
            return;

        if (!CurrentWeapon.TryFire())
            return;

        if (slot.kind == WeaponKind.Shotgun)
            FireShotgun(slot, direction.normalized);
        else
            ShootProjectile(slot, direction.normalized);

        if (muzzleFlash != null)
        {
            muzzleFlash.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );

            muzzleFlash.Play(true);
        }
    }

    private void FireShotgun(WeaponSlot slot, Vector2 direction)
    {
        int pelletCount = Mathf.Max(1, slot.shotgunPelletCount);
        List<GameObject> pellets = new List<GameObject>();

        for (int i = 0; i < pelletCount; i++)
        {
            float t = pelletCount == 1
                ? 0.5f
                : i / (float)(pelletCount - 1);

            float angle = Mathf.Lerp(
                -slot.shotgunSpreadDegrees * 0.5f,
                slot.shotgunSpreadDegrees * 0.5f,
                t
            );

            Vector2 pelletDirection =
                (Quaternion.Euler(0f, 0f, angle) * direction).normalized;

            GameObject pellet = ShootProjectile(slot, pelletDirection);

            if (pellet != null)
                pellets.Add(pellet);
        }

        IgnorePelletCollisions(pellets);
    }

    private GameObject ShootProjectile(
        WeaponSlot slot,
        Vector2 direction
    )
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
        Transform owner = playerRoot != null ? playerRoot : transform.root;

        if (slot.kind == WeaponKind.Launcher)
        {
            GameObject launchedObject = Instantiate(
                slot.launcherProjectilePrefab,
                muzzle.position,
                rotation
            );

            ExplosiveBullet explosiveBullet =
                launchedObject.GetComponentInChildren<ExplosiveBullet>();

            if (explosiveBullet != null)
            {
                IgnorePlayerCollisions(launchedObject, owner);
                explosiveBullet.Launch(
                    direction,
                    slot.projectileSpeed,
                    owner
                );
            }
            else
            {
                Projectile launcherProjectile =
                    launchedObject.GetComponentInChildren<Projectile>();

                if (launcherProjectile != null)
                {
                    IgnorePlayerCollisions(launchedObject, owner);
                    launcherProjectile.Launch(
                        direction,
                        slot.projectileSpeed,
                        owner
                    );
                }
                else
                {
                    Rigidbody2D body =
                        launchedObject.GetComponentInChildren<Rigidbody2D>();

                    if (body != null)
                    {
                        IgnorePlayerCollisions(launchedObject, owner);
                        body.linearVelocity =
                            direction * slot.projectileSpeed;
                    }
                }
            }

            return launchedObject;
        }

        Projectile projectile = Instantiate(
            slot.projectilePrefab,
            muzzle.position,
            rotation
        );

        IgnorePlayerCollisions(projectile.gameObject, owner);
        projectile.Launch(direction, slot.projectileSpeed, owner);

        return projectile.gameObject;
    }

    private void IgnorePlayerCollisions(
        GameObject projectileObject,
        Transform owner
    )
    {
        Collider2D[] projectileColliders =
            projectileObject.GetComponentsInChildren<Collider2D>();

        Collider2D[] playerColliders =
            owner.GetComponentsInChildren<Collider2D>();

        foreach (Collider2D projectileCollider in projectileColliders)
        {
            foreach (Collider2D playerCollider in playerColliders)
            {
                if (projectileCollider != null && playerCollider != null)
                {
                    Physics2D.IgnoreCollision(
                        projectileCollider,
                        playerCollider
                    );
                }
            }
        }
    }

    private void IgnorePelletCollisions(List<GameObject> pellets)
    {
        for (int i = 0; i < pellets.Count; i++)
        {
            Collider2D[] firstColliders =
                pellets[i].GetComponentsInChildren<Collider2D>();

            for (int j = i + 1; j < pellets.Count; j++)
            {
                Collider2D[] secondColliders =
                    pellets[j].GetComponentsInChildren<Collider2D>();

                foreach (Collider2D first in firstColliders)
                {
                    foreach (Collider2D second in secondColliders)
                    {
                        if (first != null && second != null)
                            Physics2D.IgnoreCollision(first, second);
                    }
                }
            }
        }
    }

    private IEnumerator ReloadRoutine()
    {
        isReloading = true;

        int reloadingIndex = currentIndex;
        WeaponSlot slot = weaponSlots[reloadingIndex];

        Debug.Log($"Reloading {slot.displayName}...", this);

        yield return new WaitForSeconds(
            Mathf.Max(0f, slot.data.reloadTime)
        );

        runtimeWeapons[reloadingIndex].Reload();

        isReloading = false;
        reloadRoutine = null;

        Debug.Log(
            $"{slot.displayName} reloaded. " +
            $"Ammo: {runtimeWeapons[reloadingIndex].CurrentAmmo}",
            this
        );
    }

    private void OnDisable()
    {
        if (reloadRoutine != null)
        {
            StopCoroutine(reloadRoutine);
            reloadRoutine = null;
        }

        isReloading = false;
        fireInputReady = false;
    }

    private void OnGUI()
    {
        if (CurrentWeapon == null)
            return;

        if (CurrentWeapon.HasAmmo || isReloading)
        {
            reloadPromptStartTime = -1f;
            return;
        }

        float now = Time.unscaledTime;

        if (reloadPromptStartTime < 0f)
            reloadPromptStartTime = now;

        float interval = Mathf.Max(0.05f, reloadPromptBlinkInterval);
        int blinkStep = Mathf.FloorToInt(
            (now - reloadPromptStartTime) / interval
        );

        if (blinkStep % 2 != 0)
            return;

        const string message = "R to reload";

        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = reloadPromptFontSize
        };
        style.normal.textColor = reloadPromptColor;

        Vector2 size = style.CalcSize(new GUIContent(message));
        float x = (Screen.width - size.x) * reloadPromptX;
        float y = (Screen.height - size.y) * reloadPromptY;

        GUI.Label(new Rect(x, y, size.x, size.y), message, style);
    }
}