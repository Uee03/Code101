using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using UnityEngine;

namespace Code101.Saving
{
    /// <summary>
    /// IMGUI overlay for the demo scene. Owns its own store in <c>persistentDataPath/Code101Demo</c> so the demo never
    /// touches the real saves of <see cref="SaveDemo"/> or your game, and shows what every load reported.
    /// </summary>
    public sealed class SavingDemoPanel : MonoBehaviour
    {
        private const string FolderName = "Code101Demo";
        private const string BackupSuffix = ".bak";
        private const string CorruptText = "{ this is not a save file";
        private const int SlotCount = 3;
        private const int ScoreStep = 10;

        private static readonly string[] _saveSlotLabels = { "Save slot 0", "Save slot 1", "Save slot 2" };
        private static readonly string[] _loadSlotLabels = { "Load slot 0", "Load slot 1", "Load slot 2" };

        [SerializeField] private AutoSaveTrigger _autoSave;
        [SerializeField] private string _title = "Saving data demo";
        [SerializeField] private string _saveName = "progress";

        [SerializeField, TextArea]
        private string[] _instructions =
        {
            "Add score, then Save now twice: the second save keeps the first file as a .bak.",
            "Corrupt save file, then Load: the status shows RecoveredFromBackup.",
            "Write old-schema (V1) file, then Load: the status shows WasMigrated; Save now stores schema 2.",
            "Autosave runs on the countdown below (interval from the AutoSaveTrigger).",
            "Save to slot N and List slots use SaveSlots; Delete save removes the file and its .bak.",
        };

        private FileSaveStore _store;
        private ISaveService _service;
        private SaveSlots<GameProgress> _slots;
        private SaveKey _key;
        private GameProgress _progress = new();
        private CancellationToken _destroyToken;
        private string _root;
        private string _folderText;
        private string _status = "Loading...";
        private string _shownStatus;
        private string _statusLabel = string.Empty;
        private string _fileInfo = "File: not read yet";
        private string _progressText = string.Empty;
        private string _slotsText = string.Empty;
        private string _countdownText = string.Empty;
        private int _countdownSecond = -1;
        private float _nextAutoSaveTime;
        private bool _canSave;
        private bool _isBusy;
        private GUIStyle _titleStyle;
        private GUIStyle _wrapStyle;

        private void Awake()
        {
            _destroyToken = destroyCancellationToken;
            _key = new SaveKey(_saveName);
            _root = Path.Combine(Application.persistentDataPath, FolderName);
            _folderText = "Folder: " + _root;
            SaveMigrations migrations = new SaveMigrations().Add<GameProgress>(new GameProgressV1ToV2Migration());
            _store = new FileSaveStore(_root, migrations);
            _service = new SaveService(_store);
            _slots = new SaveSlots<GameProgress>(_store, _saveName, SlotCount);
            UpdateProgressText();
        }

        private void OnEnable()
        {
            if (_autoSave != null)
            {
                _autoSave.SaveRequested += OnSaveRequested;
                _nextAutoSaveTime = Time.unscaledTime + _autoSave.IntervalSeconds;
            }
        }

        private void OnDisable()
        {
            if (_autoSave != null)
            {
                _autoSave.SaveRequested -= OnSaveRequested;
            }
        }

        private async void Start()
        {
            await LoadAsync();
        }

        private void Update()
        {
            if (_autoSave == null)
            {
                return;
            }

            float now = Time.unscaledTime;
            if (now >= _nextAutoSaveTime)
            {
                _nextAutoSaveTime = now + _autoSave.IntervalSeconds;
            }

            int second = Mathf.CeilToInt(_nextAutoSaveTime - now);
            if (second != _countdownSecond)
            {
                _countdownSecond = second;
                _countdownText = "Next autosave in " + second + " s";
            }
        }

        private void OnGUI()
        {
            EnsureStyles();
            float height = Screen.height - 40f;
            GUILayout.BeginArea(new Rect(20f, 20f, 480f, height));
            DrawInfo();
            GUILayout.EndArea();

            GUILayout.BeginArea(new Rect(520f, 20f, 280f, height));
            DrawButtons();
            GUILayout.EndArea();
        }

        private void DrawInfo()
        {
            GUILayout.Label(_title, _titleStyle);
            for (int i = 0; i < _instructions.Length; i++)
            {
                GUILayout.Label(_instructions[i], _wrapStyle);
            }

            GUILayout.Space(8f);
            GUILayout.Label(_progressText, _wrapStyle);
            GUILayout.Label(_countdownText, _wrapStyle);
            if (!ReferenceEquals(_status, _shownStatus))
            {
                _shownStatus = _status;
                _statusLabel = "Status: " + _status;
            }

            GUILayout.Label(_statusLabel, _wrapStyle);
            GUILayout.Label(_fileInfo, _wrapStyle);
            GUILayout.Label(_folderText, _wrapStyle);
            if (_slotsText.Length > 0)
            {
                GUILayout.Label(_slotsText, _wrapStyle);
            }
        }

