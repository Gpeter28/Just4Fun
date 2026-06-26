using System;
using UnityEngine;

using UnityEngine.InputSystem;


[DefaultExecutionOrder(-100)]
public class ElevatorSystem : MonoBehaviour
{

    private bool IsAtStartPos = true;

    [SerializeField] private string SaveId;

    public Vector3 StartPosition;

    public Vector3 EndPosition;

    public float MoveTime = 2.5f;

    public float Speed = 500.0f;

    public Vector3 DeltaPosition { get; private set; }

    private Rigidbody rb;

    private Vector3 previousPosition;

    private bool isMoving;

    private bool movingTargetIsAtStart;

    private Vector3 moveFromPosition;

    private Vector3 moveToPosition;

    private float moveTimer;

    private float moveDuration;

    private string SaveKey
    {
        get
        {
            string id = string.IsNullOrEmpty(SaveId) ? gameObject.name : SaveId;
            return $"ElevatorSystem.{gameObject.scene.name}.{id}.IsAtStartPos";
        }
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        IsAtStartPos = PlayerPrefs.GetInt(SaveKey, 1) == 1;

        ResetPos();

        previousPosition = transform.position;
        DeltaPosition = Vector3.zero;
    }

    // Update is called once per frame
    void Update()
    {
        DeltaPosition = Vector3.zero;

        if (Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame)
        {
            MoveElevator();
            // 执行你的 debug 操作
        }
        UpdateElevatorMovement();
    }

    private void ResetPos()
    {
        if (IsAtStartPos)
            SnapElevatorPosition(StartPosition);
        else
            SnapElevatorPosition(EndPosition);
    }

    public void MoveElevator()
    {
        // 从当前的位置移动到目标位置  自动刷新状态
        bool targetIsAtStart = !IsAtStartPos;
        Vector3 targetPosition = targetIsAtStart ? StartPosition : EndPosition;

        MoveFromTo(GetElevatorPosition(), targetPosition, MoveTime, targetIsAtStart);

        // if rigidbody => rb.MovePosition
    }

    public void MoveFromTo(Vector3 from, Vector3 to, float duration, bool targetIsAtStart)
    {
        moveFromPosition = from;
        moveToPosition = to;
        movingTargetIsAtStart = targetIsAtStart;
        moveDuration = Mathf.Max(0f, duration);
        moveTimer = 0f;
        isMoving = true;
    }

    private void UpdateElevatorMovement()
    {
        if (!isMoving)
        {
            previousPosition = transform.position;
            return;
        }

        if (moveDuration <= 0f)
        {
            SetElevatorPosition(moveToPosition);
            FinishMove();
            return;
        }

        moveTimer += Time.deltaTime;

        float t = Mathf.Clamp01(moveTimer / moveDuration);
        SetElevatorPosition(Vector3.Lerp(moveFromPosition, moveToPosition, t));

        if (t >= 1f)
        {
            FinishMove();
        }
    }

    private Vector3 GetElevatorPosition()
    {
        return rb != null ? rb.position : transform.position;
    }

    private void SnapElevatorPosition(Vector3 position)
    {
        if (rb != null)
            rb.position = position;

        transform.position = position;
        previousPosition = position;
        DeltaPosition = Vector3.zero;
    }

    private void SetElevatorPosition(Vector3 position)
    {
        DeltaPosition = position - previousPosition;
        previousPosition = position;

        transform.position = position;
        if (rb != null)
        {
            rb.position = position;
            Physics.SyncTransforms();
        }
    }

    private void FinishMove()
    {
        isMoving = false;
        CommitStatus(movingTargetIsAtStart);
    }

    private void CommitStatus(bool isAtStart)
    {
        IsAtStartPos = isAtStart;
        PlayerPrefs.SetInt(SaveKey, IsAtStartPos ? 1 : 0);
        PlayerPrefs.Save();
    }
}
