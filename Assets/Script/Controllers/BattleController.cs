using System;
using System.Collections.Generic;
using UnityEngine;
using Netologia.Necro.Managers;
using Netologia.Necro.Units;
using Netologia.Necro.Settings;
using Netologia.Necro.Controllers.Commands;

namespace Netologia.Necro.Controllers
{
    public class BattleController : MonoBehaviour
    {
        [SerializeField] 
        private PlayerController _player1;
        [SerializeField] 
        private PlayerController _player2;
        [SerializeField] 
        private CellManager _cellManager;
        [SerializeField] 
        private Unit _unitPrefab;
        [SerializeField] 
        private CellPaletteSettings _cellPaletteSettings;

        private PlayerController _currentPlayer;

        private Unit _selectedUnit;
        private Cell _targetCell;

        private SelectUnitCommand _selectUnitCommand = new SelectUnitCommand();

        private readonly List<Unit> _unitsWithCapture = new List<Unit>();

        public event Action<PlayerController> OnTurnChanged;

        public PlayerController CurrentPlayer => _currentPlayer;

        private Unit _unitWithForcedCapture;

        private void Start()
        {
            foreach (var cell in _cellManager.Cells)
            {
                if (cell.Unit == null)
                    continue;

                if (cell.Unit.Team == Team.Player1)
                    _player1.AddUnit(cell.Unit);
                else if (cell.Unit.Team == Team.Player2)
                    _player2.AddUnit(cell.Unit);
            }

            _currentPlayer = _player1;
            _cellManager.OnCellClicked += HandleCellClicked;

            InputManager.OnCancel += CancelSelection;
            InputManager.OnConfirm += ConfirmMove;

            OnTurnChanged?.Invoke(_currentPlayer);
            RefreshMandatoryCapture();
        }

        private void OnDestroy()
        {
            if (_cellManager != null)
                _cellManager.OnCellClicked -= HandleCellClicked;

            InputManager.OnCancel -= CancelSelection;
            InputManager.OnConfirm -= ConfirmMove;
        }

        private void HandleCellClicked(Cell cell)
        {
            if (_currentPlayer == null || _currentPlayer.IsMoving)
            {
                Debug.Log("Подождите окончания движения шашки!");
                return;
            }

            if (cell == null)
                return;

            if (cell.Unit != null)
            {
                if (cell.Unit.Team != _currentPlayer.Team)
                {
                    Debug.Log("Сейчас ход другого игрока!");
                    return;
                }

                if (_unitsWithCapture.Count > 0 && !_unitsWithCapture.Contains(cell.Unit))
                {
                    Debug.Log("Есть обязательное взятие!");
                    return;
                }

                SelectUnit(cell.Unit);
                return;
            }

            if (_selectedUnit == null)
                return;

            _targetCell = cell;
            UpdateSelectionHighlights();
        }

        private void SelectUnit(Unit unit)
        {
            _selectedUnit = unit;
            _targetCell = null;
            _selectUnitCommand.Interact(unit.Cell);
            UpdateSelectionHighlights();
        }

        private Cell FindCellAtPosition(Vector3 position)
        {
            foreach (var cell in _cellManager.Cells)
            {
                Vector3 cellPosition = cell.transform.position;

                if (Mathf.Approximately(cellPosition.x, position.x) && Mathf.Approximately(cellPosition.z, position.z))
                {
                    return cell;
                }
            }

            return null;
        }

