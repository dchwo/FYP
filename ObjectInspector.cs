using UnityEngine;

public class ObjectInspector : MonoBehaviour
{
    [Header("Settings")]
    public float pickupRange = 3f;
    public float inspectDistance = 1.5f;
    public float rotateSpeed = 200f;
    public LayerMask inspectableLayer;

    public static bool IsInspecting { get; private set; }

    private Camera cam;
    private GameObject heldObject;
    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private Transform originalParent;
    private Rigidbody heldRb;

    void Start()
    {
        cam = Camera.main;
    }

    void Update()
    {
        if (!IsInspecting)
        {
            if (Physics.Raycast(cam.transform.position, cam.transform.forward,
                out RaycastHit hit, pickupRange, inspectableLayer))
            {
                if (Input.GetKeyDown(KeyCode.E))
                    StartInspect(hit.collider.gameObject);
            }
        }
        else
        {
            HandleInspectRotation();
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape))
                StopInspect();
        }
    }

    void StartInspect(GameObject obj)
    {
        IsInspecting = true;
        heldObject = obj;

        originalPosition = obj.transform.position;
        originalRotation = obj.transform.rotation;
        originalParent = obj.transform.parent;

        heldRb = obj.GetComponent<Rigidbody>();
        if (heldRb) heldRb.isKinematic = true;

        obj.transform.SetParent(cam.transform);
        obj.transform.localPosition = new Vector3(0f, 0f, inspectDistance);
        obj.transform.localRotation = Quaternion.identity;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void HandleInspectRotation()
    {
        // Mouse drag still works as fallback
        if (Input.GetMouseButton(0))
        {
            float rotX = Input.GetAxis("Mouse X") * rotateSpeed * Time.deltaTime;
            float rotY = Input.GetAxis("Mouse Y") * rotateSpeed * Time.deltaTime;
            heldObject.transform.Rotate(cam.transform.up, -rotX, Space.World);
            heldObject.transform.Rotate(cam.transform.right, rotY, Space.World);
        }
    }

    public void TryInspectFromHandTracking()
    {
        if (Physics.Raycast(cam.transform.position, cam.transform.forward,
            out RaycastHit hit, pickupRange, inspectableLayer))
        {
            StartInspect(hit.collider.gameObject);
        }
    }

    // Called by HandTrackingReceiver with palm position delta
    public void RotateFromHand(float deltaX, float deltaY, float sensitivity)
    {
        if (heldObject == null) return;

        // Hand moves left/right = rotate around Y axis
        // Hand moves up/down = rotate around X axis
        float rotY = -deltaX * sensitivity;
        float rotX = -deltaY * sensitivity;

        heldObject.transform.Rotate(cam.transform.up, rotY, Space.World);
        heldObject.transform.Rotate(cam.transform.right, rotX, Space.World);
    }

    public void StopInspect()
    {
        IsInspecting = false;
        heldObject.transform.SetParent(originalParent);
        heldObject.transform.position = originalPosition;
        heldObject.transform.rotation = originalRotation;
        if (heldRb) heldRb.isKinematic = false;
        heldObject = null;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}