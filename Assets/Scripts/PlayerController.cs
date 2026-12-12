using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    [Min(0f)] public float jumpHeight = 1.2f;
    public float gravity = -9.81f;
    public float crouchHeight = 1f;
    public float crouchSpeed = 5f;

    [Header("Mouse")]
    public Transform cameraHolder;
    public float mouseSensitivity = 2f;

    [Header("Ground Check")]
    public LayerMask groundMask;
    public float groundCheckDistance = 1.2f;

    [Header("Sounds")]
    [SerializeField] private AudioClip walkSound;
    [SerializeField] private AudioClip jumpSound;
    [SerializeField, Min(0.05f)] private float walkSoundInterval = 0.45f;
    [SerializeField, Min(0.05f)] private float runSoundInterval = 0.3f;
    [SerializeField, Range(0.1f, 3f)] private float walkSoundPitch = 1f;
    [SerializeField, Range(0.1f, 3f)] private float runSoundPitch = 1.2f;
    [SerializeField, Range(0f, 1f)] private float walkSoundVolume = 1f;
    [SerializeField, Range(0f, 1f)] private float jumpSoundVolume = 1f;

    private CharacterController controller;
    private PlayerState playerState;
    private PlayerStamina playerStamina;
    private AudioSource footstepAudioSource;
    private AudioSource jumpAudioSource;
    private Vector3 velocity;
    private float xRotation;
    private float standingHeight;
    private Vector3 standingCenter;
    private bool isCrouching;
    private float walkSoundTimer;
    private bool wasRunning;

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        playerState = GetComponent<PlayerState>();
        playerStamina = GetComponent<PlayerStamina>();
        footstepAudioSource = CreateSoundSource();
        jumpAudioSource = CreateSoundSource();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        standingHeight = controller.height;
        standingCenter = controller.center;
    }

    private void Update()
    {
        if (playerState == null || !playerState.IsHidden)
        {
            Look();
        }

        Move();
    }

    private void Look()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        cameraHolder.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        transform.Rotate(Vector3.up * mouseX);
    }

    private void Move()
    {
        bool isGrounded = controller.isGrounded || Physics.Raycast(transform.position, Vector3.down, groundCheckDistance, groundMask);

        if (isGrounded && velocity.y < 0f)
        {
            velocity.y = -2f;
        }

        if (playerState != null && playerState.IsHidden)
        {
            velocity.x = 0f;
            velocity.z = 0f;
            velocity.y += gravity * Time.deltaTime;
            controller.Move(velocity * Time.deltaTime);
            walkSoundTimer = 0f;
            return;
        }

        isCrouching = Input.GetKey(KeyCode.LeftControl);
        float targetHeight = isCrouching ? crouchHeight : standingHeight;
        controller.height = Mathf.MoveTowards(controller.height, targetHeight, crouchSpeed * Time.deltaTime);
        controller.center = standingCenter;

        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");
        Vector3 moveDirection = transform.right * x + transform.forward * z;
        float currentSpeed = isCrouching ? crouchSpeed : moveSpeed;
        Vector3 finalMovement = moveDirection * currentSpeed;

        UpdateWalkSound(x, z, isGrounded);

        if (Input.GetButtonDown("Jump") && isGrounded && !isCrouching)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            PlayJumpSound();
        }

        velocity.y += gravity * Time.deltaTime;
        finalMovement.y = velocity.y;
        CollisionFlags collisionFlags = controller.Move(finalMovement * Time.deltaTime);
        if ((collisionFlags & CollisionFlags.Above) != 0 && velocity.y > 0f)
        {
            velocity.y = 0f;
        }

        if (cameraHolder != null)
        {
            float cameraY = (controller.height / 2f) - 0.2f;
            cameraHolder.localPosition = new Vector3(cameraHolder.localPosition.x, cameraY, cameraHolder.localPosition.z);
        }
    }

    private void UpdateWalkSound(float horizontalInput, float verticalInput, bool isGrounded)
    {
        bool isMoving = new Vector2(horizontalInput, verticalInput).sqrMagnitude > 0.01f;
        if (!isGrounded || !isMoving)
        {
            walkSoundTimer = 0f;
            return;
        }

        bool isRunning = playerStamina != null && playerStamina.IsRunning;
        if (isRunning != wasRunning)
        {
            walkSoundTimer = 0f;
            wasRunning = isRunning;
        }

        float stepInterval = isRunning ? runSoundInterval : walkSoundInterval;
        walkSoundTimer -= Time.deltaTime;
        if (walkSoundTimer <= 0f)
        {
            if (walkSound != null)
            {
                footstepAudioSource.Stop();
                footstepAudioSource.pitch = isRunning ? runSoundPitch : walkSoundPitch;
                footstepAudioSource.PlayOneShot(walkSound, walkSoundVolume);
            }
            walkSoundTimer = stepInterval;
        }
    }

    private void PlayJumpSound()
    {
        if (jumpSound != null)
        {
            jumpAudioSource.pitch = 1f;
            jumpAudioSource.PlayOneShot(jumpSound, jumpSoundVolume);
        }
    }

    private AudioSource CreateSoundSource()
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 1f;
        return source;
    }
}
