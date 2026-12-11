using System.Collections.Generic;
using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Marca um palete carregado como movimentável pela Empilhadeira NR-11 (tecla [G] para engatar/depositar nos garfos!).
    /// </summary>
    public sealed class ForkliftCarryablePallet : MonoBehaviour
    {
        public static readonly List<ForkliftCarryablePallet> All = new List<ForkliftCarryablePallet>();
        public bool IsCarried { get; private set; }

        private Collider[] _colliders;

        private void Awake()
        {
            _colliders = GetComponentsInChildren<Collider>(true);
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public void SetCarried(bool carried)
        {
            IsCarried = carried;
            if (_colliders == null) _colliders = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] != null) _colliders[i].enabled = !carried;
            }
        }
    }
}
