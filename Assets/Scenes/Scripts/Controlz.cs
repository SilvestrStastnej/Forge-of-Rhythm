using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class Controlz : MonoBehaviour
{
    public static event Action SmithStart;
    public static event Action AcceptPressed;
    public static event Action DeclinePressed;
    public static event Action<bool> ObchodOtevren; // true = otevrit, false = zavrit
    public static event Action<int> ObchodPosun;    // -1 predchozi, 1 dalsi produkt
    public static event Action ObchodKoupit;
    public static event Action HrebikZatlouct;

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
    private bool isShopping = false; // otevreny obchod: A/D listuje, 1 kupuje, E zavira
    public bool YouGood = false;
    private GameControls controls;
    private Pribijeni pribijeni; // koupenou vec hrac pribiji, funguje jen E

    // hrac stoji u pultu, je otoceny k zakaznikovi a nediva se dolu (kvuli nastence)
    public bool DivaSeNaZakaznika =>
        YouGood && !isSmithing && !isLooking && Vector3.Dot(transform.forward, Vector3.back) > 0.7f;

    // policko pred stankem Obchod
    private static readonly Vector3 PolickoObchodu = new Vector3(-4.71f, 0f, 18.84f);

    // hrac stoji pred stankem a diva se na nej, muze otevrit obchod
    public bool DivaSeNaObchod
    {
        get
        {
            Vector3 odPolicka = transform.position - PolickoObchodu;
            odPolicka.y = 0f;
            return odPolicka.sqrMagnitude < 0.25f && !isSmithing && !isLooking && !isMoving && !isRotating
                && Vector3.Dot(transform.forward, Vector3.forward) > 0.7f;
        }
    }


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
        Obchod.Vytvor(this);
        pribijeni = Pribijeni.Vytvor(cam);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        var p = controls.Player;

        if (isSmithing)
            return;

        if (pribijeni.Bezi)
        {
            if (p.Interact.WasPressedThisFrame())
                HrebikZatlouct?.Invoke();
            return;
        }

        if (isShopping)
        {
            OvladaniObchodu(p);
            return;
        }

        if (p.Interact.WasPressedThisFrame() && DivaSeNaObchod)
        {
            isShopping = true;
            ObchodOtevren?.Invoke(true);
            return;
        }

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

    // hrac v obchode stoji na miste, klavesy patri obchodu
    private void OvladaniObchodu(GameControls.PlayerActions p)
    {
        if (p.Interact.WasPressedThisFrame())
        {
            isShopping = false;
            ObchodOtevren?.Invoke(false);
        }
        else if (p.Turn.WasPressedThisFrame())
            ObchodPosun?.Invoke(p.Turn.ReadValue<float>() > 0f ? 1 : -1);
        else if (p.Accept.WasPressedThisFrame())
            ObchodKoupit?.Invoke();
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