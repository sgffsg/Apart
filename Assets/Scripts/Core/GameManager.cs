using System;
using System.Globalization;
using System.IO;
using Scripts.Data;
using Scripts.Runtime;
using UnityEngine;

namespace Scripts.Core
{
    public class GameManager : MonoBehaviour
    {
        #region Singleton
        private static GameManager _instance;
        public static GameManager Instance => _instance;
        #endregion

        #region Data
        [SerializeField] private GameData data = new();
        public GameData Data => data;
        #endregion
        
        public int SelectedLevel { get; set; } = 1;
        
        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
            LoadData();
            
            #if UNITY_EDITOR
            Debugger.Log(LogType.Log, $"Application started on Platform: {Application.platform} with FrameRate: {Application.targetFrameRate}.");
            #endif
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }
        
        public static GameManager EnsureExists()
        {
            if (Instance != null)
            {
                return Instance;
            }

            var existing = FindFirstObjectByType<GameManager>();
            if (existing != null)
            {
                _instance = existing;
                return existing;
            }

            var gameObject = new GameObject("GameManager");
            return gameObject.AddComponent<GameManager>();
        }
        
        public void LoadData()
        {
            data = BinarySerializer.TryDeserialize(LinkKeeper.saveFile, out GameData loaded) && loaded != null
                ? loaded
                : new GameData();
            
            data.EnsureDefaults();
            data.dateLastPlayed = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
            SelectedLevel = Mathf.Max(1, data.currentLevel);
        }
        
        
        
        
        
        [ContextMenu("Save Progress")]
        public void SaveData()
        {
            if (data == null)
            {
                data = new GameData();
            }
            
            data.EnsureDefaults();
            data.dateLastPlayed = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
            BinarySerializer.Serialize(LinkKeeper.saveFile, data);
        }

        [ContextMenu("Reset Progress")]
        public void ResetData()
        {
            try
            {
                if (File.Exists(LinkKeeper.saveFile))
                {
                    File.Delete(LinkKeeper.saveFile);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to delete save: {e}");
            }

            data = new GameData();
            data.EnsureDefaults();
            SelectedLevel = 1;
            SaveData();
        }
        
        public void RecordCompletion(int levelIndex, int crossings, int stars, int lastLevelIndex)
        {
            if (data == null)
            {
                data = new GameData();
            }

            data.RecordResult(levelIndex, crossings, stars);
            if (levelIndex >= data.currentLevel)
            {
                data.currentLevel = Mathf.Min(levelIndex + 1, Mathf.Max(1, lastLevelIndex));
            }

            SelectedLevel = data.currentLevel;
            SaveData();
        }
    }
}