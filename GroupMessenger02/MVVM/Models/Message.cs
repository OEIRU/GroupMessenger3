using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace GroupMessenger02.MVVM.Models
{
    public class Message : INotifyPropertyChanged
    {
        private string? _id;
        private string _content;
        private string? _encryptedContent;
        private User _sender;
        private DateTime? _timestamp;
        private string _chatid;
        private bool _isOwnMessage;
        private MessageType _messageType;
        private bool _isEncrypted;

        [JsonPropertyName("id")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string Id
        {
            get
            {
                if (_id != null)
                {
                    return _id;
                }
                else
                {
                    return "";
                }
            }
            set
            {
                _id = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// Содержимое сообщения (в открытом виде для отображения)
        /// </summary>
        [JsonPropertyName("content")]
        public string Content
        {
            get => _content;
            set
            {
                _content = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// Зашифрованное содержимое (передаётся по сети)
        /// </summary>
        [JsonPropertyName("encryptedContent")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? EncryptedContent
        {
            get => _encryptedContent;
            set
            {
                _encryptedContent = value;
                OnPropertyChanged();
            }
        }

        [JsonPropertyName("sender")]
        public User Sender
        {
            get => _sender;
            set
            {
                _sender = value;
                OnPropertyChanged();
            }
        }

        [JsonPropertyName("timestamp")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public DateTime? Timestamp
        {
            get => _timestamp;
            set
            {
                _timestamp = value;
                OnPropertyChanged();
            }
        }

        [JsonPropertyName("chatid")]
        public string ChatId
        {
            get => _chatid;
            set
            {
                _chatid = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// Тип сообщения (текст, изображение, файл и т.д.)
        /// </summary>
        [JsonPropertyName("messageType")]
        public MessageType MessageType
        {
            get => _messageType;
            set
            {
                _messageType = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// Флаг: зашифровано ли сообщение
        /// </summary>
        [JsonPropertyName("isEncrypted")]
        public bool IsEncrypted
        {
            get => _isEncrypted;
            set
            {
                _isEncrypted = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// Флаг, активируемый только на стороне клиента: 
        /// true, если это сообщение было отправлено текущим подключенным пользователем.
        /// Не сериализуется — устанавливается MessengerViewModel после получения сообщения
        ///  от сервера.        
        /// /// </summary>
        [JsonIgnore]
        public bool IsOwnMessage
        {
            get => _isOwnMessage;
            set
            {
                _isOwnMessage = value;
                OnPropertyChanged();
            }
        }

        public Message()
        {
            Content = "";
            Sender = new User();
            MessageType = MessageType.Text;
            IsEncrypted = false;
        }

        // Constructor for received messages
        public Message(string id, string content, User sender, DateTime timestamp, string chatid)
        {
            Id = id;
            Content = content;
            Sender = sender;
            Timestamp = timestamp;
            ChatId = chatid;
            MessageType = MessageType.Text;
            IsEncrypted = false;
        }

        // Convert to string for PacketBuilder (for sending to server)
        public override string ToString()
        {
            // For sending to server: include sender and content
            // Format: "sender:content" (adjust based on your server's expected format)
            return $"{Sender}: {Content}";
        }

        // INotifyPropertyChanged for MVVM
        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    /// <summary>
    /// Типы сообщений в мессенджере
    /// </summary>
    public enum MessageType
    {
        Text = 0,
        Image = 1,
        File = 2,
        Voice = 3,
        Video = 4,
        Sticker = 5
    }
}
