using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using GroupMessenger02.MVVM.Models;
using GroupMessenger02.MVVM.View;
using GroupMessenger02.MVVM.View.Auth;
using GroupMessenger02.Net;
using GroupMessenger02.Security;

namespace GroupMessenger02.MVVM.ViewModels
{
    public class MessengerViewModel : INotifyPropertyChanged
    {
        private readonly Server _server;
        private User _currentUser;
        private Chat _currentChat;
        private Message _newMessage;
        private ObservableCollection<User> _users;
        private ObservableCollection<Chat> _chats;
        private ObservableCollection<Message> _messages;
        private bool _isConnecting;
        private bool _isAuthenticating;
        private string _connectionError = "";
        private string _authError = "";
        private string _serverHost = "127.0.0.1";
        private string _serverPort = "7262";
        private string _userPassword = "";
        private byte[]? _encryptionKey;

        public ICommand ConnectCommand { get; }
        public ICommand SendMessageCommand { get; }
        public ICommand LoginCommand { get; }
        public ICommand RegisterCommand { get; }

        /// <summary>
        /// Вызывается в фоновном потоке всякий раз, когда приходит новое сообщение
        /// или загружается чат.
        /// Представление подписывается и вызывает CollectionView.ScrollTo 
        /// в основном потоке.        
        /// </summary>
        public event Action RequestScrollToBottom;

        public MessengerViewModel()
        {
            _server = new Server();

            _currentUser = new User();
            _currentUser.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(User.Username))
                {
                    ((Command)ConnectCommand).ChangeCanExecute();
                    ((Command)SendMessageCommand).ChangeCanExecute();
                }
            };

