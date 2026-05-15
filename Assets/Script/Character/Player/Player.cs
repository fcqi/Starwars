using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.WSA;

[RequireComponent(typeof(Rigidbody2D))]
public class Player : Character
{
    [SerializeField] StatsBar_HUD starsBar_HUD;
    [SerializeField] bool regeneratingHealth = true;
    [SerializeField] float healthRegenerateTime;
    [SerializeField, Range(0f, 1f)] float healthRegeneratePercent;
    [SerializeField] PlayerInput input;
    [SerializeField] float moveSpeed = 5f;
    [SerializeField] float paddingX = 0.5f;
    [SerializeField] float paddingY = 0.5f;
    [SerializeField] float accelerationTime = 3f;
    [SerializeField] float decelerationTime = 3f;
    [SerializeField] float moveRotationAngle = 50f;
    [SerializeField] float fireInterval = 0.2f;
    [SerializeField] AudioData[] projectileLaunchSFX;
    [SerializeField] GameObject projectile1;
    [SerializeField] GameObject projectile2;
    [SerializeField] GameObject projectile3;
    [SerializeField] GameObject projectileOverdrive;
    [SerializeField,Range(0,2)] int weaponLevel = 1;
    [SerializeField] Transform muzzleMiddle;
    [SerializeField] Transform muzzleTop;
    [SerializeField] Transform muzzleBottom;

    [SerializeField] float overdriveFireFactor = 1.2f;
    [SerializeField] float overdriveSpeedFactor = 1.2f;

    bool isOverdriving = false;

    WaitForSeconds waitForFireInterval;
    WaitForSeconds waitHealthRegenerateTime;
    WaitForSeconds waitForOverdriveFireInterval;

    float slowMotionDuration = 0.8f;

    Vector2 moveDirection;

    Coroutine moveCoroutine;
    Coroutine healthRegenerateCoroutine;
    new Rigidbody2D rigidbody;

    MissileSystem missile;

    void Awake()
    {
        rigidbody = GetComponent<Rigidbody2D>();
        rigidbody.gravityScale = 0f;
        missile = GetComponent<MissileSystem>();

        waitForFireInterval = new WaitForSeconds(fireInterval);
        waitForOverdriveFireInterval = new WaitForSeconds(fireInterval / overdriveFireFactor);
        waitHealthRegenerateTime = new WaitForSeconds(healthRegenerateTime);
    }

    protected override void OnEnable()
    {
        base.OnEnable();

        input.onMove += Move;
        input.onStopMove += StopMove;
        input.onFire += Fire;
        input.onStopFire += StopFire;
        input.onOverdrive += Overdrive;
        input.onLaunchMissile += LaunchMissile;

        PlayerOverdrive.on += OverdriveOn;
        PlayerOverdrive.off += OverdriveOff;
    }

    void OnDisable()
    {
        input.onMove -= Move;
        input.onStopMove -= StopMove;
        input.onFire -= Fire;
        input.onStopFire -= StopFire;
        input.onOverdrive -= Overdrive;
        input.onLaunchMissile -= LaunchMissile;
        PlayerOverdrive.on -= OverdriveOn;
        PlayerOverdrive.off -= OverdriveOff;
    }


    void Start()
    {
        starsBar_HUD.Initialize(health, maxHealth);
        input.EnableGameplayInput();
    }

    void Update()
    {
        transform.position = Viewport.Instance.PlayerMoveablePosition(transform.position, paddingX, paddingY);
    }

    override public void TakeDamage(float damage)
    {
        base.TakeDamage(damage);
        starsBar_HUD.UpdateStats(health, maxHealth);

        if (gameObject.activeSelf)
        {
            Move(moveDirection);
            
            if (regeneratingHealth)
            {
                if (healthRegenerateCoroutine != null)
                {
                    StopCoroutine(healthRegenerateCoroutine);
                }

                healthRegenerateCoroutine = StartCoroutine(HealthRegenerateCoroutine(waitHealthRegenerateTime, healthRegeneratePercent));
            }
        }
    }

    public override void RestoreHealth(float value)
    {
        base.RestoreHealth(value);
        starsBar_HUD.UpdateStats(health, maxHealth);
    }

