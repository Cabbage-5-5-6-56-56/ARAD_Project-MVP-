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

    [Header("Scan Settings")]
    [SerializeField] private int minimumPlanes = 5; 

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
        {
            Debug.LogError("AR Plane Manager is missing!");
            return;
        }

        if (scanButtonText != null)
            scanButtonText.text = "Start Scan";

        if (scanStatusText != null)
            scanStatusText.text = "Press Start Scan to begin.";
    }

    private void ToggleScanning()
    {
        if (!IsScanning && !ScanCompleted)
        {
            StartScanning();
        }
        else if (IsScanning)
        {
            FinishScanning();
        }
    }

    private void StartScanning()
    {
        if (planeManager == null)
            return;

        if (frozenPlanesRoot != null)
            Destroy(frozenPlanesRoot);

        scannedPlanes.Clear();

        planeManager.enabled = true;

        planeManager.requestedDetectionMode =
            PlaneDetectionMode.Horizontal |
            PlaneDetectionMode.Vertical;

        IsScanning = true;
        ScanCompleted = false;

        if (scanButtonText != null)
            scanButtonText.text = "Scanning... (Finish Scan)";

        if (scanStatusText != null)
            scanStatusText.text = "Move your phone to scan the area.";

        Debug.Log("Scanning started!");
    }

    private void Update()
    {
        if (!IsScanning)
            return;

        UpdateDetectedPlanes();
        UpdateScanStatus();
    }

    private void UpdateDetectedPlanes()
    {
        foreach (ARPlane plane in planeManager.trackables)
        {
            if (plane.trackingState != TrackingState.Tracking)
                continue;

            if (!scannedPlanes.Contains(plane))
            {
                scannedPlanes.Add(plane);
                Debug.Log("Detected plane: " + plane.alignment);
            }
        }
    }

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
                horizontal++;
            else if (plane.alignment == PlaneAlignment.Vertical)
                vertical++;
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

    private void FinishScanning()
    {
        UpdateDetectedPlanes();

        int activePlanes = 0;

        foreach (ARPlane plane in scannedPlanes)
        {
            if (plane != null &&
                plane.trackingState == TrackingState.Tracking)
                activePlanes++;
        }

        if (activePlanes < minimumPlanes)
        {
            Debug.LogWarning("Not enough planes detected!");
            return;
        }

        FreezeDetectedPlanes();

        planeManager.requestedDetectionMode =
            PlaneDetectionMode.None;

        IsScanning = false;
        ScanCompleted = true;

        if (worldGenerator != null)
        {
            worldGenerator.GenerateWorld(frozenPlanesRoot.transform);
        }

        if (scanButtonText != null)
            scanButtonText.text = "Scan Complete";

        if (scanButton != null)
            scanButton.interactable = false;

        if (scanStatusText != null)
            scanStatusText.text =
                "Scan Complete!\nSurfaces detected: " + activePlanes;

        Debug.Log("Scanning finished. Plane detection stopped.");
    }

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

                MeshRenderer sourceRenderer =
                    filter.GetComponent<MeshRenderer>();

                if (sourceRenderer == null)
                    continue;

                GameObject frozenPlaneObject =
                    new GameObject(planeName);

                frozenPlaneObject.transform.SetParent(
                    frozenPlanesRoot.transform
                );

                frozenPlaneObject.transform.position =
                    filter.transform.position;

                frozenPlaneObject.transform.rotation =
                    filter.transform.rotation;

                frozenPlaneObject.transform.localScale =
                    filter.transform.lossyScale;

                MeshFilter newFilter =
                    frozenPlaneObject.AddComponent<MeshFilter>();

                MeshRenderer newRenderer =
                    frozenPlaneObject.AddComponent<MeshRenderer>();

                newFilter.sharedMesh =
                    Instantiate(filter.sharedMesh);

                newRenderer.sharedMaterials =
                    sourceRenderer.sharedMaterials;

                newRenderer.shadowCastingMode =
                    sourceRenderer.shadowCastingMode;

                newRenderer.receiveShadows =
                    sourceRenderer.receiveShadows;
            }

            foreach (MeshRenderer renderer in
                    plane.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.enabled = false;
            }
        }
    }
}
