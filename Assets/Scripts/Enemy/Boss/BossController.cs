using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SocialPlatforms;

public class BossController : MonoBehaviour
{
    public BossState startingState;

    [Header("Current State")]
    [SerializeField] private BossState currentState;

    [Header("Current Target")]
    public FirstPersonController currentTarget;
    public float distanceFromCurrentTarget;

    [Header("Animator")]
    public Animator animator;

    [Header("NavMeshAgent")]
    public NavMeshAgent bossNavMeshAgent;

    [Header("RigidBody")]
    public Rigidbody bossRigidbody;

    [Header("Locomotion")]
    public float rotationSpeed = 5f;

    [Header("Attack")]
    public float minimumAttackDistance = 1f;

    void Awake()
    {
        currentState = startingState;
        animator = GetComponent<Animator>();
        bossRigidbody = GetComponent<Rigidbody>();
        bossNavMeshAgent = GetComponentInChildren<NavMeshAgent>();
    }

    void FixedUpdate()
    {
        HandleStateMachine();
    }

    void Update()
    {
        bossNavMeshAgent.transform.localPosition = Vector3.zero;

        if(currentTarget != null)
        {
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