            _newMessage = new Message();
            _newMessage.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(Message.Content))
                    ((Command)SendMessageCommand).ChangeCanExecute();
            };

            _messages = new ObservableCollection<Message>();
            _currentChat = new Chat();
            _users = new ObservableCollection<User>();
            _chats = new ObservableCollection<Chat>();

            ConnectCommand = new Command(
                execute: async () => await ConnectAsync(),
                canExecute: () => !string.IsNullOrEmpty(CurrentUser.Username) && !IsConnecting);

            SendMessageCommand = new Command(
                execute: async () => await SendMessageAsync(),
                canExecute: () => !string.IsNullOrEmpty(NewMessage.Content));

            LoginCommand = new Command(
                execute: async () => await LoginAsync(),
                canExecute: () => !string.IsNullOrEmpty(CurrentUser.Username) && !IsAuthenticating);

            RegisterCommand = new Command(
                execute: async () => await RegisterAsync(),
                canExecute: () => !string.IsNullOrEmpty(CurrentUser.Username) && !IsAuthenticating);

            _server.ConnectedEvent += UserConnected;
            _server.MsgReceivedEvent += MessageReceived;
            _server.UserDisconnectedEvent += RemoveUser;
            _server.ConnectionSuccessful += LoadChat;
        }

        // ── Properties ──────────────────────────────────────────────────────────

        public User CurrentUser
        {
            get => _currentUser;
            set
            {
                _currentUser = value;
                OnPropertyChanged();
                ((Command)ConnectCommand).ChangeCanExecute();
            }
        }

        public Chat CurrentChat
        {
            get => _currentChat;
            set
            {
                _currentChat = value;
                OnPropertyChanged();
            }
        }

        public Message NewMessage
        {
            get => _newMessage;
            set
            {
                _newMessage = value;
                OnPropertyChanged();
                ((Command)SendMessageCommand).ChangeCanExecute();
            }
        }

        public ObservableCollection<Message> Messages
        {
            get => _messages;
            set
            {
                _messages = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<User> Users
        {
            get => _users;
            set
            {
                _users = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<Chat> Chats
        {
            get => _chats;
            set
            {
                _chats = value;
                OnPropertyChanged();
            }
        }

        public bool IsConnecting
        {
            get => _isConnecting;
            set
            {
                _isConnecting = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsNotConnecting));
                ((Command)ConnectCommand).ChangeCanExecute();
            }
        }

        /// <summary>Derived: !IsConnecting — used to toggle button / spinner visibility.</summary>
        public bool IsNotConnecting => !IsConnecting;

        public string ConnectionError
        {
            get => _connectionError;
            set
            {
                _connectionError = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasConnectionError));
            }
        }

        /// <summary>Derived: true when ConnectionError is non-empty.</summary>
        public bool HasConnectionError => !string.IsNullOrEmpty(ConnectionError);

        /// <summary>
        /// Пароль пользователя (не передаётся по сети в открытом виде)
        /// </summary>
        public string UserPassword
        {
            get => _userPassword;
            set
            {
                _userPassword = value;
                OnPropertyChanged();
                ((Command)LoginCommand).ChangeCanExecute();
                ((Command)RegisterCommand).ChangeCanExecute();
            }
        }

        /// <summary>
        /// Ошибка аутентификации
        /// </summary>
        public string AuthError
        {
            get => _authError;
            set
            {
                _authError = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasAuthError));
            }
        }

        /// <summary>
        /// Есть ли ошибка аутентификации
        /// </summary>
        public bool HasAuthError => !string.IsNullOrEmpty(AuthError);

        /// <summary>
        /// Идёт ли процесс аутентификации
        /// </summary>
        public bool IsAuthenticating
        {
            get => _isAuthenticating;
            set
            {
                _isAuthenticating = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsNotAuthenticating));
                ((Command)LoginCommand).ChangeCanExecute();
                ((Command)RegisterCommand).ChangeCanExecute();
            }
        }

        /// <summary>
        /// Обратное от IsAuthenticating
        /// </summary>
        public bool IsNotAuthenticating => !IsAuthenticating;

        public string ServerHost
        {
            get => _serverHost;
            set { _serverHost = value; OnPropertyChanged(); }
        }

        public string ServerPort
        {
            get => _serverPort;
            set { _serverPort = value; OnPropertyChanged(); }
        }

        // ── Commands ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Аутентификация пользователя (вход)
        /// </summary>
        private async Task LoginAsync()
        {
            if (string.IsNullOrEmpty(UserPassword))
            {
                AuthError = "Введите пароль";
                return;
            }

            try
            {
                IsAuthenticating = true;
                AuthError = "";

                // Генерируем UID и хеш пароля
                CurrentUser.Uid = CryptoHelper.GenerateUid();
                CurrentUser.PasswordHash = CryptoHelper.HashPassword(UserPassword);

                // Генерируем ключ шифрования из пароля
                _encryptionKey = CryptoHelper.DeriveKeyFromPassword(UserPassword, CurrentUser.Uid);

                // Очищаем пароль после использования
                UserPassword = "";

                // Подключаемся к серверу
                await ConnectAsync();
            }
            catch (Exception ex)
            {
                AuthError = $"Ошибка входа: {ex.Message}";
                IsAuthenticating = false;
            }
        }

        /// <summary>
        /// Регистрация нового пользователя
        /// </summary>
        private async Task RegisterAsync()
        {
            if (string.IsNullOrEmpty(UserPassword))
            {
                AuthError = "Введите пароль";
                return;
            }

            if (UserPassword.Length < 6)
            {
                AuthError = "Пароль должен содержать минимум 6 символов";
                return;
            }

            try
            {
                IsAuthenticating = true;
                AuthError = "";

                // Генерируем UID и хеш пароля
                CurrentUser.Uid = CryptoHelper.GenerateUid();
                CurrentUser.PasswordHash = CryptoHelper.HashPassword(UserPassword);

                // Генерируем ключ шифрования из пароля
                _encryptionKey = CryptoHelper.DeriveKeyFromPassword(UserPassword, CurrentUser.Uid);

                // Очищаем пароль после использования
                UserPassword = "";

                // TODO: Отправить запрос на регистрацию на сервер
                // Пока просто подключаемся
                await ConnectAsync();
            }
            catch (Exception ex)
            {
                AuthError = $"Ошибка регистрации: {ex.Message}";
                IsAuthenticating = false;
            }
        }

        private async Task ConnectAsync()
        {
            if (!int.TryParse(ServerPort, out int port))
            {
                ConnectionError = "Invalid port number.";
                return;
            }

            try
            {
                IsConnecting = true;
                ConnectionError = "";
                // ConnectToServer is synchronous up to the TCP connect call;
                // success is confirmed via the ConnectionSuccessful event.
                await Task.Run(() => _server.ConnectToServer(CurrentUser, ServerHost, port));
            }
            catch (Exception ex)
            {
                ConnectionError = $"Cannot connect: {ex.Message}";
                IsConnecting = false;
                IsAuthenticating = false;
            }
        }

        private async Task SendMessageAsync()
        {
            try
            {
                // Шифруем сообщение перед отправкой если ключ доступен
                if (_encryptionKey != null && !string.IsNullOrEmpty(NewMessage.Content))
                {
                    try
                    {
                        var encryptedContent = CryptoHelper.EncryptMessage(NewMessage.Content, _encryptionKey);
                        NewMessage.EncryptedContent = encryptedContent;
                        NewMessage.IsEncrypted = true;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Encryption error: {ex.Message}");
                        // Если шифрование не удалось, отправляем как есть
                        NewMessage.IsEncrypted = false;
                    }
                }

                NewMessage.ChatId = CurrentChat.Id;
                NewMessage.Sender = CurrentUser;
                NewMessage.Timestamp = DateTime.UtcNow;
                _server.SendMessageToServer(NewMessage);
                NewMessage.Content = "";
                NewMessage.EncryptedContent = null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending message: {ex.Message}");
            }
        }

        // ── Server event handlers ─────────────────────────────────────────────

        private void LoadChat(User currUser, Chat main)
        {
            // Функция LoadChat вызывается в фоновом потоке ReadPackets.
            // Каждое установленное здесь свойство вызывает событие PropertyChanged, которое механизм привязки MAUI
            // немедленно пытается применить к элементам управления в реальном времени (IsVisible,
            // IsRunning, CanExecute, …). В Windows / WinUI 3 это недопустимо
            // из потока, не относящегося к пользовательскому интерфейсу,
            // и вызывает исключение TargetInvocationException, которое
            // завершает задачу ReadPackets и разрывает TCP-соединение.
            // Решение: отправить все тело задачи — изменения состояния И навигацию
            // — в основной поток за один раз.
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                IsConnecting = false;

                CurrentUser = currUser;
                NewMessage.Sender = CurrentUser;
                CurrentChat = main;

                // Stamp existing history: messages that belong to the current user
                if (main.Messages != null)
                {
                    foreach (var msg in main.Messages)
                        msg.IsOwnMessage = msg.Sender?.Uid == currUser.Uid;
                }

                Messages = new ObservableCollection<Message>(main.Messages ?? new List<Message>());
                Chats.Add(main);

                await Application.Current.MainPage.Navigation.PushAsync(new MessengerView(this));

                // Invoke AFTER PushAsync so MessengerView has already subscribed
                // its OnScrollToBottom handler in its constructor.
                RequestScrollToBottom?.Invoke();
            });
        }

        private void UserConnected()
        {
            var user = _server.packetReader.ReadMessage<User>();
            if (user != null)
                MainThread.BeginInvokeOnMainThread(() => Users.Add(user));
        }

        private void MessageReceived()
        {
            var msg = _server.packetReader.ReadMessage<Message>();
            if (msg == null) return;

            msg.IsOwnMessage = msg.Sender?.Uid == CurrentUser.Uid;

            MainThread.BeginInvokeOnMainThread(() =>
            {
                Messages.Add(msg);

                // Keep the chat model in sync
                var targetChat = _chats.FirstOrDefault(x => x.Id == msg.ChatId);
                targetChat?.Messages?.Add(msg);

                RequestScrollToBottom?.Invoke();
            });
        }

        private void RemoveUser(User user)
        {
            var userToRemove = Users.FirstOrDefault(x => x.Uid == user.Uid);
            if (userToRemove != null)
                MainThread.BeginInvokeOnMainThread(() => Users.Remove(userToRemove));
        }

        // ── INotifyPropertyChanged ────────────────────────────────────────────

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
