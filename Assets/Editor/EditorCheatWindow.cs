using System.Reflection;
using Netologia.Necro.Controllers;
using Netologia.Necro.Managers;
using Netologia.Necro.Units;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using Debug = UnityEngine.Debug;

namespace Netologia.Necro.Editor.Cheates
{
    public class EditorCheatWindow : EditorWindow
    {
        private EditorControls _controls;
        private CellManager _cellManager;
        private Cell _targetCell;

        [MenuItem("Netologia/Windows/Editor Cheat Window")]
        public static void ShowWindow()
        {
            GetWindow<EditorCheatWindow>(false, "Editor Cheat Window", true);
        }

        private void OnEnable()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;

            UnsubscribeFromCells();
            DisableControls();
        }

        private void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                EnableControls();
                SubscribeToCells();
            }
            else if (state == PlayModeStateChange.ExitingPlayMode)
            {
                UnsubscribeFromCells();
                DisableControls();
            }
        }

        private void EnableControls()
        {
            DisableControls();

            _controls = new EditorControls();

            _controls.Cheats.NextTurn.performed += OnNextTurnPerformed;
            _controls.Cheats.Kill.performed += OnKillPerformed;

            _controls.Enable();

            Debug.Log("Editor Cheats включены!");
        }

        private void DisableControls()
        {
            if (_controls == null)
                return;

            _controls.Cheats.NextTurn.performed -= OnNextTurnPerformed;
            _controls.Cheats.Kill.performed -= OnKillPerformed;

            _controls.Disable();
            _controls.Dispose();

            _controls = null;
        }

        private void SubscribeToCells()
        {
            UnsubscribeFromCells();

            _cellManager = FindObjectOfType<CellManager>();

            if (_cellManager == null)
            {
                Debug.LogError("CellManager не найден!");
                return;
            }

            _cellManager.OnCellClicked += OnCellClicked;
        }

        private void UnsubscribeFromCells()
        {
            if (_cellManager != null)
                _cellManager.OnCellClicked -= OnCellClicked;

            _cellManager = null;
            _targetCell = null;
        }

        private void OnCellClicked(Cell cell)
        {
            _targetCell = null;

            if (cell == null || cell.Unit == null)
                return;

            var controller = FindObjectOfType<BattleController>();

            if (controller == null || controller.CurrentPlayer == null)
                return;

            if (cell.Unit.Team == controller.CurrentPlayer.Team)
                return;

            _targetCell = cell;
        }

        private void OnNextTurnPerformed(InputAction.CallbackContext context)
        {
            if (!EditorApplication.isPlaying)
                return;

            var controller = FindObjectOfType<BattleController>();

            if (controller == null)
            {
                Debug.LogError("BattleController не найден!");
                return;
            }

            controller.EndTurn();

            Debug.Log("Чит NextTurn: ход передан следующему игроку!");
        }

        private void OnKillPerformed(InputAction.CallbackContext context)
        {
            if (!EditorApplication.isPlaying)
                return;

            if (_targetCell == null || _targetCell.Unit == null)
            {
                Debug.LogWarning("Сначала выберите вражескую шашку!");
                return;
            }

            var controller = FindObjectOfType<BattleController>();

            if (controller == null || controller.CurrentPlayer == null)
                return;

            Unit targetUnit = _targetCell.Unit;

            if (targetUnit.Team == controller.CurrentPlayer.Team)
            {
                Debug.LogWarning("Нельзя уничтожить свою шашку!");
                return;
            }

            if (!TryGetData(controller, out PlayerController player1,
                    out PlayerController player2))
                return;

            if (targetUnit.Team == player1.Team)
                player1.RemoveUnit(targetUnit);
            else
                player2.RemoveUnit(targetUnit);

            targetUnit.Remove();

            _targetCell = null;

            Debug.Log("Чит Kill: вражеская шашка уничтожена!");
        }

        private bool TryGetData(BattleController controller, out PlayerController player1, out PlayerController player2)
        {
            var type = controller.GetType();

            var player1Field = type.GetField("_player1", BindingFlags.Instance | BindingFlags.NonPublic);

            var player2Field = type.GetField("_player2", BindingFlags.Instance | BindingFlags.NonPublic);

            player1 = player1Field?.GetValue(controller) as PlayerController;
            player2 = player2Field?.GetValue(controller) as PlayerController;

            if (player1 == null || player2 == null)
            {
                Debug.LogError("Не удалось получить игроков из BattleController!");
                return false;
            }

            return true;
        }
    }
}