using System.Collections.Generic;
using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Operador Coletor animado no final da Esteira da Linha A junto ao Buffer FIFO 1:
    /// - Fica em espera atenta quando a Injetora PA66 está desligada
    /// - Assim que uma peça PA66 injetada chega ao final da esteira, gira, pega a peça nas mãos,
    ///   caminha até as caixas KLT azuis do Buffer FIFO 1, deposita a peça visivelmente e retorna para a próxima coleta!
    /// </summary>
    public sealed class InjectionLineCollectorNpc : MonoBehaviour
    {
        public Vector3 pickupStandPos = new Vector3(-9.95f, 0f, 5.05f);
        public Vector3 pickupLookPos  = new Vector3(-10.10f, 0.95f, 3.80f);
        public Vector3 bufferStandPos = new Vector3(-7.75f, 0f, 5.05f);
        public Vector3 bufferLookPos  = new Vector3(-7.20f, 1.08f, 3.80f);
        public Vector3 bufferDropBase = new Vector3(-7.50f, 1.24f, 3.80f);

        public float walkSpeed = 1.40f;
        public float turnSpeed = 7.5f;
        public int totalCollectedToBuffer;

        private enum State { IdleAtExit, Grabbing, WalkingToBuffer, Placing, ReturningToExit }
        private State _state = State.IdleAtExit;
        private Animator _anim;
        private GameObject _carriedPart;
        private float _stateTimer;
        private readonly List<GameObject> _bufferVisualStack = new List<GameObject>(12);

        private void Awake()
        {
            _anim = GetComponentInChildren<Animator>();
        }

        public bool TryAcceptPartForCollection(GameObject partGo, int moldIdx)
        {
            if (_state != State.IdleAtExit || _carriedPart != null || partGo == null) return false;
            _carriedPart = partGo;
            _state = State.Grabbing;
            _stateTimer = 0.55f;
            return true;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || dt > 0.25f) return;

            switch (_state)
            {
                case State.IdleAtExit:
                    FaceTowards(pickupLookPos, dt);
                    SetAnimSpeed(0f);
                    break;

                case State.Grabbing:
                    FaceTowards(pickupLookPos, dt);
                    SetAnimSpeed(0f);
                    _stateTimer -= dt;
                    if (_carriedPart != null)
                    {
                        Vector3 handPos = transform.position + transform.forward * 0.42f + Vector3.up * 1.06f;
                        _carriedPart.transform.position = Vector3.Lerp(_carriedPart.transform.position, handPos, dt * 8f);
                    }
                    if (_stateTimer <= 0f)
                    {
                        _state = State.WalkingToBuffer;
                    }
                    break;

                case State.WalkingToBuffer:
                    UpdateCarriedPartInHands();
                    if (WalkTowards(bufferStandPos, dt))
                    {
                        _state = State.Placing;
                        _stateTimer = 0.55f;
                    }
                    break;

                case State.Placing:
                    FaceTowards(bufferLookPos, dt);
                    SetAnimSpeed(0f);
                    _stateTimer -= dt;
                    if (_carriedPart != null)
                    {
                        Vector3 dropPos = ComputeBufferSlotPos(totalCollectedToBuffer);
                        _carriedPart.transform.position = Vector3.Lerp(_carriedPart.transform.position, dropPos, dt * 8f);
                    }
                    if (_stateTimer <= 0f)
                    {
                        DepositPartIntoBuffer();
                        _state = State.ReturningToExit;
                    }
                    break;

                case State.ReturningToExit:
                    if (WalkTowards(pickupStandPos, dt))
                    {
                        _state = State.IdleAtExit;
                    }
                    break;
            }
        }

        private void UpdateCarriedPartInHands()
        {
            if (_carriedPart == null) return;
            _carriedPart.transform.position = transform.position + transform.forward * 0.40f + Vector3.up * 1.04f;
            _carriedPart.transform.rotation = transform.rotation;
        }

        private void DepositPartIntoBuffer()
        {
            if (_carriedPart != null)
            {
                if (_bufferVisualStack.Count >= 9)
                {
                    // Reaproveita pilha visual limpa no Buffer FIFO 1 para nunca poluir memória
                    if (_bufferVisualStack[0] != null) Destroy(_bufferVisualStack[0]);
                    _bufferVisualStack.RemoveAt(0);
                }
                _carriedPart.transform.position = ComputeBufferSlotPos(totalCollectedToBuffer);
                _carriedPart.transform.rotation = Quaternion.identity;
                _bufferVisualStack.Add(_carriedPart);
                _carriedPart = null;
            }
            totalCollectedToBuffer++;
        }

        private Vector3 ComputeBufferSlotPos(int count)
        {
            int slot = count % 9;
            int bin = slot % 3;        // 3 caixas KLT azuis sobre Buffer FIFO 1
            int layer = slot / 3;      // Até 3 camadas visíveis
            return new Vector3(bufferDropBase.x + bin * 0.68f, bufferDropBase.y + layer * 0.13f, bufferDropBase.z);
        }

        private bool WalkTowards(Vector3 target, float dt)
        {
            Vector3 delta = target - transform.position;
            delta.y = 0f;
            if (delta.sqrMagnitude < 0.04f)
            {
                SetAnimSpeed(0f);
                return true;
            }
            Vector3 dir = delta.normalized;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir, Vector3.up), dt * turnSpeed);
            transform.position += dir * (walkSpeed * dt);
            SetAnimSpeed(1f);
            return false;
        }

        private void FaceTowards(Vector3 lookAt, float dt)
        {
            Vector3 dir = lookAt - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized, Vector3.up), dt * turnSpeed);
        }

        private void SetAnimSpeed(float spd)
        {
            if (_anim != null)
                _anim.SetFloat("Speed", spd, 0.12f, Time.deltaTime);
        }
    }
}
