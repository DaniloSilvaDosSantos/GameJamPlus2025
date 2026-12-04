using System.Collections;
using UnityEngine.InputSystem;
using NUnit.Framework.Constraints;
using UnityEngine;

public class PlayerControl : MonoBehaviour
{
    [Header("Declaração de objetos")]
    [SerializeField] private Transform Camera;
    [SerializeField] private GameObject jumpscareAnim;
    [SerializeField] private Rigidbody RB;
    [SerializeField] private LayerMask Mobs;
    [SerializeField] private LayerMask Default;
    public InputActionAsset InputActions;

    //"Declaração de Inputs"
    private InputAction moveDir;
    private InputAction lookDir;
    private InputAction jumpButton;
    private InputAction attButton;
    private InputAction aimButton;
    private InputAction sprintButton;

    private Vector2 LookAngle;
    private Vector2 MoveAngle;

    [Header("Sensibilidade do Olhar")]
    [SerializeField] private float lookSensX = 50f;
    [SerializeField] private float lookSensY = 50f;

    [Header("Feld of View")]
    [SerializeField] private float fovMin = 50f;
    [SerializeField] private float fovMax = 70f;

    [Header("Cam Shake")]
    private Vector3 startCamPos;
    private Vector3 randomBob;
    private Vector3 targetShake;
    private float shakeAmount = 0f;
    private float currAngles = 0f;
    private Vector3 velBob;
    [SerializeField] private float shakeReduct = 100f;
    [SerializeField] private float shakeMax = 100f;
    [SerializeField] private float shakeRate = 0.3f;


    [Header("Variáveis de movimento")]
    [SerializeField] private float movementSpeed = 4f;
    [SerializeField] private float movementDamping = 2f;

    [Header("Flash da camera")]
    [SerializeField] private Light Flash;
    [SerializeField] private Transform SpotFlash;
    [SerializeField] private Transform PhysCam;
    [SerializeField] private Camera GraphCam;
    [SerializeField] private float aimState = 0.0f;
    [SerializeField] private float aimDuration = 0.4f;
    [SerializeField] private float flashPeak = 40f;
    [SerializeField] private float flashDuration = 0.2f;
    [SerializeField] private Vector3 idleCam = new Vector3(0.029f, -0.26f, 0.241f);
    [SerializeField] private Vector3 activeCam = new Vector3(0.029f, 0.26f, 0.241f);

    [Header("Audios")]
    //[SerializeField] private AudioSource Audio;
    [SerializeField] private AudioClip FlashSound;
    [SerializeField] private AudioClip StepSound;
    [SerializeField] private AudioClip jsSound;

    [Header("Footsteps")]
    [SerializeField] private PlayerFootstepSystem footstepSystem;

    private bool isGrounded;


    // Helpers do movimento
    private Vector3 pVelocity = new Vector3(0,0,0);

    [SerializeField] private bool animLocked = false;

    public float fireDelay = 3f;

    private float fireCoolDown = 0f;


    void Awake()
    {
        MouseRemoval();

        //InvokeRepeating("RefreshViewBobTarget", 0.05f, 0.05f);

        startCamPos = Camera.localPosition;

        if (footstepSystem == null)
        {
            footstepSystem = GetComponent<PlayerFootstepSystem>();
        }
    }

    void Update()
    {
        GatherInputVariables();

        HandleLooking();

        CamShake();

        HandleAim();

        if(attButton.WasPressedThisFrame() && aimState > 0.9f && fireCoolDown <= 0f) FireHandler();
    }

    void FixedUpdate()
    {
        GatherFixedInputVariables();

        HandleCooldowns();

        CheckGrounded();

        if (footstepSystem != null)
        {
            footstepSystem.Tick(
                RB.position,
                isGrounded,
                MoveAngle.sqrMagnitude > 0.01f
            );
        }

        HandleMovement();
    }

