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
        {
            Debug.LogError("AR Plane Manager is missing!");
            return;
        }

        //Do not detect planes when the game starts
        planeManager.requestedDetectionMode =
            PlaneDetectionMode.None;

        planeManager.enabled = false;

        //Initial UI state
        IsScanning = false;
        ScanCompleted = false;

        SetGameplayUI(false);
        SetScanningUI(true);

        if (scanButtonText != null)
            scanButtonText.text = "Start Scan";

        if (scanStatusText != null)
            scanStatusText.text = "Press Start Scan to begin.";

        Debug.Log("AR scanning is disabled. Waiting for player.");
    }

    private void SetGameplayUI(bool visible)
    {
        if (joystickUI != null)
            joystickUI.SetActive(visible);

        if (jumpButtonUI != null)
            jumpButtonUI.SetActive(visible);
    }

    //Make the scan UI visible
    private void SetScanningUI(bool visible)
    {
        if (scanButton != null)
            scanButton.gameObject.SetActive(visible);

        if (scanStatusText != null)
            scanStatusText.gameObject.SetActive(visible);
    }

    //Scaning control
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

        scannedPlanes.Clear();

        if (frozenPlanesRoot != null)
            Destroy(frozenPlanesRoot);

        //Enable AR plane detection only now
        planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal | PlaneDetectionMode.Vertical;

        planeManager.enabled = true;

        IsScanning = true;

        if (scanButtonText != null)
            scanButtonText.text = "Finish Scan";

        if (scanStatusText != null)
            scanStatusText.text = "Move your phone to scan the area.";

        //Keep gameplay controls hidden
        SetGameplayUI(false);
    }

    private void Update()
    {
        if (!IsScanning)
            return;

        UpdateDetectedPlanes();
        UpdateScanStatus();
    }

    //So for each plane detected we put it in the array
    private void UpdateDetectedPlanes()
    {
        foreach (ARPlane plane in planeManager.trackables)
        {
            if (plane == null || plane.trackingState != TrackingState.Tracking)
                continue;

            if (!scannedPlanes.Contains(plane))
            {
                scannedPlanes.Add(plane);
            }
        }
    }

    //This take the array and slot them of either vertical or horiznotal plane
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
            {
                activePlanes++;
            }
        }
        //To make player scan more of their surround for a better play area
        if (activePlanes < minimumPlanes)
        {
            return;
        }

        //Copy scanned meshes before stopping detection
        FreezeDetectedPlanes();

        //Stop AR plane detection.
        planeManager.requestedDetectionMode =
            PlaneDetectionMode.None;

        planeManager.enabled = false;

        IsScanning = false;
        ScanCompleted = true;

       //Generate the platforms and player
    if (worldGenerator != null && frozenPlanesRoot != null)
    {
        worldGenerator.GenerateWorld(
            frozenPlanesRoot.transform
        );

        //Find the newly generated player
        Transform generatedWorld =
            worldGenerator.GetGeneratedWorld();

        if (generatedWorld != null)
        {
            Playermovement playerMovement =
                generatedWorld.GetComponentInChildren<Playermovement>();

            //Find the Jump button
            Button jumpButton =
                jumpButtonUI.GetComponent<Button>();

            if (playerMovement != null && jumpButton != null)
            {
                //Remove previous listeners to avoid duplicates buttons
                jumpButton.onClick.RemoveAllListeners();

                //Connect Jump button to the generated player
                jumpButton.onClick.AddListener(playerMovement.Jump);
            }
        }
    }
        //Hide original AR plane visuals
        foreach (ARPlane plane in planeManager.trackables)
        {
            if (plane != null)
                plane.gameObject.SetActive(false);
        }

        //Remove temporary frozen plane objects
        if (frozenPlanesRoot != null)
        {
            Destroy(frozenPlanesRoot);
            frozenPlanesRoot = null;
        }

        //Hide scanning UI
        SetScanningUI(false);

        //Show gameplay controls
        SetGameplayUI(true);
    }

    private void FreezeDetectedPlanes()
    {
        frozenPlanesRoot =
            new GameObject("Frozen Scanned Planes");

        int copiedMeshes = 0;
        //Takes the plane store in the array check if their are horizontal or vetical then copy them using different names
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

                GameObject frozenObject =
                    new GameObject(planeName);

                frozenObject.transform.SetParent(
                    frozenPlanesRoot.transform,
                    false
                );

                frozenObject.transform.position =
                    filter.transform.position;

                frozenObject.transform.rotation =
                    filter.transform.rotation;

                frozenObject.transform.localScale =
                    filter.transform.lossyScale;

                MeshFilter newFilter =
                    frozenObject.AddComponent<MeshFilter>();

                newFilter.sharedMesh =
                    Instantiate(filter.sharedMesh);

                copiedMeshes++;
            }

            //Hide original plane visuals
            foreach (MeshRenderer renderer in
                     plane.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.enabled = false;
            }
        }
    }
}