        private List<Cell> GetCaptureTargets(Unit unit)
        {
            List<Cell> targets = new List<Cell>();

            if (unit == null || unit.Cell == null)
                return targets;

            Vector3 start = unit.Cell.transform.position;

            int[] directions = { -1, 1 };

            foreach (int dx in directions)
            {
                foreach (int dz in directions)
                {
                    if (!unit.IsKing)
                    {
                        Vector3 enemyPosition = new Vector3(start.x + dx * 2f,start.y,start.z + dz * 2f);
                        Vector3 targetPosition = new Vector3( start.x + dx * 4f,start.y, start.z + dz * 4f);

                        Cell enemyCell = FindCellAtPosition(enemyPosition);
                        Cell targetCell = FindCellAtPosition(targetPosition);

                        if (enemyCell != null && targetCell != null && enemyCell.Unit != null && enemyCell.Unit.Team != unit.Team && targetCell.Unit == null)
                        {
                            targets.Add(targetCell);
                        }
                    }
                    else
                    {
                        bool enemyFound = false;

                        for (int step = 1; step < _cellManager.Cells.Length; step++)
                        {
                            Vector3 position = new Vector3(start.x + dx * 2f * step, start.y, start.z + dz * 2f * step);

                            Cell checkCell = FindCellAtPosition(position);

                            if (checkCell == null)
                                break;

                            if (checkCell.Unit == null)
                            {
                                if (enemyFound)
                                    targets.Add(checkCell);

                                continue;
                            }

                            if (checkCell.Unit.Team == unit.Team || enemyFound)
                            {
                                break;
                            }

                            enemyFound = true;
                        }
                    }
                }
            }

            return targets;
        }

        private void RefreshMandatoryCapture()
        {
            _unitsWithCapture.Clear();

            if (_currentPlayer == null)
                return;

            foreach (Unit unit in _currentPlayer.Units)
            {
                if (unit == null || unit.Cell == null)
                    continue;

                if (GetCaptureTargets(unit).Count > 0)
                    _unitsWithCapture.Add(unit);
            }

            UpdateSelectionHighlights();

            if (_unitsWithCapture.Count > 0)
            {
                Debug.Log("Обязательное взятие! Количество атакующих шашек: " + _unitsWithCapture.Count);
            }
        }

        private void UpdateSelectionHighlights()
        {
            if (_cellManager == null)
                return;

            _cellManager.ClearHighlights();

            if (_unitsWithCapture.Count > 0)
            {
                foreach (Unit unit in _unitsWithCapture)
                {
                    if (unit != null && unit.Cell != null)
                    {
                        _cellManager.HighlightCell(unit.Cell, _cellPaletteSettings.AttackCell);
                    }
                }
            }

            if (_selectedUnit == null)
                return;

            if (_selectedUnit.Cell != null)
            {
                _cellManager.HighlightCell(_selectedUnit.Cell, _cellPaletteSettings.SelectCell);
            }

            List<Cell> targets = GetCaptureTargets(_selectedUnit);

            if (_unitsWithCapture.Count > 0)
            {
                foreach (Cell target in targets)
                {
                    _cellManager.HighlightCell(target,_cellPaletteSettings.AttackCell);
                }
                return;
            }


            foreach (Cell target in GetNormalMoveTargets(_selectedUnit))
            {
                _cellManager.HighlightCell(target,_cellPaletteSettings.MoveCell);
            }

            foreach (Cell target in targets)
            {
                _cellManager.HighlightCell(target,_cellPaletteSettings.AttackCell);
            }
        }

        private List<Cell> GetNormalMoveTargets(Unit unit)
        {
            List<Cell> targets = new List<Cell>();

            if (unit == null || unit.Cell == null)
                return targets;

            Vector3 start = unit.Cell.transform.position;

            int[] directions = { -1, 1 };

            foreach (int dx in directions)
            {
                foreach (int dz in directions)
                {
                    if (!unit.IsKing)
                    {
                        float direction = unit.Team == Team.Player1 ? -1f : 1f;

                        if (!Mathf.Approximately(dx, direction))
                            continue;

                        Vector3 position = new Vector3(start.x + dx * 2f,start.y,start.z + dz * 2f);

                        Cell target = FindCellAtPosition(position);

                        if (target != null && target.Unit == null)
                            targets.Add(target);
                    }
                    else
                    {
                        for (int step = 1; step < _cellManager.Cells.Length; step++)
                        {
                            Vector3 position = new Vector3(start.x + dx * 2f * step, start.y, start.z + dz * 2f * step);

                            Cell target = FindCellAtPosition(position);

                            if (target == null || target.Unit != null)
                                break;

                            targets.Add(target);
                        }
                    }
                }
            }

            return targets;
        }

