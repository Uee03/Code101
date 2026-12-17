using System;
using System.IO;
using System.Threading;
using UnityEngine;

namespace Code101.Saving
{
    /// <summary>
    /// Demo with an on-screen IMGUI panel. Loads <see cref="GameProgress"/> from a file under
    /// Application.persistentDataPath, lets you change and save it, and shows the status. Add it to an empty
    /// GameObject together with an <see cref="AutoSaveTrigger"/> and assign the trigger.
    /// </summary>
    public sealed class SaveDemo : MonoBehaviour
    {
        private const string FolderName = "Code101Saving";

        [SerializeField] private AutoSaveTrigger _autoSave;
        [SerializeField] private string _saveName = "progress";

        private FileSaveStore _fileStore;
        private ISaveService _service;
        private SaveKey _key;
        private GameProgress _progress = new();
        private string _status = "Loading...";
        private bool _canSave;
        private bool _isBusy;
        private CancellationToken _destroyToken;

        private void Awake()
        {
            // The docs say to cache the token before the object is destroyed.
            _destroyToken = destroyCancellationToken;
            _key = new SaveKey(_saveName);
            SaveMigrations migrations = new SaveMigrations().Add<GameProgress>(new GameProgressV1ToV2Migration());
            _fileStore = new FileSaveStore(Path.Combine(Application.persistentDataPath, FolderName), migrations);
            _service = new SaveService(_fileStore);
        }

        private void OnEnable()
        {
            if (_autoSave != null)
            {
                _autoSave.SaveRequested += OnSaveRequested;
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
            await LoadProgressAsync();
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(20f, 20f, 520f, 360f));
            GUILayout.Label("File: " + _fileStore.GetFilePath(_key));
            GUILayout.Label("High score: " + _progress.HighScore + "   Games played: " + _progress.GamesPlayed);
            GUILayout.Label("Status: " + _status);

            GUI.enabled = _canSave && !_isBusy;
            if (GUILayout.Button("Add 10 to high score"))
            {
                _progress.HighScore += 10;
            }

            if (GUILayout.Button("Save (async)"))
            {
                SaveAsyncClicked();
            }

            if (GUILayout.Button("Save (blocking)"))
            {
                SaveBlockingClicked();
            }

            GUI.enabled = !_isBusy;
            if (GUILayout.Button("Reload from disk"))
            {
                ReloadClicked();
            }

            if (GUILayout.Button("Write an old schema 1 file (Score field)"))
            {
                WriteSchemaOneFile();
            }

            if (GUILayout.Button("Delete save and backup"))
            {
                DeleteClicked();
            }

            GUI.enabled = true;
            GUILayout.EndArea();
        }

        private async void OnSaveRequested(SaveReason reason)
        {
            if (!_canSave)
            {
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
                    // A save we already decided to make should finish, so no destroy token here.
                    await _service.SaveAsync(_key, _progress, CancellationToken.None);
                    _status = "Saved (async) because of " + reason;
                }
            }
            catch (Exception ex)
            {
                _status = "Save failed: " + ex.Message;
                Debug.LogException(ex);
            }
        }

        private async void SaveAsyncClicked()
        {
            try
            {
                await _service.SaveAsync(_key, _progress, CancellationToken.None);
                _status = "Saved (async).";
            }
            catch (Exception ex)
            {
                _status = "Save failed: " + ex.Message;
                Debug.LogException(ex);
            }
        }

        private void SaveBlockingClicked()
        {
            try
            {
                _service.Save(_key, _progress);
                _status = "Saved (blocking).";
            }
            catch (Exception ex)
            {
                _status = "Save failed: " + ex.Message;
                Debug.LogException(ex);
            }
        }

        private async void ReloadClicked()
        {
            await LoadProgressAsync();
        }

        private async void DeleteClicked()
        {
            try
            {
                await _service.DeleteAsync(_key, CancellationToken.None);
                _progress = new GameProgress();
                _canSave = true;
                _status = "Deleted. Starting fresh.";
            }
            catch (Exception ex)
            {
                _status = "Delete failed: " + ex.Message;
                Debug.LogException(ex);
            }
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
            string path = _fileStore.GetFilePath(_key);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonUtility.ToJson(envelope));
            _status = "Wrote a schema 1 file. Press Reload to migrate it.";
        }

        private async Awaitable LoadProgressAsync()
        {
            _isBusy = true;
            _canSave = false;
            try
            {
                _progress = await _service.LoadOrCreateAsync<GameProgress>(_key, _destroyToken);
                _canSave = true;
                _status = "Loaded.";
            }
            catch (SaveCorruptException ex)
            {
                // Saving stays disabled so the unreadable file is never overwritten.
                _status = ex.Message;
                Debug.LogError(ex.Message);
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
    }
}
