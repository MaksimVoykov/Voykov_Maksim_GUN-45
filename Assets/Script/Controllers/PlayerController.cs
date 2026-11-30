using System;
using System.Collections.Generic;
using UnityEngine;
using Netologia.Necro.Interfaces;
using Netologia.Necro.Units;

namespace Netologia.Necro.Controllers
{
    public class PlayerController : MonoBehaviour, IPlayer
    {
        [SerializeField]
        private Team _team;

        public Team Team => _team;

        public List<Unit> Units { get; private set; } = new List<Unit>();

        public bool IsMoving { get; private set; }

        public void AddUnit(Unit unit)
        {
            if (unit == null || Units.Contains(unit))
                return;

            unit.SetTeam(Team);
            Units.Add(unit);
        }

        public void RemoveUnit(Unit unit)
        {
            if (unit == null)
                return;

            Units.Remove(unit);
        }

        public void MoveUnit(Unit unit, Cell targetCell, Action onMoveCompleted)
        {
            if (IsMoving || unit == null || targetCell == null)
                return;

            IsMoving = true;

            void HandleMoveEnd()
            {
                unit.OnMoveEndCallback -= HandleMoveEnd;
                IsMoving = false;
                onMoveCompleted?.Invoke();
            }

            unit.OnMoveEndCallback += HandleMoveEnd;
            unit.Move(targetCell);
        }
    }
}