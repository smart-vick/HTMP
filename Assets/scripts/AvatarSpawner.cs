using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.InputSystem;

[RequireComponent(typeof(ARRaycastManager))]
[RequireComponent(typeof(ARPlaneManager))]
public class AvatarSpawner : MonoBehaviour
{
    [Header("Avatar")]
    [SerializeField] private GameObject avatarPrefab;

    [Header("Audio")]
    [SerializeField] private AudioClip performanceClip;

    [Header("UI")]
    [SerializeField] private GameObject scanningUI;

    private ARRaycastManager _raycastManager;
    private ARPlaneManager _planeManager;
    private GameObject _spawnedAvatar;
    private AudioSource _audioSource;
    private bool _planeDetected = false;
    private static readonly List<ARRaycastHit> Hits = new List<ARRaycastHit>();

    void Awake()
    {
        _raycastManager = GetComponent<ARRaycastManager>();
        _planeManager = GetComponent<ARPlaneManager>();
    }

    void OnEnable()
    {
        _planeManager.trackablesChanged.AddListener(OnPlanesChanged);
    }

    void OnDisable()
    {
        _planeManager.trackablesChanged.RemoveListener(OnPlanesChanged);
    }

    void Update()
    {
        if (!_planeDetected) return;
        HandleInput();
    }

    private void OnPlanesChanged(ARTrackablesChangedEventArgs<ARPlane> args)
    {
        if (!_planeDetected && args.added.Count > 0)
        {
            _planeDetected = true;
            if (scanningUI != null) scanningUI.SetActive(false);
            Debug.Log("[StepIn] Floor detected. Tap to spawn artist.");
        }
    }

    private void HandleInput()
    {
        Vector2 inputPos = Vector2.zero;
        bool inputDetected = false;

        // Touch — iPhone
        if (Touchscreen.current != null)
        {
            var touch = Touchscreen.current.primaryTouch;
            if (touch.press.wasPressedThisFrame)
            {
                inputPos = touch.position.ReadValue();
                inputDetected = true;
            }
        }

        // Mouse — Editor simulation
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            inputPos = Mouse.current.position.ReadValue();
            inputDetected = true;
        }

        if (inputDetected)
            TrySpawnAvatar(inputPos);
    }

    private void TrySpawnAvatar(Vector2 screenPosition)
    {
        if (!_raycastManager.Raycast(screenPosition, Hits, TrackableType.PlaneWithinPolygon))
        {
            Debug.Log("[StepIn] Raycast missed — tap on detected floor.");
            return;
        }

        Pose hitPose = Hits[0].pose;

        if (_spawnedAvatar != null)
            Destroy(_spawnedAvatar);

        _spawnedAvatar = Instantiate(avatarPrefab, hitPose.position, hitPose.rotation);
        FaceCamera(_spawnedAvatar.transform);
        PlayPerformanceAudio(_spawnedAvatar);

        Debug.Log($"[StepIn] Artist spawned at {hitPose.position}");
    }

    private void FaceCamera(Transform target)
    {
        Vector3 direction = Camera.main.transform.position - target.position;
        direction.y = 0f;
        if (direction != Vector3.zero)
            target.rotation = Quaternion.LookRotation(direction);
    }

    private void PlayPerformanceAudio(GameObject avatar)
    {
        if (performanceClip == null) return;
        _audioSource = avatar.GetComponent<AudioSource>();
        if (_audioSource == null)
            _audioSource = avatar.AddComponent<AudioSource>();
        _audioSource.clip = performanceClip;
        _audioSource.spatialBlend = 1.0f;
        _audioSource.minDistance = 0.5f;
        _audioSource.maxDistance = 10f;
        _audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
        _audioSource.loop = true;
        _audioSource.Play();
    }
}