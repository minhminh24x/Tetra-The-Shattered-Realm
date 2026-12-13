using System;
using System.Threading.Tasks;
using MongoDB.Driver;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class AuthManager : MonoBehaviour
{
    [Header("Login UI")]
    public TMP_InputField usernameInput;
    public TMP_InputField passwordInput;
    public Button         loginButton;
    public Button         goRegisterButton;
    public TextMeshProUGUI messageText;

    [Header("Register UI (nếu dùng chung scene)")]
    public GameObject     loginPanel;
    public GameObject     registerPanel;
    public TMP_InputField regUsernameInput;
    public TMP_InputField regPasswordInput;
    public TMP_InputField regEmailInput;
    public Button         registerButton;
    public Button         backToLoginButton;

    [Header("Optional Offline / Guest Mode")]
    [Tooltip("Nút chơi offline không cần MongoDB (có thể để trống nếu không dùng)")]
    public Button         guestPlayButton;
    public string         nextSceneName = "menuGame";

    void Start()
    {
        if (passwordInput != null)
        {
            passwordInput.contentType = TMP_InputField.ContentType.Password;
            passwordInput.ForceLabelUpdate();
        }
        if (regPasswordInput != null)
        {
            regPasswordInput.contentType = TMP_InputField.ContentType.Password;
            regPasswordInput.ForceLabelUpdate();
        }

        if (loginButton != null) loginButton.onClick.AddListener(OnLogin);
        if (goRegisterButton != null)
            goRegisterButton.onClick.AddListener(() =>
            {
                if (loginPanel != null) loginPanel.SetActive(false);
                if (registerPanel != null) registerPanel.SetActive(true);
                ShowMsg("", Color.white);
            });

        if (registerButton != null) registerButton.onClick.AddListener(OnRegister);
        if (backToLoginButton != null)
            backToLoginButton.onClick.AddListener(() =>
            {
                if (registerPanel != null) registerPanel.SetActive(false);
                if (loginPanel != null) loginPanel.SetActive(true);
                ShowMsg("", Color.white);
            });

        if (guestPlayButton != null)
            guestPlayButton.onClick.AddListener(OnGuestPlay);

        if (loginPanel != null) loginPanel.SetActive(true);
        if (registerPanel != null) registerPanel.SetActive(false);
    }

    // ==================== ĐĂNG NHẬP ====================
    async void OnLogin()
    {
        string u = usernameInput != null ? usernameInput.text.Trim() : "";
        string p = passwordInput != null ? passwordInput.text : "";

        if (string.IsNullOrEmpty(u) || string.IsNullOrEmpty(p))
        {
            ShowMsg("Vui lòng nhập đầy đủ tài khoản và mật khẩu!", Color.red);
            return;
        }

        var db = MongoDbManager.Instance;
        if (db == null || !db.IsConnected)
        {
            ShowMsg("Không thể kết nối máy chủ Cloud Save (MongoDB). Kiểm tra kết nối mạng hoặc cấu hình MongoDbManager.", Color.red);
            return;
        }

        if (loginButton != null) loginButton.interactable = false;
        ShowMsg("Đang xác thực tài khoản...", Color.white);

        try
        {
            var filter = Builders<UserDocument>.Filter.Eq(x => x.Username, u);
            var user = await db.Users.Find(filter).FirstOrDefaultAsync();

            if (user == null || !PasswordHasher.VerifyPassword(p, user.Password, out bool needsUpgrade))
            {
                ShowMsg("Sai tài khoản hoặc mật khẩu!", Color.red);
                if (loginButton != null) loginButton.interactable = true;
                return;
            }

            // Nâng cấp mật khẩu plain-text cũ lên PBKDF2-SHA256 và cập nhật LastLoginAt
            var updateDef = Builders<UserDocument>.Update.Set(x => x.LastLoginAt, DateTime.UtcNow);
            if (needsUpgrade)
            {
                string hashed = PasswordHasher.HashPassword(p);
                updateDef = updateDef.Set(x => x.Password, hashed);
            }
            await db.Users.UpdateOneAsync(Builders<UserDocument>.Filter.Eq(x => x.Id, user.Id), updateDef);

            // Login thành công → lưu session
            GameSession.SetLogin(user.Id, user.Username);

            // Load progress
            ShowMsg("Đang đồng bộ tiến trình từ Cloud...", Color.yellow);
            var progressFilter = Builders<ProgressDocument>.Filter.Eq(x => x.UserId, user.Id);
            var progress = await db.Progress.Find(progressFilter).FirstOrDefaultAsync();

            if (progress != null)
            {
                GameSession.LoadFromDocument(progress);
            }
            else
            {
                var defaultProgress = new ProgressDocument { UserId = user.Id };
                await db.Progress.InsertOneAsync(defaultProgress);
                GameSession.LoadFromDocument(defaultProgress);
            }

            ShowMsg("Đăng nhập thành công!", Color.green);
            await Task.Delay(400);

            SceneManager.LoadScene(nextSceneName);
            return;
        }
        catch (Exception e)
        {
            ShowMsg("Lỗi kết nối: " + e.Message, Color.red);
            Debug.LogError("[AuthManager] Login error: " + e);
        }

        if (loginButton != null) loginButton.interactable = true;
    }

    // ==================== ĐĂNG KÝ ====================
    async void OnRegister()
    {
        string u = regUsernameInput != null ? regUsernameInput.text.Trim() : "";
        string p = regPasswordInput != null ? regPasswordInput.text : "";
        string email = regEmailInput != null ? regEmailInput.text.Trim() : "";

        if (string.IsNullOrEmpty(u) || string.IsNullOrEmpty(p))
        {
            ShowMsg("Vui lòng nhập đầy đủ Username và Password!", Color.red);
            return;
        }

        if (u.Length < 3 || u.Length > 24)
        {
            ShowMsg("Username phải từ 3 đến 24 ký tự!", Color.red);
            return;
        }

        if (p.Length < 6)
        {
            ShowMsg("Mật khẩu phải có ít nhất 6 ký tự!", Color.red);
            return;
        }

        var db = MongoDbManager.Instance;
        if (db == null || !db.IsConnected)
        {
            ShowMsg("Không thể kết nối máy chủ MongoDB để đăng ký!", Color.red);
            return;
        }

        if (registerButton != null) registerButton.interactable = false;
        ShowMsg("Đang tạo tài khoản...", Color.white);

        try
        {
            var existing = await db.Users
                .Find(x => x.Username == u)
                .FirstOrDefaultAsync();

            if (existing != null)
            {
                ShowMsg("Username đã tồn tại, hãy chọn tên khác!", Color.red);
                if (registerButton != null) registerButton.interactable = true;
                return;
            }

            var newUser = new UserDocument
            {
                Username  = u,
                Password  = PasswordHasher.HashPassword(p),
                Email     = email,
                CreatedAt = DateTime.UtcNow
            };
            await db.Users.InsertOneAsync(newUser);

            var defaultProgress = new ProgressDocument
            {
                UserId = newUser.Id
            };
            await db.Progress.InsertOneAsync(defaultProgress);

            ShowMsg("Đăng ký thành công! Chuyển về đăng nhập...", Color.green);
            await Task.Delay(800);

            if (usernameInput != null) usernameInput.text = u;
            if (passwordInput != null) passwordInput.text = "";
            if (registerPanel != null) registerPanel.SetActive(false);
            if (loginPanel != null) loginPanel.SetActive(true);
        }
        catch (Exception ex)
        {
            ShowMsg("Lỗi đăng ký: " + ex.Message, Color.red);
            Debug.LogError("[AuthManager] Register error: " + ex);
        }

        if (registerButton != null) registerButton.interactable = true;
    }

    public void OnGuestPlay()
    {
        GameSession.Logout();
        SceneManager.LoadScene(nextSceneName);
    }

    void ShowMsg(string msg, Color c)
    {
        if (messageText != null)
        {
            messageText.text = msg;
            messageText.color = c;
        }
    }
}
