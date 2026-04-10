using System.ComponentModel;
using System.Text.Json.Serialization;

namespace ChatServer.Models
{
    public class User
    {
        private string _username;
        private string _uid;
        private string _passwordHash;
        private string? _avatarUrl;
        private string? _status;
        private bool _isOnline;

        [JsonPropertyName("username")]
        public string Username
        {
            get => _username;
            set
            {
                _username = value;
            }
        }

        [JsonPropertyName("uid")]
        public string Uid
        {
            get => _uid;
            set
            {
                _uid = value;
            }
        }

        /// <summary>
        /// Хеш пароля пользователя (хранится на сервере)
        /// </summary>
        [JsonPropertyName("passwordHash")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string PasswordHash
        {
            get => _passwordHash;
            set
            {
                _passwordHash = value;
            }
        }

        /// <summary>
        /// URL аватарки пользователя
        /// </summary>
        [JsonPropertyName("avatarUrl")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? AvatarUrl
        {
            get => _avatarUrl;
            set
            {
                _avatarUrl = value;
            }
        }

        /// <summary>
        /// Статус пользователя
        /// </summary>
        [JsonPropertyName("status")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Status
        {
            get => _status;
            set
            {
                _status = value;
            }
        }

        /// <summary>
        /// Флаг онлайн/офлайн
        /// </summary>
        [JsonPropertyName("isOnline")]
        public bool IsOnline
        {
            get => _isOnline;
            set
            {
                _isOnline = value;
            }
        }

        public User()
        {
            Username = "";
            Uid = "";
            PasswordHash = "";
            IsOnline = false;
        }

        public User(string username, string uid = null, string passwordHash = null)
        {
            Username = username;
            Uid = uid ?? Guid.NewGuid().ToString();
            PasswordHash = passwordHash ?? "";
        }
    }
}