        private void CancelSelection()
        {
            if (_currentPlayer != null && _currentPlayer.IsMoving)
                return;

            _selectedUnit = null;
            _targetCell = null;
            _selectUnitCommand.Reset();
            RefreshMandatoryCapture();
            Debug.Log("Выбор отменён!");
        }

        private void CheckForKing(Unit unit, Cell targetCell)
        {
            if (unit == null || targetCell == null || unit.IsKing)
                return;

            float kingPosition = unit.Team == Team.Player1 ? 0f : 14f;

            if (Mathf.Abs(targetCell.transform.position.x - kingPosition) < 0.1f)
            {
                unit.BecomeKing();
                Debug.Log(unit.name + " стала дамкой!");
            }
        }

        private void ConfirmMove()
        {
            if (_selectedUnit == null || _targetCell == null)
            {
                Debug.Log("Сначала выберите шашку и клетку назначения!");
                return;
            }

            if (_unitWithForcedCapture != null && _selectedUnit != _unitWithForcedCapture)
            {
                Debug.Log("Продолжите взятие этой же шашкой!");
                return;
            }

            if (_currentPlayer == null || _currentPlayer.IsMoving)
                return;

            Cell cell = _targetCell;

            if (cell.Unit != null)
                return;

            List<Cell> captureTargets = GetCaptureTargets(_selectedUnit);

            bool mustCapture = _unitsWithCapture.Count > 0;

            if (mustCapture)
            {
                if (!_unitsWithCapture.Contains(_selectedUnit))
                {
                    Debug.Log("Выберите шашку, которая может атаковать!");
                    _targetCell = null;
                    return;
                }

                if (!captureTargets.Contains(cell))
                {
                    Debug.Log("Сейчас разрешено только взятие!");
                    _targetCell = null;
                    UpdateSelectionHighlights();
                    return;
                }
            }

            float direction = _currentPlayer.Team == Team.Player1 ? -1f : 1f;
            Vector3 startPosition = _selectedUnit.Cell.transform.position;
            Vector3 targetPosition = cell.transform.position;
            float deltaX = targetPosition.x - startPosition.x;
            float deltaZ = targetPosition.z - startPosition.z;

            // Взятие дамкой

            if (_selectedUnit.IsKing && captureTargets.Contains(cell))
            {
                Unit capturedUnit = FindCapturedUnit(_selectedUnit, cell);

                if (capturedUnit == null)
                    return;

                RemoveCapturedUnit(capturedUnit);

                MoveAfterCapture(cell);
                return;
            }

            // Обычное перемещение дамки

            if (_selectedUnit.IsKing && Mathf.Abs(deltaX) == Mathf.Abs(deltaZ) && Mathf.Abs(deltaX) >= 2f)
            {
                int steps = Mathf.RoundToInt(Mathf.Abs(deltaX) / 2f);
                float stepX = Mathf.Sign(deltaX) * 2f;
                float stepZ = Mathf.Sign(deltaZ) * 2f;
                bool pathIsClear = true;

                for (int i = 1; i < steps; i++)
                {
                    Vector3 checkPosition = new Vector3(startPosition.x + stepX * i, startPosition.y, startPosition.z + stepZ * i);

                    Cell checkCell = FindCellAtPosition(checkPosition);

                    if (checkCell == null || checkCell.Unit != null)
                    {
                        pathIsClear = false;
                        break;
                    }
                }

                if (pathIsClear)
                {
                    MoveSelectedUnit(cell, "Дамка переместилась!");
                    return;
                }
            }

            // Взятие обычной шашкой

            if (!_selectedUnit.IsKing && captureTargets.Contains(cell))
            {
                Vector3 middlePosition = new Vector3(startPosition.x + Mathf.Sign(deltaX) * 2f, startPosition.y, startPosition.z + Mathf.Sign(deltaZ) * 2f);

                Cell middleCell = FindCellAtPosition(middlePosition);

                if (middleCell == null || middleCell.Unit == null || middleCell.Unit.Team == _currentPlayer.Team)
                    return;

                Unit movingUnit = _selectedUnit;

                RemoveCapturedUnit(middleCell.Unit);

                float kingPosition = movingUnit.Team == Team.Player1 ? 0f : 14f;

                if (Mathf.Abs(cell.transform.position.x - kingPosition) < 0.1f)
                {
                    movingUnit.BecomeKing();
                    Debug.Log(movingUnit.name + " стала дамкой после взятия!");
                }

                MoveAfterCapture(cell);
                return;
            }

            // Обычное перемещение

            if (Mathf.Approximately(deltaX, direction * 2f) && Mathf.Approximately(Mathf.Abs(deltaZ), 2f))
            {
                Unit movingUnit = _selectedUnit;

                CheckForKing(movingUnit, cell);
                _selectedUnit = null;
                _targetCell = null;
                _currentPlayer.MoveUnit(movingUnit, cell, EndTurn);

                Debug.Log("Ход завершён!");
                return;
            }

            Debug.Log("Недопустимый ход!");
            _targetCell = null;
            UpdateSelectionHighlights();
        }

