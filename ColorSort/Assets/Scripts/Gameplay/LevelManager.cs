using System;
using System.Collections;
using System.Collections.Generic;
using ColorSortMaster.Ads;
using ColorSortMaster.Core;
using ColorSortMaster.Data;
using ColorSortMaster.Systems;
using ColorSortMaster.UI;
using UnityEngine;

namespace ColorSortMaster.Gameplay
{
    public struct LevelResult
    {
        public int levelNumber;
        public int moves;
        public int parMoves;
        public int stars;
        public int coinsEarned;
        public int previousStars;
    }

    /// <summary>
    /// Owns the board: level load, tube layout, pour orchestration, hint/undo/restart
    /// and the victory sequence. All ad calls happen at natural transitions only.
    /// </summary>
    public class LevelManager : MonoBehaviour
    {
        [Header("Board")]
        [SerializeField] private RectTransform _boardContainer;
        [SerializeField] private TubeController _tubePrefab;
        [SerializeField] private float _tubeMaxWidth = 152f;
        [SerializeField] private float _tubeMinWidth = 74f;
        [SerializeField] private float _tubeAspect = 2.9f;
        [SerializeField] private float _spacingX = 18f;
        [SerializeField] private float _spacingY = 76f;

        private readonly PourManager _pourManager = new PourManager();
        private readonly List<TubeController> _tubes = new List<TubeController>();

        private PourFX _pourFx;
        private LevelDefinition _level;
        private int _selectedTubeIndex = -1;
        private bool _isAnimating = true;
        private bool _isComplete;
        private bool _completionStarted;
        private (int source, int target)? _activeHint;

        public int MoveCount => _pourManager.MoveCount;
        public int ParMoves => _level != null ? _level.parMoves : 0;
        public int UndosUsed => _pourManager.UndosUsed;
        public bool CanUndo => !_isAnimating && !_isComplete && _pourManager.CanUndo;
        public bool CanInteract => !_isAnimating && !_isComplete;
        public bool IsComplete => _isComplete;
        public bool IsAnimating => _isAnimating;
        public LevelDefinition CurrentLevel => _level;
        public int TubeCount => _tubes.Count;

        public event Action<LevelDefinition> OnLevelLoaded;
        public event Action<int, int> OnLevelStateChanged;        // level, moves
        public event Action<LevelResult> OnLevelCompleted;
        public event Action<string> OnStatusMessage;
        public event Action<bool> OnInputLockChanged;

        private void Awake()
        {
            if (_boardContainer == null)
            {
                _boardContainer = transform as RectTransform;
            }
        }

        private void Start()
        {
            int levelNumber = GameManager.Instance != null ? GameManager.Instance.CurrentLevelNumber : 1;
            LoadLevel(levelNumber);
        }

        // ==================================================================
        //  LOAD / LAYOUT
        // ==================================================================
        public void LoadLevel(int levelNumber)
        {
            StopAllCoroutines();

            GameManager manager = GameManager.Instance;
            _level = manager != null && manager.LevelDatabase != null
                ? manager.LevelDatabase.GetLevel(levelNumber)
                : null;

            if (_level == null)
            {
                Status("Level data is missing.");
                return;
            }

            ClearBoard();
            _pourManager.Initialize(_level);
            _selectedTubeIndex = -1;
            _isComplete = false;
            _completionStarted = false;
            _isAnimating = true;
            _activeHint = null;

            if (_pourFx == null)
            {
                _pourFx = PourFX.Create(_boardContainer);
            }

            BuildTubes();

            manager?.SetState(GameState.Playing);
            OnLevelLoaded?.Invoke(_level);
            OnInputLockChanged?.Invoke(true);

            NotifyState();
            StartCoroutine(EntranceSequence());
        }

        private void ClearBoard()
        {
            if (_boardContainer == null) return;

            for (int i = _boardContainer.childCount - 1; i >= 0; i--)
            {
                Transform child = _boardContainer.GetChild(i);
                if (child == null) continue;
                if (_pourFx != null && child == _pourFx.transform) continue;
                Destroy(child.gameObject);
            }
            _tubes.Clear();
        }