    public override void Die()
    {
        GameManager.onGameOver?.Invoke();
        GameManager.GameState = GameState.GameOver;
        starsBar_HUD.UpdateStats(0f, maxHealth);
        base.Die();
    }

    void Move(Vector2 moveInput)
    {
        moveDirection = moveInput.normalized;
        if(moveCoroutine != null)
        {
            StopCoroutine(moveCoroutine);
        }

        moveCoroutine = StartCoroutine(MoveCoroutine(accelerationTime, moveInput.normalized * moveSpeed,Quaternion.AngleAxis(moveRotationAngle * moveInput.y, Vector3.right)));
        StartCoroutine(nameof(MovePositionLimitCoroutine));
    }

    void StopMove()
    {
        if(moveCoroutine != null)
        {
            StopCoroutine(moveCoroutine);
        }
        moveCoroutine = StartCoroutine(MoveCoroutine(decelerationTime, Vector2.zero, Quaternion.identity));
        StopCoroutine(nameof(MovePositionLimitCoroutine));
    }

    IEnumerator MoveCoroutine(float time, Vector2 moveVelocity, Quaternion moveRotation)
    {

        float t = 0f;
        Vector2 previousVelocity = rigidbody.velocity;
        Quaternion previousRotation = transform.rotation;

        while (t < time)
        {
            t += Time.fixedDeltaTime / time;
            rigidbody.velocity = Vector2.Lerp(previousVelocity , moveVelocity, t/ time);
            transform.rotation = Quaternion.Lerp(previousRotation, moveRotation, t / time);

            yield return new WaitForFixedUpdate();
        }
    }
    IEnumerator MovePositionLimitCoroutine()
    {
        while (true)
        {
            transform.position = Viewport.Instance.PlayerMoveablePosition(transform.position, paddingX, paddingY);
            yield return null;
        }
    }

    void Fire()
    {
        StartCoroutine(nameof(FireCoroutine));
    }

    void StopFire()
    {
        StopCoroutine(nameof(FireCoroutine));
    }

    IEnumerator FireCoroutine()
    {
        while (true)
        {
            switch (weaponLevel)
            {
                case 0:
                    PoolManager.Release(isOverdriving ? projectileOverdrive : projectile1, muzzleMiddle.position);
                    break;
                case 1:
                    PoolManager.Release(isOverdriving ? projectileOverdrive : projectile1, muzzleTop.position);
                    PoolManager.Release(isOverdriving ? projectileOverdrive : projectile1, muzzleBottom.position);
                    break;
                case 2:
                    PoolManager.Release(isOverdriving ? projectileOverdrive : projectile1, muzzleMiddle.position);
                    PoolManager.Release(isOverdriving ? projectileOverdrive : projectile2, muzzleTop.position);
                    PoolManager.Release(isOverdriving ? projectileOverdrive : projectile3, muzzleBottom.position);
                    break;
                default:
                    break;

            }

            AudioManager.Instance.PlayRandomSFX(projectileLaunchSFX);

            // yield return isOverdriving ? waitForOverdriveFireInterval : waitForFireInterval;相当于下面的代码
            if(isOverdriving)
            {
                yield return waitForOverdriveFireInterval;
            }
            else
            {
                yield return waitForFireInterval;
            }
        }
    }

    GameObject Projectile()
    {
        // if(isOverdriving)
        // {
        //     return projectileOverdrive;
        // }
        // else
        // {
        //     return projectile1;
        // }
        return isOverdriving ? projectileOverdrive : projectile1;//三元表达式，相当于上面的代码
    }

    void Overdrive()
    {
        if(!PlayerEnergy.Instance.IsEnough(PlayerEnergy.MAX)) return;

         PlayerOverdrive.on.Invoke();

    }

    void OverdriveOn()
    {
        isOverdriving = true;
        moveSpeed *= overdriveSpeedFactor;
        TimeManager.Instance.BulletTime(slowMotionDuration, 5f, slowMotionDuration); // Slow down time
    }

    void OverdriveOff()
    {
        isOverdriving = false;
        moveSpeed /= overdriveSpeedFactor;
    }

    void LaunchMissile()
    {
        missile.Launch(muzzleMiddle);
    }

}
