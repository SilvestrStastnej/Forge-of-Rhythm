using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class Controlz : MonoBehaviour
{
    public static event Action SmithStart;
    public static event Action AcceptPressed;
    public static event Action DeclinePressed;

    [SerializeField] private float stepDistance = 4.71f;
    [SerializeField] private float stepDuration = 0.08f;
    [SerializeField] private float turnDuration = 1f;
    [SerializeField] private LayerMask obstacleLayer;

    private Camera cam;
    [SerializeField] private Transform RayCam;
    private Rigidbody Rbody;
    private Transform Tbody;
    [SerializeField] private Transform Raycaster;
    [SerializeField] private GameObject CharTriggerSpot;
    public bool isInOrder = false;
    private bool isMoving = false;
    private bool isRotating = false;
    private bool isLooking = false;
    private bool isSmithing = false; // behem kovani je ovladani vypnute
    public bool YouGood = false;
    private GameControls controls;

    // hrac stoji u pultu, je otoceny k zakaznikovi a nediva se dolu (kvuli nastence)
    public bool DivaSeNaZakaznika =>
        YouGood && !isSmithing && !isLooking && Vector3.Dot(transform.forward, Vector3.back) > 0.7f;



    private void OnEnable()
    {
        SmithingManager.SmithEnd += flip;
        controls.Enable();
    }

    private void OnDisable()
    {
        SmithingManager.SmithEnd -= flip;
        controls.Disable();
    }

    private void OnDestroy()
    {
        controls.Dispose();
    }

    private void flip(VysledekKovani vysledek)
    {
        isInOrder = false;
        isSmithing = false;
    }

    IEnumerator SmoothRotation(float angle)
    {
        isRotating = true;
        float elapsed = 0f;

        Quaternion startRotation = Rbody.rotation;
        Quaternion endRotation = startRotation * Quaternion.Euler(0f, angle, 0f);

        while (elapsed < turnDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / turnDuration);

            Rbody.MoveRotation(Quaternion.Slerp(startRotation, endRotation, t));

            yield return null;
        }
        Rbody.MoveRotation(endRotation);
        isRotating = false;
    }

    IEnumerator SmoothLook()
    {
        isLooking = !isLooking;
        float elapsed = 0f;
        Quaternion angle = Quaternion.identity;


        if (isLooking)
            angle = Quaternion.Euler(40f, 0f, 0f);
        else
            angle = Quaternion.identity;

        Quaternion startRotation = cam.transform.localRotation;

        while (elapsed < turnDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / turnDuration);

            cam.transform.localRotation = Quaternion.Slerp(startRotation, angle, t);

            yield return null;
        }
        cam.transform.localRotation = angle;
    }

    IEnumerator SmoothMovement(Vector3 DecidingFactor)
    {
        isMoving = true;
        Vector3 startPosition = Rbody.position;
        Vector3 endPosition = startPosition + DecidingFactor * stepDistance;

        float elapsed = 0f;

        while (elapsed < stepDuration)
        {
            float t = Mathf.Clamp01(elapsed / stepDuration);

            elapsed += Time.deltaTime;

            Rbody.MovePosition(Vector3.Lerp(startPosition, endPosition, t));

            yield return null;
        }
        Rbody.MovePosition(endPosition);
        isMoving = false;
    }

    private void Awake()
    {
        controls = new GameControls();
        Rbody = GetComponent<Rigidbody>();
        Tbody = GetComponent<Transform>();
        cam = GetComponentInChildren<Camera>();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        var p = controls.Player;

        if (isSmithing)
            return;

        if (!isRotating && !isMoving && !isLooking)
        {
            if (p.Turn.WasPressedThisFrame())
                StartCoroutine(SmoothRotation(p.Turn.ReadValue<float>() * 90f));

            if (p.Move.WasPressedThisFrame())
            {
                float dir = p.Move.ReadValue<float>();
                if (dir > 0 && CheckPredeMnou())
                    StartCoroutine(SmoothMovement(Tbody.forward));
                else if (dir < 0 && CheckZaMnou())
                    StartCoroutine(SmoothMovement(-Tbody.forward));
            }
        }

        if (p.Look.WasPressedThisFrame() && !isRotating && !isMoving)
            StartCoroutine(SmoothLook());

        if (p.Interact.WasPressedThisFrame() && isInOrder && CheckKovadlina())
        {
            SmithStart?.Invoke();
            isSmithing = true; // az po startu, at chyba pri startu hrace nezamkne
        }

        if (YouGood)
        {
            if (p.Accept.WasPressedThisFrame())
                AcceptPressed?.Invoke();
            else if (p.Decline.WasPressedThisFrame())
                DeclinePressed?.Invoke();
        }
    }

    private bool CheckKovadlina()
    {
        return Physics.Raycast(cam.transform.position, cam.transform.forward, 4f, obstacleLayer);
    }

    private bool CheckPredeMnou()
    {
        return Physics.Raycast(
            Raycaster.position,
            Raycaster.forward,
            out RaycastHit hit,
            5f,
            obstacleLayer,
            QueryTriggerInteraction.Collide
        ) && hit.collider.isTrigger;
    }

    private bool CheckZaMnou()
    {
        return Physics.Raycast(
            Raycaster.position,
            -Raycaster.forward,
            out RaycastHit hit,
            5f,
            obstacleLayer,
            QueryTriggerInteraction.Collide
        ) && hit.collider.isTrigger;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject == CharTriggerSpot)
        {
            YouGood = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject == CharTriggerSpot)
        {
            YouGood = false;
        }
    }
}