        private void BuildTubes()
        {
            if (_tubePrefab == null || _boardContainer == null)
            {
                Status("Tube prefab is missing. Run the Color Sort Master setup menu.");
                return;
            }

            int count = _level.tubes.Count;
            if (count == 0) return;

            int perRow = count <= 5 ? count : Mathf.CeilToInt(count / 2f);
            int rows = Mathf.CeilToInt(count / (float)perRow);

            Vector2 boardSize = _boardContainer.rect.size;
            if (boardSize.x < 10f || boardSize.y < 10f) boardSize = new Vector2(980f, 980f);

            float maxWidthForRow = (boardSize.x - 48f - (perRow - 1) * _spacingX) / Mathf.Max(1, perRow);
            float width = Mathf.Clamp(maxWidthForRow, _tubeMinWidth, _tubeMaxWidth);
            float height = width * _tubeAspect;

            float availableRowHeight = (boardSize.y - (rows - 1) * _spacingY - 24f) / Mathf.Max(1, rows);
            if (height > availableRowHeight)
            {
                height = Mathf.Max(150f, availableRowHeight);
                width = height / _tubeAspect;
            }

            float totalHeight = rows * height + (rows - 1) * _spacingY;
            float startY = totalHeight * 0.5f - height * 0.5f;

            for (int i = 0; i < count; i++)
            {
                int row = i / perRow;
                int column = i % perRow;
                int itemsInRow = Mathf.Min(perRow, count - row * perRow);
                float x = (column - (itemsInRow - 1) * 0.5f) * (width + _spacingX);
                float y = startY - row * (height + _spacingY);

                TubeController tube = Instantiate(_tubePrefab, _boardContainer);
                tube.name = $"Tube_{i:00}";

                RectTransform rt = (RectTransform)tube.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(width, height);
                rt.anchoredPosition = new Vector2(x, y);
                rt.localScale = Vector3.one;
                rt.localEulerAngles = Vector3.zero;

                tube.Setup(i, HandleTubeClicked);
                tube.SyncData(_pourManager.Tubes[i]);
                tube.SetInputLocked(true);
                tube.PlayEntrance(i * GameSettings.TubeEntranceStagger);

                _tubes.Add(tube);
            }

            if (_pourFx != null) _pourFx.transform.SetAsLastSibling();
        }

        private IEnumerator EntranceSequence()
        {
            float total = GameSettings.TubeEntranceDuration +
                          Mathf.Max(0, _tubes.Count - 1) * GameSettings.TubeEntranceStagger;
            yield return new WaitForSeconds(total + 0.05f);

            _isAnimating = false;
            SetInputLocked(false);
            OnInputLockChanged?.Invoke(false);
            NotifyState();

            if (_level != null && _level.levelNumber == 1)
            {
                Status("Tap a tube to lift it, then tap another to pour.");
            }
        }

        // ==================================================================
        //  INPUT
        // ==================================================================
        private void HandleTubeClicked(int index)
        {
            if (_isAnimating || _isComplete || _level == null) return;
            if (index < 0 || index >= _pourManager.Tubes.Count) return;

            ClearHint();

            if (_selectedTubeIndex < 0)
            {
                if (_pourManager.Tubes[index].IsEmpty)
                {
                    Status("Pick a tube that has liquid.");
                    AudioManager.Instance?.PlayInvalidMove();
                    return;
                }

                SelectTube(index);
                return;
            }

            if (_selectedTubeIndex == index)
            {
                DeselectAll();
                return;
            }

            int source = _selectedTubeIndex;

            if (!_pourManager.CanPour(source, index))
            {
                _tubes[index].PlayInvalidBump();
                AudioManager.Instance?.PlayInvalidMove();
                HapticsManager.VibrateLight();

                TubeData sourceData = _pourManager.Tubes[source];
                TubeData targetData = _pourManager.Tubes[index];

                if (targetData.IsFull) Status("That tube is already full.");
                else if (!targetData.IsEmpty && targetData.TopColor != sourceData.TopColor) Status("Colors must match.");
                else Status("That pour is not possible.");
                return;
            }

            StartPour(source, index);
        }

        private void SelectTube(int index)
        {
            _selectedTubeIndex = index;
            _tubes[index].SetSelected(true);
            AudioManager.Instance?.PlayTubeSelect();
            HapticsManager.VibrateLight();
        }

        public void DeselectAll()
        {
            _selectedTubeIndex = -1;
            for (int i = 0; i < _tubes.Count; i++)
            {
                _tubes[i].SetSelected(false);
            }
        }

        private void StartPour(int sourceIndex, int targetIndex)
        {
            TubeData sourceData = _pourManager.Tubes[sourceIndex];
            TubeData targetData = _pourManager.Tubes[targetIndex];

            int amount = MoveValidator.CalculatePourAmount(sourceData, targetData);
            int colorId = sourceData.TopColor;
            int targetOldCount = targetData.Count;

            if (!_pourManager.TryPour(sourceIndex, targetIndex, out MoveRecord record))
            {
                return;
            }

            int sourceNewCount = sourceData.Count;
            bool targetCompleted = targetData.IsCompletedUniform;
            bool sourceCompleted = sourceData.IsCompletedUniform;

            _isAnimating = true;
            _selectedTubeIndex = -1;
            SetInputLocked(true);
            OnInputLockChanged?.Invoke(true);

            TubeController sourceTube = _tubes[sourceIndex];
            TubeController targetTube = _tubes[targetIndex];

            sourceTube.PlayPourTo(
                targetTube,
                amount,
                colorId,
                sourceNewCount,
                targetOldCount,
                targetCompleted,
                sourceCompleted,
                _pourFx,
                () =>
                {
                    _isAnimating = false;
                    SetInputLocked(false);
                    OnInputLockChanged?.Invoke(false);
                    NotifyState();

                    AudioManager.Instance?.PlayPour();

                    if (_pourManager.IsLevelComplete())
                    {
                        if (!_completionStarted)
                        {
                            StartCoroutine(CompletionSequence());
                        }
                        return;
                    }

                    if (!WinConditionChecker.HasAnyValidMove(_pourManager.Tubes))
                    {
                        Status("No moves left. Undo or restart the level.");
                    }
                });
        }

