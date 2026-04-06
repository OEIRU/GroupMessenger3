using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using GroupMessenger02.MVVM.Models;
using GroupMessenger02.MVVM.View;
using GroupMessenger02.Net;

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
        private string _connectionError = "";
        private string _serverHost = "127.0.0.1";
        private string _serverPort = "7262";

        public ICommand ConnectCommand { get; }
        public ICommand SendMessageCommand { get; }

        /// <summary>
        /// Вызывается в фоновом потоке всякий раз, когда приходит новое сообщение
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
            }
        }

        private async Task SendMessageAsync()
        {
            try
            {
                NewMessage.ChatId = CurrentChat.Id;
                NewMessage.Sender = CurrentUser;
                _server.SendMessageToServer(NewMessage);
                NewMessage.Content = "";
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
