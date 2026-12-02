using System;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class PlaySoundOnInteraction : MonoBehaviour
{
    public enum TriggerMode
    {
        CollisionAny,
        CollisionSpecificObject,
        SpecificElapsedTime,
        SpecificClockTime
    }

    [Header("Audio Settings")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip audioClip;
    [SerializeField] private bool playOnlyOnce = false;

    [Header("Trigger Mode")]
    [SerializeField] private TriggerMode triggerMode = TriggerMode.CollisionAny;

    [Header("Collision Settings (2D & 3D)")]
    [Tooltip("Used when Trigger Mode is set to Collision Specific Object.")]
    [SerializeField] private GameObject specificTargetObject;

    [Header("Elapsed Time Settings")]
    [Tooltip("Seconds after this object is enabled/starts before playing.")]
    [SerializeField] private float delayInSeconds = 2f;

    [Header("Clock Time Settings (24-Hour)")]
    [Tooltip("Used when Trigger Mode is set to Specific Clock Time.")]
    [SerializeField] [Range(0, 23)] private int targetHour = 12;
    [SerializeField] [Range(0, 59)] private int targetMinute = 0;
    [SerializeField] [Range(0, 59)] private int targetSecond = 0;

    private bool hasPlayed = false;
    private float elapsedTimer = 0f;
    private bool clockTriggeredToday = false;
    private int lastCheckedDay = -1;

    private void Awake()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        // Prevent automatic playback unless intentionally configured on the AudioSource
        audioSource.playOnAwake = false;
    }

    private void OnEnable()
    {
        elapsedTimer = 0f;
        lastCheckedDay = DateTime.Now.DayOfYear;
        clockTriggeredToday = false;
    }

    private void Update()
    {
        if (hasPlayed && playOnlyOnce)
        {
            return;
        }

        if (triggerMode == TriggerMode.SpecificElapsedTime)
        {
            elapsedTimer += Time.deltaTime;
            if (elapsedTimer >= delayInSeconds)
            {
                TryPlaySound();
            }
        }
        else if (triggerMode == TriggerMode.SpecificClockTime)
        {
            DateTime now = DateTime.Now;
            if (now.DayOfYear != lastCheckedDay)
            {
                lastCheckedDay = now.DayOfYear;
                clockTriggeredToday = false;
            }

            if (!clockTriggeredToday &&
                now.Hour == targetHour &&
                now.Minute == targetMinute &&
                now.Second >= targetSecond)
            {
                clockTriggeredToday = true;
                TryPlaySound();
            }
        }
    }

    // 3D Collisions (requires Collider on both objects; Rigidbody on at least one)
    private void OnCollisionEnter(Collision collision)
    {
        if (triggerMode == TriggerMode.CollisionAny)
        {
            TryPlaySound();
        }
        else if (triggerMode == TriggerMode.CollisionSpecificObject)
        {
            if (specificTargetObject != null && collision.gameObject == specificTargetObject)
            {
                TryPlaySound();
            }
        }
    }

    // 2D Collisions (requires Collider2D on both objects; Rigidbody2D on at least one)
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (triggerMode == TriggerMode.CollisionAny)
        {
            TryPlaySound();
        }
        else if (triggerMode == TriggerMode.CollisionSpecificObject)
        {
            if (specificTargetObject != null && collision.gameObject == specificTargetObject)
            {
                TryPlaySound();
            }
        }
    }

    public void TryPlaySound()
    {
        if (hasPlayed && playOnlyOnce)
        {
            return;
        }

        if (audioSource == null || audioClip == null)
        {
            return;
        }

        audioSource.PlayOneShot(audioClip);
        hasPlayed = true;
    }

    public void ResetPlayedState()
    {
        hasPlayed = false;
        elapsedTimer = 0f;
        clockTriggeredToday = false;
    }
}