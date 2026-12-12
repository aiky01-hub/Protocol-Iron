using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class FirstPersonController : MonoBehaviour
{
    public PlayerUIManager playerUIManager;

    [Header("Movement Speeds")]
    [SerializeField] private float walkSpeed = 1f;
    [SerializeField] private float sprintSpeed = 1.5f;
    [SerializeField] private float crouchSpeed = 0.5f;

    [Header("Jump Parameter")]
    [SerializeField] private float jumpForce = 5f;
    [SerializeField] private int jumpCharges = 2;
    private int remainingJumps;

    [Header("Look Parameters")]
    [SerializeField] private float mouseSensitivity = 0.1f;
    [SerializeField] private float upDownLookRange = 70f;
    private float normalFov;
    [SerializeField] private float specialFov;
    [SerializeField] private float cameraChangeTime;
    [SerializeField] private float wallRunTilt;
    [SerializeField] private float tilt;

    [Header("Gravity")]
    [SerializeField] private float normalGravity;
    private float gravity;

    [Header("References")]
    [SerializeField] private CharacterController characterController;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private PlayerInputHandler playerInputHandler;

    [Header("GroundCheck")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundMask;
    private bool isGrounded;

    [Header("AirMovement")]
    [SerializeField] private float airSpeed;

    [Header("Crouching")]
    private float startHeight;
    private float crouchHeight = 0.5f;
    private bool isCrouching = false;
    private Vector3 crouchingCenter = new Vector3(0, 0.5f, 0);
    private Vector3 standingCenter = new Vector3(0, 0, 0);

    [Header("Sliding")]
    [SerializeField] private float maxSlideTimer;
    [SerializeField] private float slideSpeedIncrease;
    [SerializeField] private float slideSpeedDecrease;
    private Vector3 forwardDirection;
    private float slideTimer;
    private bool isSliding;

    [Header("WallRunning")]
    [SerializeField] private LayerMask wallMask;
    [SerializeField] private float wallRunGravity;
    [SerializeField] private float wallRunSpeedIncrease;
    [SerializeField] private float wallRunSpeedDecrease;
    private bool isWallRunning;
    private bool onLeftWall, onRightWall;
    private RaycastHit leftWallHit, rightWallHit;
    private Vector3 wallNormal;
    private bool hasWallRun = false;
    private Vector3 lastWallNormal;

    private Vector3 currentMovement;
    private Vector3 Yvelocity;
    private float verticalRotation;
    private float CurrentSpeed;

    public float health = 100;

    void Awake()
    {
        playerUIManager = FindObjectOfType<PlayerUIManager>();
    }

    // Start is called before the first frame update
    void Start()
    {
        //** Locks cursor in the middle of the screen and makes it invisible
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        startHeight = transform.localScale.y;
        playerInputHandler.OnJumpPressed += HandleJump;
        normalFov = mainCamera.fieldOfView;
    }

    private void CameraEffects()
    {
        float fov = isWallRunning ? specialFov : isSliding ? specialFov : normalFov;
        mainCamera.fieldOfView = Mathf.Lerp(mainCamera.fieldOfView, fov, cameraChangeTime * Time.deltaTime);

        if (isWallRunning)
        {
            if (onRightWall)
            {
                tilt = Mathf.Lerp(tilt, wallRunTilt, cameraChangeTime * Time.deltaTime);
            }
            if (onLeftWall)
            {
                tilt = Mathf.Lerp(tilt, -wallRunTilt, cameraChangeTime * Time.deltaTime);
            }
        }

        if (!isWallRunning)
        {
            tilt = Mathf.Lerp(tilt, 0f, cameraChangeTime * Time.deltaTime);
        }
    }

    // Update is called once per frame
    void Update()
    {
        HandleRotation();
        HandleCrouching();
        CheckWallRun();
        if (isGrounded && !isSliding)
            HandleMovement();
        else if (!isGrounded && !isWallRunning)
            HandleAirMovement();
        else if (isSliding)
        {
            SlideMovement();
            DecreaseSpeed(slideSpeedDecrease);
            slideTimer -= 1f * Time.deltaTime;
            if (slideTimer < 0)
            {
                isSliding = false;
            }
        }
        else if (isWallRunning)
        {
            WallRunMovement();
            DecreaseSpeed(wallRunSpeedDecrease);
        }
        characterController.Move(currentMovement * Time.deltaTime);
        checkGrounded();
        ApplyGravity();
        CameraEffects();
        playerUIManager.currentHealth.text = health.ToString();
        CheckBounds();
    }

    private Vector3 CalculateWorldDirection()
    {
        Vector3 inputDirection = new Vector3(playerInputHandler.MovementInput.x, 0f, playerInputHandler.MovementInput.y);
        Vector3 worldDirection = transform.TransformDirection(inputDirection);
        return worldDirection.normalized;
    }

    private void HandleJump()
    {
        if (remainingJumps > 0)
        {
            Jump();
        }
    }

    private void Jump()
    {
        if (!isGrounded && !isWallRunning)
        {
            remainingJumps--;
        }
        else if (isWallRunning)
        {
            ExitWallRun();
            IncreaseSpeed(wallRunSpeedIncrease);
        }
        Yvelocity.y = Mathf.Sqrt(jumpForce * -2f * normalGravity);
    }

    private void IncreaseSpeed(float speedIncrease)
    {
        CurrentSpeed += speedIncrease;
    }

    private void DecreaseSpeed(float speedDecrease)
    {
        CurrentSpeed -= speedDecrease * Time.deltaTime;
    }

    private void HandleCrouching()
    {
        if (playerInputHandler.crouchTriggered && !isCrouching)
        {
            Crouch();  // Only called once when you press crouch
        }
        else if (!playerInputHandler.crouchTriggered && isCrouching)
        {
            ExitCrouch();  // Only called once when you release crouch
        }
    }

    private void Crouch()
    {
        isCrouching = true;
        characterController.height = crouchHeight;
        characterController.center = crouchingCenter;
        transform.localScale = new Vector3(transform.localScale.x, crouchHeight, transform.localScale.z);
        if (CurrentSpeed > walkSpeed)
        {
            isSliding = true;
            forwardDirection = transform.forward;
            if (isGrounded)
                IncreaseSpeed(slideSpeedIncrease);
            slideTimer = maxSlideTimer;
        }
    }

    private void ExitCrouch()
    {
        isCrouching = false;
        characterController.height = startHeight * 2;
        characterController.center = standingCenter;
        transform.localScale = new Vector3(transform.localScale.x, startHeight, transform.localScale.z);
        isSliding = false;
    }

    private void HandleMovement()
    {
        CurrentSpeed = playerInputHandler.crouchTriggered ? crouchSpeed : playerInputHandler.SprintTriggered ? sprintSpeed : walkSpeed;
        Vector3 worldDirection = CalculateWorldDirection();
        if (worldDirection.x != 0)
            currentMovement.x += worldDirection.x * CurrentSpeed;
        else
            currentMovement.x = 0;

        if (worldDirection.z != 0)
            currentMovement.z += worldDirection.z * CurrentSpeed;
        else
            currentMovement.z = 0;

        currentMovement = Vector3.ClampMagnitude(currentMovement, CurrentSpeed);
    }

    private void ApplyHorizontalRotation(float rotationAmount)
    {
        transform.Rotate(0, rotationAmount, 0);
    }

    private void ApplyVerticalRotation(float rotationAmount)
    {
        verticalRotation = Mathf.Clamp(verticalRotation - rotationAmount, -upDownLookRange, upDownLookRange);
        mainCamera.transform.localRotation = Quaternion.Euler(verticalRotation, 0, tilt);
    }

    private void HandleRotation()
    {
        float mouseXRotation = playerInputHandler.RotationInput.x * mouseSensitivity;
        float mouseYRotation = playerInputHandler.RotationInput.y * mouseSensitivity;

        ApplyHorizontalRotation(mouseXRotation);
        ApplyVerticalRotation(mouseYRotation);
    }

    private void checkGrounded()
    {
        isGrounded = Physics.CheckSphere(groundCheck.position, 0.2f, groundMask);
        if (isGrounded)
        {
            remainingJumps = jumpCharges;
            hasWallRun = false;
        }
    }

    private void ApplyGravity()
    {
        gravity = isWallRunning ? wallRunGravity : normalGravity;
        Yvelocity.y += gravity * Time.deltaTime;
        characterController.Move(Yvelocity * Time.deltaTime);
    }

    private void HandleAirMovement()
    {
        Vector3 worldDirection = CalculateWorldDirection();
        currentMovement.x += worldDirection.x * airSpeed;
        currentMovement.z += worldDirection.z * airSpeed;

        currentMovement = Vector3.ClampMagnitude(currentMovement, CurrentSpeed);
    }

    private void SlideMovement()
    {
        currentMovement += forwardDirection;
        currentMovement = Vector3.ClampMagnitude(currentMovement, CurrentSpeed);
    }

    private void WallRunMovement()
    {
        Vector3 worldDirection = CalculateWorldDirection();
        if (worldDirection.z > (forwardDirection.z - 10f) && worldDirection.z < (forwardDirection.z + 10f))
        {
            currentMovement += forwardDirection;
        }
        else if (worldDirection.z < (forwardDirection.z - 10f) && worldDirection.z > (forwardDirection.z + 10f))
        {
            currentMovement.x = 0f;
            currentMovement.z = 0f;
            ExitWallRun();
        }
        currentMovement.x += worldDirection.x * airSpeed;

        currentMovement = Vector3.ClampMagnitude(currentMovement, CurrentSpeed);
    }

    private void CheckWallRun()
    {
        onLeftWall = Physics.Raycast(transform.position, -transform.right, out leftWallHit, 0.7f, wallMask);
        onRightWall = Physics.Raycast(transform.position, transform.right, out rightWallHit, 0.7f, wallMask);

        if ((onRightWall || onLeftWall) && !isWallRunning)
        {
            TestWallRun();
        }
        if (!onRightWall && !onLeftWall && isWallRunning)
        {
            ExitWallRun();
        }
    }

    private void WallRun()
    {
        isWallRunning = true;
        remainingJumps = jumpCharges;
        IncreaseSpeed(wallRunSpeedIncrease);
        Yvelocity = new Vector3(0f, 0f, 0f);

        forwardDirection = Vector3.Cross(wallNormal, Vector3.up);

        if (Vector3.Dot(forwardDirection, transform.forward) < 0)
        {
            forwardDirection = -forwardDirection;
        }
    }

    private void ExitWallRun()
    {
        isWallRunning = false;
        lastWallNormal = wallNormal;
    }

    private void TestWallRun()
    {
        wallNormal = onLeftWall ? leftWallHit.normal : rightWallHit.normal;

        if (hasWallRun)
        {
            float wallAngle = Vector3.Angle(wallNormal, lastWallNormal);
            if (wallAngle > 15)
            {
                WallRun();
            }
        }
        else
        {
            WallRun();
            hasWallRun = true;
        }
    }

    public void TakeDamage(float damage)
    {
        health -= damage;
        checkForDeath();
    }

    private void checkForDeath()
    {
        if (health <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void CheckBounds()
    {
        if (transform.position.y < -100)
        {
            Die();
        }
    }
}
