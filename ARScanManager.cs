using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ARScanManager : MonoBehaviour
{
    [Header("AR Components")]
    [SerializeField] private ARPlaneManager planeManager;
    [SerializeField] private ARWorldGenerator worldGenerator;

    [Header("Scanning UI")]
    [SerializeField] private Button scanButton;
    [SerializeField] private TMP_Text scanButtonText;
    [SerializeField] private TMP_Text scanStatusText;

    [Header("Gameplay UI")]
    [SerializeField] private GameObject joystickUI;
    [SerializeField] private GameObject jumpButtonUI;

    [Header("Scan Settings")]
    [SerializeField] private int minimumPlanes = 1;

    private readonly List<ARPlane> scannedPlanes =
        new List<ARPlane>();

    private GameObject frozenPlanesRoot;

    public bool IsScanning { get; private set; }
    public bool ScanCompleted { get; private set; }

    private void OnEnable()
    {
        if (scanButton != null)
            scanButton.onClick.AddListener(ToggleScanning);
    }

    private void OnDisable()
    {
        if (scanButton != null)
            scanButton.onClick.RemoveListener(ToggleScanning);
    }

    private void Start()
    {
        if (planeManager == null)
            return;

        planeManager.requestedDetectionMode = PlaneDetectionMode.None;
        planeManager.enabled = false;

        IsScanning = false;
        ScanCompleted = false;

        SetGameplayUI(false);
        SetScanningUI(true);

        if (scanButtonText != null)
            scanButtonText.text = "Start Scan";

        if (scanStatusText != null)
            scanStatusText.text = "Press Start Scan to begin.";
    }

    //Show or hide gameplay controls
    private void SetGameplayUI(bool visible)
    {
        if (joystickUI != null)
            joystickUI.SetActive(visible);

        if (jumpButtonUI != null)
            jumpButtonUI.SetActive(visible);
    }

    //Show or hide scanning controls
    private void SetScanningUI(bool visible)
    {
        if (scanButton != null)
            scanButton.gameObject.SetActive(visible);

        if (scanStatusText != null)
            scanStatusText.gameObject.SetActive(visible);
    }

    //Start or finish scanning
    private void ToggleScanning()
    {
        if (ScanCompleted)
            return;

        if (IsScanning)
            FinishScanning();
        else
            StartScanning();
    }

    //Enable AR plane detection
    private void StartScanning()
    {
        if (planeManager == null)
            return;

        scannedPlanes.Clear();

        if (frozenPlanesRoot != null)
            Destroy(frozenPlanesRoot);

        planeManager.requestedDetectionMode =
            PlaneDetectionMode.Horizontal |
            PlaneDetectionMode.Vertical;

        planeManager.enabled = true;

        IsScanning = true;

        if (scanButtonText != null)
            scanButtonText.text = "Finish Scan";

        if (scanStatusText != null)
            scanStatusText.text = "Move your phone to scan the area.";

        SetGameplayUI(false);
    }


    private void Update()
    {
        if (!IsScanning)
            return;

        UpdateDetectedPlanes();
        UpdateScanStatus();
    }

    //Store detected planes
    private void UpdateDetectedPlanes()
    {
        foreach (ARPlane plane in planeManager.trackables)
        {
            if (plane == null ||
                plane.trackingState != TrackingState.Tracking)
                continue;

            if (!scannedPlanes.Contains(plane))
                scannedPlanes.Add(plane);
        }
    }

    //Display the number of scanned planes
    private void UpdateScanStatus()
    {
        int horizontal = 0;
        int vertical = 0;

        foreach (ARPlane plane in scannedPlanes)
        {
            if (plane == null ||
                plane.trackingState != TrackingState.Tracking)
                continue;

            if (plane.alignment == PlaneAlignment.HorizontalUp ||
                plane.alignment == PlaneAlignment.HorizontalDown)
            {
                horizontal++;
            }
            else if (plane.alignment == PlaneAlignment.Vertical)
            {
                vertical++;
            }
        }

        if (scanStatusText != null)
        {
            scanStatusText.text =
                "Scanning Environment..." +
                "\nHorizontal: " + horizontal +
                "\nVertical: " + vertical +
                "\nTotal: " + (horizontal + vertical);
        }
    }

    //Stop scanning and generate the world
    private void FinishScanning()
    {
        UpdateDetectedPlanes();

        int activePlanes = 0;

        foreach (ARPlane plane in scannedPlanes)
        {
            if (plane != null &&
                plane.trackingState == TrackingState.Tracking)
            {
                activePlanes++;
            }
        }

        if (activePlanes < minimumPlanes)
        {
            if (scanStatusText != null)
                scanStatusText.text = "Scan more of your surroundings before finishing.";

            return;
        }

        FreezeDetectedPlanes();

        planeManager.requestedDetectionMode = PlaneDetectionMode.None;
        planeManager.enabled = false;

        IsScanning = false;
        ScanCompleted = true;

        //Generate platforms and spawn the player
        if (worldGenerator != null && frozenPlanesRoot != null)
        {
            worldGenerator.GenerateWorld(frozenPlanesRoot.transform);
        }

        //Hide original AR plane visuals
        foreach (ARPlane plane in planeManager.trackables)
        {
            if (plane != null)
                plane.gameObject.SetActive(false);
        }

        //Remove temporary frozen planes
        if (frozenPlanesRoot != null)
        {
            Destroy(frozenPlanesRoot);
            frozenPlanesRoot = null;
        }

        SetScanningUI(false);
        SetGameplayUI(true);
    }


    //Copy the scanned plane meshes
    private void FreezeDetectedPlanes()
    {
        frozenPlanesRoot = new GameObject("Frozen Scanned Planes");

        foreach (ARPlane plane in scannedPlanes)
        {
            if (plane == null ||
                plane.trackingState != TrackingState.Tracking)
                continue;

            bool isHorizontal =
                plane.alignment == PlaneAlignment.HorizontalUp ||
                plane.alignment == PlaneAlignment.HorizontalDown;

            string planeName = isHorizontal
                ? "Frozen Horizontal Plane"
                : "Frozen Vertical Plane";

            MeshFilter[] filters =
                plane.GetComponentsInChildren<MeshFilter>();

            foreach (MeshFilter filter in filters)
            {
                if (filter.sharedMesh == null)
                    continue;

                GameObject frozenObject = new GameObject(planeName);

                frozenObject.transform.SetParent(
                    frozenPlanesRoot.transform,
                    false
                );

                frozenObject.transform.position = filter.transform.position;
                frozenObject.transform.rotation = filter.transform.rotation;
                frozenObject.transform.localScale = filter.transform.lossyScale;

                MeshFilter newFilter =
                    frozenObject.AddComponent<MeshFilter>();

                newFilter.sharedMesh = Instantiate(filter.sharedMesh);
            }

            //Hide the original plane visuals
            foreach (MeshRenderer renderer in
                     plane.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.enabled = false;
            }
        }
    }
}
