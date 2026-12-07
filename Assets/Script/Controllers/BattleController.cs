using UnityEngine;
using System;
using Netologia.Necro.Managers;
using Netologia.Necro.Units;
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

        private PlayerController _currentPlayer;

        public event Action<PlayerController> OnTurnChanged;
        public PlayerController CurrentPlayer => _currentPlayer;

        private void Start()
        {
            if (_player1 == null || _player2 == null || _cellManager == null)
            {
                Debug.LogError("Не назначены игроки или CellManager в BattleController!");
                return;
            }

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
        }

        private void OnDestroy()
        {
            if (_cellManager != null)
                _cellManager.OnCellClicked -= HandleCellClicked;

            InputManager.OnCancel -= CancelSelection;
            InputManager.OnConfirm -= ConfirmMove;
        }



        private Unit _selectedUnit;
        private SelectUnitCommand _selectUnitCommand = new SelectUnitCommand();

        private Cell _targetCell;
        public Cell CheatTargetCell { get; private set; }

        private void HandleCellClicked(Cell cell)
        {
            if (_currentPlayer != null && _currentPlayer.IsMoving)
            {
                Debug.Log("Подождите окончания движения шашки!");
                return;
            }

            if (cell == null)
                return;

            if (cell.Unit != null && _currentPlayer != null && cell.Unit.Team != _currentPlayer.Team)
            {
                CheatTargetCell = cell;
            }

            if (_selectedUnit == null)
            {
                if (cell.Unit == null)
                    return;

                if (cell.Unit.Team != _currentPlayer.Team)
                {
                    Debug.Log("Сейчас ход другого игрока!");
                    return;
                }

                _selectedUnit = cell.Unit;
                _selectUnitCommand.Interact(cell);
                Debug.Log("Выбрана шашка: " + _selectedUnit.name);
                return;
            }

            if (cell.Unit != null)
            {
                if (cell.Unit.Team == _currentPlayer.Team)
                {
                    _selectedUnit = cell.Unit;
                    _selectUnitCommand.Interact(cell);
                    Debug.Log("Выбрана шашка: " + _selectedUnit.name);
                }
                else
                {
                    Debug.Log("Клетка занята шашкой соперника!");
                }

                return;
            }

            _targetCell = cell;

            Debug.Log("Выбрана клетка назначения: " + _targetCell.name);
            return;

        }

        private Cell FindCellAtPosition(Vector3 position)
        {
            foreach (var cell in _cellManager.Cells)
            {
                Vector3 cellPosition = cell.transform.position;

                if (Mathf.Approximately(cellPosition.x, position.x) &&
                    Mathf.Approximately(cellPosition.z, position.z))
                {
                    return cell;
                }
            }

            return null;
        }
        private void SwitchTurn()
        {
            _currentPlayer = _currentPlayer == _player1
                ? _player2
                : _player1;

            OnTurnChanged?.Invoke(_currentPlayer);
        }

        private void CancelSelection()
        {
            if (_selectedUnit == null && _targetCell == null)
                return;

            _selectedUnit = null;
            _targetCell = null;

            _selectUnitCommand.Reset();

            _cellManager.ResetSelectedCell();

            Debug.Log("Выбор отменён!");
        }

        private void ConfirmMove()
        {
            if (_selectedUnit == null || _targetCell == null)
            {
                Debug.Log("Сначала выберите шашку и клетку назначения!");
                return;
            }

            if (_currentPlayer.IsMoving)
                return;

            Cell cell = _targetCell;

            if (cell.Unit != null)
            {
                Debug.Log("Клетка назначения занята!");
                _targetCell = null;
                return;
            }

            float direction = _currentPlayer.Team == Team.Player1 ? -1f : 1f;

            Vector3 startPosition = _selectedUnit.Cell.transform.position;
            Vector3 targetPosition = cell.transform.position;

            float deltaX = targetPosition.x - startPosition.x;
            float deltaZ = targetPosition.z - startPosition.z;

            if (_selectedUnit.IsKing)
            {
                // Взятие дамкой
                if (Mathf.Abs(deltaX) == Mathf.Abs(deltaZ) &&
                    Mathf.Abs(deltaX) >= 4f)
                {
                    int steps = Mathf.RoundToInt(Mathf.Abs(deltaX) / 2f);
                    float stepX = Mathf.Sign(deltaX) * 2f;
                    float stepZ = Mathf.Sign(deltaZ) * 2f;

                    Cell enemyCell = null;
                    bool pathIsValid = true;

                    for (int i = 1; i < steps; i++)
                    {
                        Vector3 checkPosition = new Vector3(
                            startPosition.x + stepX * i,
                            startPosition.y,
                            startPosition.z + stepZ * i
                        );

                        Cell checkCell = FindCellAtPosition(checkPosition);

                        if (checkCell == null)
                        {
                            pathIsValid = false;
                            break;
                        }

                        if (checkCell.Unit != null)
                        {
                            if (checkCell.Unit.Team == _currentPlayer.Team ||
                                enemyCell != null)
                            {
                                pathIsValid = false;
                                break;
                            }

                            enemyCell = checkCell;
                        }
                    }

                    if (pathIsValid && enemyCell != null)
                    {
                        Unit capturedUnit = enemyCell.Unit;

                        if (capturedUnit.Team == Team.Player1)
                            _player1.RemoveUnit(capturedUnit);
                        else
                            _player2.RemoveUnit(capturedUnit);

                        capturedUnit.Remove();

                        Unit movingUnit = _selectedUnit;
                        _selectedUnit = null;
                        _targetCell = null;

                        _currentPlayer.MoveUnit(movingUnit, cell, EndTurn);

                        Debug.Log("Дамка взяла шашку соперника!");
                        return;
                    }
                }

                // Обычное перемещение дамки
                if (Mathf.Abs(deltaX) == Mathf.Abs(deltaZ) &&
                    Mathf.Abs(deltaX) >= 2f)
                {
                    int steps = Mathf.RoundToInt(Mathf.Abs(deltaX) / 2f);
                    float stepX = Mathf.Sign(deltaX) * 2f;
                    float stepZ = Mathf.Sign(deltaZ) * 2f;

                    bool pathIsClear = true;

                    for (int i = 1; i < steps; i++)
                    {
                        Vector3 checkPosition = new Vector3(
                            startPosition.x + stepX * i,
                            startPosition.y,
                            startPosition.z + stepZ * i
                        );

                        Cell checkCell = FindCellAtPosition(checkPosition);

                        if (checkCell == null || checkCell.Unit != null)
                        {
                            pathIsClear = false;
                            break;
                        }
                    }

                    if (pathIsClear)
                    {
                        Unit movingUnit = _selectedUnit;
                        _selectedUnit = null;
                        _targetCell = null;

                        _currentPlayer.MoveUnit(movingUnit, cell, EndTurn);

                        Debug.Log("Дамка переместилась!");
                        return;
                    }
                }
            }

            // Обычный ход
            if (Mathf.Approximately(deltaX, direction * 2f) &&
                Mathf.Approximately(Mathf.Abs(deltaZ), 2f))
            {
                Unit movingUnit = _selectedUnit;

                float kingPosition = _currentPlayer.Team == Team.Player1 ? 0f : 14f;

                if (Mathf.Abs(cell.transform.position.x - kingPosition) < 0.1f)
                    movingUnit.BecomeKing();

                _selectedUnit = null;
                _targetCell = null;

                _currentPlayer.MoveUnit(movingUnit, cell, EndTurn);

                Debug.Log("Ход завершён!");
                return;
            }

            // Взятие обычной шашкой
            if (Mathf.Approximately(Mathf.Abs(deltaX), 4f) &&
                Mathf.Approximately(Mathf.Abs(deltaZ), 4f))
            {
                Vector3 middlePosition = new Vector3(
                    startPosition.x + Mathf.Sign(deltaX) * 2f,
                    startPosition.y,
                    startPosition.z + Mathf.Sign(deltaZ) * 2f
                );

                Cell middleCell = FindCellAtPosition(middlePosition);

                if (middleCell != null &&
                    middleCell.Unit != null &&
                    middleCell.Unit.Team != _currentPlayer.Team)
                {
                    Unit capturedUnit = middleCell.Unit;

                    if (capturedUnit.Team == Team.Player1)
                        _player1.RemoveUnit(capturedUnit);
                    else
                        _player2.RemoveUnit(capturedUnit);

                    capturedUnit.Remove();

                    Unit movingUnit = _selectedUnit;
                    _selectedUnit = null;
                    _targetCell = null;

                    _currentPlayer.MoveUnit(movingUnit, cell, EndTurn);

                    Debug.Log("Шашка соперника взята!");
                    return;
                }
            }

            Debug.Log("Недопустимый ход!");
            _targetCell = null;
        }

        public void EndTurn()
        {
            if (_currentPlayer == null)
                return;

            SwitchTurn();
        }

    }
}