        private void DrawButtons()
        {
            GUI.enabled = !_isBusy;
            if (GUILayout.Button("Add score (+10)"))
            {
                _progress.HighScore += ScoreStep;
                UpdateProgressText();
            }

            GUI.enabled = _canSave && !_isBusy;
            if (GUILayout.Button("Save now"))
            {
                OnSaveNowClicked();
            }

            GUI.enabled = !_isBusy;
            if (GUILayout.Button("Load"))
            {
                OnLoadClicked();
            }

            if (GUILayout.Button("Delete save"))
            {
                OnDeleteClicked();
            }

            if (GUILayout.Button("Corrupt save file on disk"))
            {
                CorruptPrimaryFile();
            }

            if (GUILayout.Button("Write old-schema (V1) file"))
            {
                WriteSchemaOneFile();
            }

            DrawSlotButtons();
#if UNITY_EDITOR
            if (GUILayout.Button("Open save folder"))
            {
                Directory.CreateDirectory(_root);
                UnityEditor.EditorUtility.RevealInFinder(_root);
            }
#endif
            GUI.enabled = true;
        }

        private void DrawSlotButtons()
        {
            GUILayout.BeginHorizontal();
            GUI.enabled = _canSave && !_isBusy;
            for (int slot = 0; slot < SlotCount; slot++)
            {
                if (GUILayout.Button(_saveSlotLabels[slot]))
                {
                    OnSaveSlotClicked(slot);
                }
            }

            GUILayout.EndHorizontal();

            GUI.enabled = !_isBusy;
            GUILayout.BeginHorizontal();
            for (int slot = 0; slot < SlotCount; slot++)
            {
                if (GUILayout.Button(_loadSlotLabels[slot]))
                {
                    OnLoadSlotClicked(slot);
                }
            }

            GUILayout.EndHorizontal();
            if (GUILayout.Button("List slots"))
            {
                OnListSlotsClicked();
            }
        }

        private async void OnSaveRequested(SaveReason reason)
        {
            if (!_canSave)
            {
                if (reason == SaveReason.Manual)
                {
                    _status = "Save skipped: press Load first so the unreadable file is not overwritten.";
                }

                return;
            }

            try
            {
                if (AutoSaveTrigger.MustFinishSynchronously(reason))
                {
                    _service.Save(_key, _progress);
                    _status = "Saved (blocking) because of " + reason;
                }
                else
                {
                    await _service.SaveAsync(_key, _progress, CancellationToken.None);
                    _status = "Saved (async) because of " + reason;
                }
            }
            catch (Exception ex)
            {
                _status = "Save failed: " + ex.Message;
                Debug.LogException(ex);
            }

            RefreshFileInfo();
        }

        private void OnSaveNowClicked()
        {
            if (_autoSave != null)
            {
                _autoSave.RequestSaveNow();
                return;
            }

            OnSaveRequested(SaveReason.Manual);
        }

        private async void OnLoadClicked()
        {
            await LoadAsync();
        }

        private async void OnDeleteClicked()
        {
            _isBusy = true;
            try
            {
                await _service.DeleteAsync(_key, CancellationToken.None);
                _progress = new GameProgress();
                _canSave = true;
                _status = "Deleted the save and its backup. Starting fresh.";
                UpdateProgressText();
            }
            catch (Exception ex)
            {
                _status = "Delete failed: " + ex.Message;
                Debug.LogException(ex);
            }
            finally
            {
                _isBusy = false;
            }

            RefreshFileInfo();
        }

        private async void OnSaveSlotClicked(int slot)
        {
            _isBusy = true;
            try
            {
                string label = "Score " + _progress.HighScore;
                await _slots.SaveAsync(slot, _progress, label, CancellationToken.None);
                _status = "Saved slot " + slot + " (" + label + ").";
            }
            catch (Exception ex)
            {
                _status = "Slot save failed: " + ex.Message;
                Debug.LogException(ex);
            }
            finally
            {
                _isBusy = false;
            }
        }

        private async void OnLoadSlotClicked(int slot)
        {
            _isBusy = true;
            try
            {
                LoadResult<GameProgress> result = await _slots.LoadAsync(slot, _destroyToken);
                if (result.Status == LoadStatus.NotFound)
                {
                    _status = "Slot " + slot + " is empty.";
                }
                else
                {
                    ApplyLoadResult(result);
                }
            }
            catch (OperationCanceledException)
            {
                _status = "Load cancelled.";
            }
            finally
            {
                _isBusy = false;
            }
        }

