using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SocialPlatforms;

public class BossController : MonoBehaviour
{
    public BossAnimationManager bossAnimationManager;
    public BossIdleState startingState;
    public BossStatManager bossStatManager;

    [Header("Current State")]
    [SerializeField] private BossState currentState;

    [Header("Current Target")]
    public FirstPersonController currentTarget;
    public Vector3 targetDirection;
    public float distanceFromCurrentTarget;
    public float viewableAngleFromCurrentTarget;

    [Header("Animator")]
    public Animator animator;

    [Header("NavMeshAgent")]
    public NavMeshAgent bossNavMeshAgent;

    [Header("RigidBody")]
    public Rigidbody bossRigidbody;

    [Header("Locomotion")]
    public float rotationSpeed = 5f;

    [Header("Attack")]
    public float attackCooldownTimer;
    public float minimumAttackDistance = 9f;
    public float maximumAttackDistance = 10f;

    [Header("Flags")]
    public bool isPerformingAction;
    public bool isDead;

    void Awake()
    {
        currentState = startingState;
        animator = GetComponent<Animator>();
        bossRigidbody = GetComponent<Rigidbody>();
        bossNavMeshAgent = GetComponentInChildren<NavMeshAgent>();
        bossAnimationManager = GetComponent<BossAnimationManager>();
        bossStatManager = GetComponent<BossStatManager>();
    }

    void FixedUpdate()
    {
        if (!isDead)
            HandleStateMachine();
    }

    void Update()
    {
        bossNavMeshAgent.transform.localPosition = Vector3.zero;

        if (attackCooldownTimer > 0)
        {
            attackCooldownTimer = attackCooldownTimer - Time.deltaTime;
        }

        if (currentTarget != null)
        {
            targetDirection = currentTarget.transform.position - transform.position;
            viewableAngleFromCurrentTarget = Vector3.SignedAngle(targetDirection, transform.forward, Vector3.up);
            distanceFromCurrentTarget = Vector3.Distance(currentTarget.transform.position, transform.position);
        }
    }

    private void HandleStateMachine()
    {
        BossState nextState;

        if (currentState != null)
        {
            nextState = currentState.Tick(this);

            if (nextState != null)
            {
                currentState = nextState;
            }
        }
    }
}
