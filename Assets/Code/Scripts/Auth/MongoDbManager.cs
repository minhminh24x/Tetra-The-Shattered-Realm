using System;
using System.IO;
using UnityEngine;
using MongoDB.Driver;

[Serializable]
internal class LocalDbConfig
{
    public string connectionString;
    public string databaseName;
}

public class MongoDbManager : MonoBehaviour
{
    public static MongoDbManager Instance { get; private set; }

    [Header("MongoDB Atlas Connection")]
    [Tooltip("Dán connection string từ MongoDB Atlas vào đây (hoặc đặt trong StreamingAssets/db_config.json / biến môi trường TETRA_MONGODB_URI)")]
    public string connectionString = "mongodb+srv://<username>:<password>@<cluster>.mongodb.net/?retryWrites=true&w=majority";
    public string databaseName = "GameDB";

    [Header("Runtime Status")]
    [SerializeField] private bool isConnected = false;
    public bool IsConnected => isConnected && _database != null;
    public string LastError { get; private set; }

    private IMongoDatabase _database;

    public IMongoCollection<UserDocument> Users
        => _database?.GetCollection<UserDocument>("Users");

    public IMongoCollection<ProgressDocument> Progress
        => _database?.GetCollection<ProgressDocument>("PlayerProgress");

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        ResolveExternalConfig();
        Connect();
    }

    private void ResolveExternalConfig()
    {
        // 1. Ưu tiên biến môi trường (an toàn khi dev/CI)
        string envUri = Environment.GetEnvironmentVariable("TETRA_MONGODB_URI");
        string envDb = Environment.GetEnvironmentVariable("TETRA_MONGODB_DB");
        if (!string.IsNullOrWhiteSpace(envUri))
            connectionString = envUri.Trim();
        if (!string.IsNullOrWhiteSpace(envDb))
            databaseName = envDb.Trim();

        // 2. Hỗ trợ file local không commit: Assets/StreamingAssets/db_config.json
        string configPath = Path.Combine(Application.streamingAssetsPath, "db_config.json");
        if (File.Exists(configPath))
        {
            try
            {
                string json = File.ReadAllText(configPath);
                var cfg = JsonUtility.FromJson<LocalDbConfig>(json);
                if (cfg != null)
                {
                    if (!string.IsNullOrWhiteSpace(cfg.connectionString))
                        connectionString = cfg.connectionString.Trim();
                    if (!string.IsNullOrWhiteSpace(cfg.databaseName))
                        databaseName = cfg.databaseName.Trim();
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[MongoDbManager] Không đọc được StreamingAssets/db_config.json: " + e.Message);
            }
        }
    }

    public void Connect()
    {
        isConnected = false;
        LastError = null;

        if (string.IsNullOrWhiteSpace(connectionString) ||
            connectionString.Contains("<username>") ||
            connectionString.Contains("gamecluster.xxxxx"))
        {
            LastError = "Chưa cấu hình MongoDB Atlas connection string.";
            Debug.LogWarning("[MongoDbManager] " + LastError);
            return;
        }

        try
        {
            var settings = MongoClientSettings.FromConnectionString(connectionString);
            settings.ConnectTimeout = TimeSpan.FromSeconds(6);
            settings.ServerSelectionTimeout = TimeSpan.FromSeconds(6);

            // Bypass SSL certificate verification - Unity Mono TLS compatibility
            settings.SslSettings = new SslSettings
            {
                CheckCertificateRevocation = false,
                ServerCertificateValidationCallback = (sender, certificate, chain, errors) => true
            };
            settings.AllowInsecureTls = true;

            var client = new MongoClient(settings);
            _database = client.GetDatabase(databaseName);
            isConnected = true;
            Debug.Log("<color=green>[MongoDbManager] Khởi tạo kết nối MongoDB thành công!</color>");
        }
        catch (Exception e)
        {
            LastError = e.Message;
            _database = null;
            isConnected = false;
            Debug.LogError("[MongoDbManager] Kết nối MongoDB thất bại: " + e.Message);
        }
    }
}