        private async void OnListSlotsClicked()
        {
            _isBusy = true;
            try
            {
                IReadOnlyList<SaveSlotInfo> infos = await _slots.ListInfosAsync(_destroyToken);
                _slotsText = FormatSlots(infos);
            }
            catch (OperationCanceledException)
            {
                _status = "List cancelled.";
            }
            finally
            {
                _isBusy = false;
            }
        }

        private async Awaitable LoadAsync()
        {
            _isBusy = true;
            try
            {
                LoadResult<GameProgress> result = await _store.LoadAsync<GameProgress>(_key, _destroyToken);
                ApplyLoadResult(result);
            }
            catch (OperationCanceledException)
            {
                _status = "Load cancelled.";
            }
            finally
            {
                _isBusy = false;
            }

            RefreshFileInfo();
        }

        private void ApplyLoadResult(LoadResult<GameProgress> result)
        {
            switch (result.Status)
            {
                case LoadStatus.Ok:
                    _progress = result.Value;
                    _canSave = true;
                    _status = DescribeOk(result);
                    break;
                case LoadStatus.NotFound:
                    _progress = new GameProgress();
                    _canSave = true;
                    _status = "NotFound: no save yet, starting with defaults.";
                    break;
                default:
                    // Saving stays off so the unreadable file is never overwritten.
                    _canSave = false;
                    _status = "Corrupt (" + result.ErrorKind + "): " + result.Error + " Saving is off.";
                    break;
            }

            UpdateProgressText();
        }

        private void CorruptPrimaryFile()
        {
            string path = _store.GetFilePath(_key);
            if (!File.Exists(path))
            {
                _status = "Nothing to corrupt: save first.";
                return;
            }

            try
            {
                File.WriteAllText(path, CorruptText);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                _status = "Could not write the file: " + ex.Message;
                return;
            }

            _canSave = false;
            _status = "Wrote garbage into the primary file. Press Load.";
            RefreshFileInfo();
        }

        private void WriteSchemaOneFile()
        {
            GameProgressV1 old = new() { Score = 500, GamesPlayed = 3 };
            SaveEnvelope envelope = new()
            {
                SchemaVersion = 1,
                Payload = JsonUtility.ToJson(old),
                SavedAtUtc = DateTime.UtcNow.ToString("O"),
            };

            try
            {
                string path = _store.GetFilePath(_key);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, JsonUtility.ToJson(envelope));
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                _status = "Could not write the file: " + ex.Message;
                return;
            }

            _canSave = false;
            _status = "Wrote a schema 1 file (Score 500). Press Load to migrate it.";
            RefreshFileInfo();
        }

        private void RefreshFileInfo()
        {
            string path = _store.GetFilePath(_key);
            string backup = File.Exists(path + BackupSuffix) ? "yes" : "no";
            if (!File.Exists(path))
            {
                _fileInfo = "Primary file: none. Backup (.bak): " + backup;
                return;
            }

            try
            {
                SaveEnvelope envelope = JsonUtility.FromJson<SaveEnvelope>(File.ReadAllText(path));
                int current = SaveSchemaVersionAttribute.GetVersion(typeof(GameProgress));
                _fileInfo = "Primary file: schema " + envelope.SchemaVersion + " (current " + current
                    + "), saved at " + envelope.SavedAtUtc + " UTC. Backup (.bak): " + backup;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException
                || ex is ArgumentException)
            {
                _fileInfo = "Primary file: unreadable. Backup (.bak): " + backup;
            }
        }

        private void UpdateProgressText()
        {
            _progressText = "High score: " + _progress.HighScore + "   Games played: " + _progress.GamesPlayed;
        }

        private void EnsureStyles()
        {
            if (_wrapStyle != null)
            {
                return;
            }

            _wrapStyle = new GUIStyle(GUI.skin.label) { wordWrap = true };
            _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, wordWrap = true };
        }

        private static string DescribeOk(LoadResult<GameProgress> result)
        {
            StringBuilder builder = new("Ok");
            if (result.RecoveredFromBackup)
            {
                builder.Append(", RecoveredFromBackup (the primary file was unreadable, the .bak was used)");
            }

            if (result.WasMigrated)
            {
                builder.Append(", WasMigrated (old schema upgraded in memory; Save now stores it as schema 2)");
            }

            return builder.ToString();
        }

        private static string FormatSlots(IReadOnlyList<SaveSlotInfo> infos)
        {
            if (infos.Count == 0)
            {
                return "Slots: none saved yet.";
            }

            StringBuilder builder = new("Slots (newest first):");
            for (int i = 0; i < infos.Count; i++)
            {
                SaveSlotInfo info = infos[i];
                builder.Append("\nSlot ").Append(info.Slot).Append(": ").Append(info.Label)
                    .Append(", schema ").Append(info.DataSchemaVersion)
                    .Append(", saved ").Append(info.SavedAtUtc);
            }

            return builder.ToString();
        }
    }
}
