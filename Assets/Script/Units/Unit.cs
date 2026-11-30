using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using Netologia.Necro;

namespace Netologia.Necro.Units
{
    public class Unit : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, IPointerExitHandler
    {
        [SerializeField] 
        private float _moveSpeed = 5f;

        public Cell Cell { get; private set; }

        [SerializeField]
        private Team _team;

        [SerializeField]
        private Material _kingMaterial;

        private MeshRenderer _meshRenderer;

        public Team Team => _team;

        public bool IsKing { get; private set; }

        public void BecomeKing()
        {
            IsKing = true;

            if (_meshRenderer == null)
                _meshRenderer = GetComponent<MeshRenderer>();

            _meshRenderer.material = _kingMaterial;

            Debug.Log(name + " стала дамкой!");
        }


        public void SetTeam(Team team)
        {
            _team = team;
        }

        public event Action OnMoveEndCallback;

        private Coroutine _moveCoroutine;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (Cell != null)
                Cell.OnPointerEnter(eventData);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (Cell != null)
                Cell.OnPointerClick(eventData);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (Cell != null)
                Cell.OnPointerExit(eventData);
        }

        public void Move(Cell cell)
        {
            if (cell == null)
                return;

            if (_moveCoroutine != null)
                StopCoroutine(_moveCoroutine);

            _moveCoroutine = StartCoroutine(MoveCoroutine(cell));
        }

        private IEnumerator MoveCoroutine(Cell targetCell)
        {
            Vector3 targetPosition = new Vector3(targetCell.transform.position.x,transform.position.y,targetCell.transform.position.z);


            while (Vector3.Distance(transform.position, targetPosition) > 0.01f)
            {
                transform.position = Vector3.MoveTowards(transform.position, targetPosition, _moveSpeed * Time.deltaTime);

                yield return null;
            }

            transform.position = targetPosition;

            if (Cell != null)
                Cell.Unit = null;

            Cell = targetCell;
            Cell.Unit = this;

            _moveCoroutine = null;

            OnMoveEndCallback?.Invoke();
        }

        public void SetCell(Cell cell)
        {
            if (Cell != null)
                Cell.Unit = null;

            Cell = cell;

            if (Cell != null)
                Cell.Unit = this;
        }

        public void Remove()
        {
            if (Cell != null)
            {
                Cell.Unit = null;
                Cell = null;
            }

            Destroy(gameObject);
        }

    }
}