        private void MoveAfterCapture(Cell targetCell)
        {
            Unit movingUnit = _selectedUnit;

            _selectedUnit = null;
            _targetCell = null;

            _currentPlayer.MoveUnit(movingUnit, targetCell, () =>
            {
                List<Cell> nextCaptureTargets = GetCaptureTargets(movingUnit);

                if (nextCaptureTargets.Count > 0)
                {
                    _unitWithForcedCapture = movingUnit;
                    _selectedUnit = movingUnit;

                    Debug.Log("Есть продолжение взятия! Сделайте следующий ход.");

                    UpdateSelectionHighlights();
                    return;
                }
                _unitWithForcedCapture = null;
                EndTurn();
            });
        }

        private Unit FindCapturedUnit(Unit attacker, Cell destination)
        {
            Vector3 start = attacker.Cell.transform.position;
            Vector3 end = destination.transform.position;
            float stepX = Mathf.Sign(end.x - start.x) * 2f;
            float stepZ = Mathf.Sign(end.z - start.z) * 2f;

            int steps = Mathf.RoundToInt(
                Mathf.Abs(end.x - start.x) / 2f
            );

            for (int i = 1; i < steps; i++)
            {
                Vector3 position = new Vector3(start.x + stepX * i, start.y, start.z + stepZ * i);

                Cell checkCell = FindCellAtPosition(position);

                if (checkCell != null && checkCell.Unit != null)
                {
                    if (checkCell.Unit.Team != attacker.Team)
                        return checkCell.Unit;

                    return null;
                }
            }

            return null;
        }

        private void RemoveCapturedUnit(Unit unit)
        {
            if (unit.Team == Team.Player1)
                _player1.RemoveUnit(unit);
            else
                _player2.RemoveUnit(unit);

            unit.Remove();
        }

        private void MoveSelectedUnit(Cell destination, string message)
        {
            Unit movingUnit = _selectedUnit;

            _selectedUnit = null;
            _targetCell = null;
            _selectUnitCommand.Reset();
            _cellManager.ClearHighlights();
            _currentPlayer.MoveUnit(movingUnit, destination, EndTurn);

            Debug.Log(message);
        }

        private void SwitchTurn()
        {
            _currentPlayer = _currentPlayer == _player1
                ? _player2
                : _player1;

            _selectedUnit = null;
            _targetCell = null;
            _selectUnitCommand.Reset();
            OnTurnChanged?.Invoke(_currentPlayer);
            RefreshMandatoryCapture();
            _unitWithForcedCapture = null;
        }

        public void EndTurn()
        {
            if (_currentPlayer == null)
                return;

            SwitchTurn();
        }
    }
}