    private void OnEnable()
    {
        InputActionMap playerMap = InputActions.FindActionMap("Player");

        moveDir = playerMap.FindAction("Move");
        lookDir = playerMap.FindAction("Look");
        jumpButton = playerMap.FindAction("Jump");
        attButton = playerMap.FindAction("Attack");
        aimButton = playerMap.FindAction("Aim");
        sprintButton = playerMap.FindAction("Sprint");

        InputActions.FindActionMap("Player").Enable();
    }

    private void OnDisable()
    {
        InputActions.FindActionMap("Player").Disable();

        if (footstepSystem != null)
        {
            footstepSystem.ResetTracking();
        }
    }

    void MouseRemoval()
    {
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    private void GatherInputVariables()
    {
        LookAngle = lookDir.ReadValue<Vector2>();
    }

    private void GatherFixedInputVariables()
    {
        MoveAngle = moveDir.ReadValue<Vector2>();
    }

    void CheckGrounded()
    {
        bool grounded = false;

        Collider[] hitColliders = Physics.OverlapSphere(
            transform.position - transform.up * .3f,
            0.3f,
            Default
        );

        foreach (var collider in hitColliders)
        {
            if (collider != transform.GetComponent<Collider>())
            {
                RB.linearVelocity +=
                    transform.up * -1f * Time.deltaTime;

                grounded = true;
            }
        }

        isGrounded = grounded;

        if (MoveAngle.magnitude > 0.5f)
        {
            Vector3 obsPos = transform.position +
                ((transform.forward * MoveAngle.y * 0.3f) -
                (transform.up * 0.2f) +
                (transform.right * MoveAngle.x * 0.3f));

            bool hasledge = false;

            hitColliders = Physics.OverlapSphere(
                obsPos,
                0.2f,
                Default
            );

            foreach (var collider in hitColliders)
            {
                if (collider != transform.GetComponent<Collider>())
                {
                    hasledge = true;
                    break;
                }
            }

            if (hasledge)
            {
                bool hasWall = false;

                hitColliders = Physics.OverlapSphere(
                    obsPos + (transform.up * 0.6f),
                    0.3f,
                    Default
                );

                foreach (var collider in hitColliders)
                {
                    if (collider != transform.GetComponent<Collider>())
                    {
                        hasWall = true;
                        break;
                    }
                }

                if (!hasWall)
                {
                    RB.linearVelocity += transform.up * 2f * Time.deltaTime;

                    if (RB.linearVelocity.y > 2f)
                    {
                        RB.linearVelocity = new Vector3(
                            RB.linearVelocity.x,
                            2f,
                            RB.linearVelocity.z
                        );
                    }

                    return;
                }
            }
        }

        if (grounded)
            return;

        MoveAngle = new Vector2(0f, 0f);

        RB.linearVelocity +=  transform.up * -20f * Time.deltaTime;
    }


    void HandleLooking()
    {
        if(animLocked)
        {
            Camera.localRotation = Quaternion.Euler(300f, Camera.localEulerAngles.y, Camera.localEulerAngles.z);
            return;
        }

        transform.localRotation = Quaternion.Euler(transform.localEulerAngles.x, transform.localEulerAngles.y - (-LookAngle.x * (lookSensX/400f)), transform.localEulerAngles.z);

        float headAngle = Camera.localEulerAngles.x -LookAngle.y * (lookSensY/400f);
        
        headAngle = (headAngle > 180) ? headAngle - 360 : headAngle;

        headAngle = Mathf.Clamp(headAngle, -80f, 80f);

        Camera.localRotation = Quaternion.Euler(headAngle, Camera.localEulerAngles.y, Camera.localEulerAngles.z);
    }

    private void CamShake()
    {
        if (shakeAmount > 0f)
        {
            shakeAmount = Mathf.Clamp((shakeAmount - (shakeReduct * Time.deltaTime)), 0f, shakeMax);
        }

        currAngles += Time.deltaTime * shakeAmount*1.5f;
        //if(currAngles >= 4f) currAngles -= 4f;

        randomBob = (Mathf.Sin(currAngles) * shakeAmount/30f * Vector3.right) + (Mathf.Cos(currAngles*2f) * shakeAmount/50f  * Vector3.up);

        targetShake = Vector3.SmoothDamp(targetShake, randomBob, ref velBob, shakeRate); 

        Camera.localPosition = startCamPos + targetShake;

    }

    //void RefreshViewBobTarget()
    //{
    //    randomBob = new Vector3(Random.Range(-1f, 1f) * (shakeAmount)/30, Random.Range(-1f, 1f) * (shakeAmount)/30, 0);
    //}

    void HandleAim()
    {
        if (sprintButton.IsPressed())
        {
            aimState = Mathf.Max(aimState - Time.deltaTime/aimDuration, -0.5f);
        }
        else if (aimButton.IsPressed())
        {
            aimState = Mathf.Min(aimState + Time.deltaTime/aimDuration, 1f);
        }
        else aimState = Mathf.Max(aimState - Time.deltaTime/aimDuration, 0f);

        GraphCam.fieldOfView = Mathf.Lerp(fovMax, fovMin, aimState);
        PhysCam.localPosition = Vector3.Lerp(idleCam, activeCam, aimState);
    }

    void HandleCooldowns()
    {
        if(fireCoolDown > 0f)
        {
            fireCoolDown -= Time.deltaTime;
        }
        else fireCoolDown = 0f;

        if(Flash.intensity > 0f)
        {
            Flash.intensity -= (Time.deltaTime/flashDuration)*flashPeak;
        }
        else Flash.intensity = 0f;
    }

    void HandleMovement()
    {
        Vector3 localMovementTarget = (MoveAngle.y * transform.forward + MoveAngle.x * transform.right) * movementSpeed / (1f*(aimState) + 1f);

        if (sprintButton.IsPressed())
        {
            RB.linearVelocity += transform.up * -5f * Time.deltaTime;
        }

        RB.linearVelocity = Vector3.SmoothDamp(RB.linearVelocity, localMovementTarget, ref pVelocity, movementDamping);

        if (RB.linearVelocity.magnitude > 1f) 
        {
            shakeAmount = RB.linearVelocity.magnitude * 2;
            /*if (!Audio.isPlaying)
            {
                Audio.pitch = Random.Range(0.8f, 1.5f);
                Audio.PlayOneShot(StepSound, 0.35f);
            }*/
        }
    }

    void NightTransition()
    {
        GameManager.GM.RespawnPos = transform.position;
        GameManager.GM.NightTime();
    }

    public void Jumpscare()
    {
        animLocked = true;
        //Audio.PlayOneShot(jsSound, 1f);
        jumpscareAnim.SetActive(true);
        jumpscareAnim.GetComponent<Animator>().SetBool("Scare", true);
    }

    void FireHandler()
    {
        fireCoolDown = fireDelay;

        //Audio.PlayOneShot(FlashSound, 0.7F);

        Collider[] hitColliders = Physics.OverlapCapsule(SpotFlash.position, SpotFlash.position + (Camera.forward * 14f), 3f, Mobs);
        foreach (var collider in hitColliders)
        {
            if (collider.gameObject.GetComponent<RunningDeer>() != null)
            {
                RunningDeer RD = collider.gameObject.GetComponent<RunningDeer>();
                if (RD.startle)
                {
                    RD.StartledStart();
                }
            }
            if (collider.gameObject.CompareTag("Enemy") && (collider.gameObject.transform.position - transform.position).magnitude < 10f)
            {
                Invoke("NightTransition", 0.4f);
            }
            if (collider.gameObject.GetComponent<KrampusHandler>() != null)
            {
                KrampusHandler KD = collider.gameObject.GetComponent<KrampusHandler>();
                if (KD.startle && ((transform.position - collider.transform.position).magnitude < KD.startleRange))
                {
                    KD.currentlyStartled = true;
                    KD.DelayedRemove();
                }
            }
        }

        Flash.intensity = flashPeak;
    }
}
