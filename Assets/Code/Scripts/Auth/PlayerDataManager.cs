using System;
using System.Threading.Tasks;
using MongoDB.Driver;
using UnityEngine;

public class PlayerDataManager : MonoBehaviour
{
    public static PlayerDataManager Instance { get; private set; }

    [Header("Auto Save")]
    public float autoSaveInterval = 60f;

    private float _timer;
    private bool _isSaving;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Update()
    {
        if (!GameSession.IsLoggedIn) return;

        GameSession.TotalPlayTime += Time.deltaTime;

        _timer += Time.deltaTime;
        if (_timer >= autoSaveInterval)
        {
            _timer = 0f;
            SaveProgress();
        }
    }

    // === GỌI TỪ BẤT KỲ ĐÂU ===
    public async void SaveProgress()
    {
        await SaveProgressAsync();
    }

    public async Task<bool> SaveProgressAsync()
    {
        if (!GameSession.IsLoggedIn) return false;
        if (_isSaving) return false;

        var db = MongoDbManager.Instance;
        if (db == null || !db.IsConnected) return false;

        _isSaving = true;
        try
        {
            var doc = GameSession.ToDocument();

            var filter = Builders<ProgressDocument>.Filter.Eq(p => p.UserId, GameSession.UserId);
            var existing = await db.Progress.Find(filter).FirstOrDefaultAsync();

            if (existing != null)
            {
                doc.Id = existing.Id;
                await db.Progress.ReplaceOneAsync(filter, doc);
            }
            else
            {
                await db.Progress.InsertOneAsync(doc);
            }

            Debug.Log("<color=green>[CloudSave] ✔ Đã lưu tiến trình lên MongoDB!</color>");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[CloudSave] Lưu thất bại: " + e.Message);
            return false;
        }
        finally
        {
            _isSaving = false;
        }
    }

    void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
            SaveProgress();
    }

    void OnApplicationQuit()
    {
        SaveProgress();
    }
}
