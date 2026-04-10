using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace GroupMessenger02.MVVM.Models
{
    public class User : INotifyPropertyChanged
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
                OnPropertyChanged();
            }
        }

        [JsonPropertyName("uid")]
        public string Uid
        {
            get => _uid;
            set
            {
                _uid = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// Хеш пароля (не передаётся по сети при обычных операциях)
        /// </summary>
        [JsonPropertyName("passwordHash")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string PasswordHash
        {
            get => _passwordHash;
            set
            {
                _passwordHash = value;
                OnPropertyChanged();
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
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// Статус пользователя (например, "в сети", "был недавно")
        /// </summary>
        [JsonPropertyName("status")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Status
        {
            get => _status;
            set
            {
                _status = value;
                OnPropertyChanged();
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
                OnPropertyChanged();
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
            Uid = uid;
            PasswordHash = passwordHash;
        }

        public string onString()
        {
            return Username;
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}