        private void SetInputLocked(bool locked)
        {
            for (int i = 0; i < _tubes.Count; i++)
            {
                _tubes[i].SetInputLocked(locked);
            }
        }

        // ==================================================================
        //  VICTORY
        // ==================================================================
        private IEnumerator CompletionSequence()
        {
            _completionStarted = true;
            _isComplete = true;
            SetInputLocked(true);

            GameManager.Instance?.SetState(GameState.Victory);

            int stars = _pourManager.ComputeStars(_level);
            int previousStars = SaveManager.GetStarsForLevel(_level.levelNumber);
            int reward = GameSettings.LevelCompleteCoins;
            if (stars >= 3) reward += GameSettings.ThreeStarBonusCoins;

            int totalLevels = GameManager.Instance != null && GameManager.Instance.LevelDatabase != null
                ? GameManager.Instance.LevelDatabase.TotalLevels
                : GameSettings.TotalGameLevels;

            SaveManager.MarkLevelCompleted(_level.levelNumber, stars, totalLevels);
            CoinManager.AddCoins(reward);
            AdManager.Instance?.NotifyLevelCompleted();

            AudioManager.Instance?.PlayVictory();
            HapticsManager.VibrateSuccess();

            yield return new WaitForSeconds(0.5f);

            for (int i = 0; i < _tubes.Count; i++)
            {
                _tubes[i].UpdateCompletionVisual(true);
                yield return new WaitForSeconds(0.045f);
            }

            if (_boardContainer != null)
            {
                ConfettiBurst.PlayRain(_boardContainer, 70);
            }

            yield return new WaitForSeconds(0.85f);

            LevelResult result = new LevelResult
            {
                levelNumber = _level.levelNumber,
                moves = _pourManager.MoveCount,
                parMoves = _level.parMoves,
                stars = stars,
                coinsEarned = reward,
                previousStars = previousStars
            };

            OnLevelCompleted?.Invoke(result);
        }

        // ==================================================================
        //  ACTIONS (HUD)
        // ==================================================================
        public bool Undo()
        {
            if (_isAnimating || _isComplete)
            {
                Status("Finish the current pour first.");
                return false;
            }

            if (!_pourManager.TryUndo(out MoveRecord record))
            {
                Status("Nothing to undo.");
                return false;
            }

            ClearHint();
            DeselectAll();

            _tubes[record.sourceIndex].SyncData(_pourManager.Tubes[record.sourceIndex]);
            _tubes[record.targetIndex].SyncData(_pourManager.Tubes[record.targetIndex]);

            AudioManager.Instance?.PlayUndo();
            HapticsManager.VibrateLight();
            NotifyState();
            return true;
        }

        public void RestartLevel()
        {
            if (_level == null) return;
            LoadLevel(_level.levelNumber);
        }

        public bool ShowHint()
        {
            if (_isAnimating || _isComplete)
            {
                Status("Wait for the pour to finish.");
                return false;
            }

            if (!HintSolver.TryFindBestMove(_pourManager.Tubes, out int source, out int target))
            {
                Status("No moves left. Undo or restart.");
                return false;
            }

            ClearHint();
            _activeHint = (source, target);
            _tubes[source].SetHintHighlight(true);
            _tubes[target].SetHintHighlight(true);
            Status("Pour from one glowing tube into the other.");
            return true;
        }

        public void ClearHint()
        {
            if (_activeHint == null) return;

            int source = _activeHint.Value.source;
            int target = _activeHint.Value.target;
            if (source >= 0 && source < _tubes.Count) _tubes[source].SetHintHighlight(false);
            if (target >= 0 && target < _tubes.Count) _tubes[target].SetHintHighlight(false);
            _activeHint = null;
        }

        public void Status(string message)
        {
            OnStatusMessage?.Invoke(message);
        }

        private void NotifyState()
        {
            OnLevelStateChanged?.Invoke(_level != null ? _level.levelNumber : 0, _pourManager.MoveCount);
        }
    }
}
