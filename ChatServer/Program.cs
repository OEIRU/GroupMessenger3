using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using ChatServer.Models;
using ChatServer.Net.IO;

namespace ChatServer
{
    class Program
    {
        static Dictionary<string, User> _registeredUsers; // UID -> User (с хешем пароля)
        static List<Client> _users;
        static List<Chat> _chats;
        static public List<Chat> Chats
        {
            get => _chats;
        }
        static public int idchats = 20000000;
        static public int idmsgs = 0;
        static TcpListener _listener;
        
        // Константы для хеширования паролей
        private const int SaltSize = 16;
        private const int KeySize = 32;
        private const int Iterations = 10000;
        
        static void Main(string[] args)
        {
            _users = new List<Client>();
            _registeredUsers = new Dictionary<string, User>();
            _chats = new List<Chat>();
            _chats.Add(new Chat(Interlocked.Increment(ref idchats).ToString(), new List<Message>(), new List<User>(), "main"));
            Console.WriteLine("Setting up...");
            _listener = new TcpListener(IPAddress.Parse("127.0.0.1"), 7262);
            _listener.Start();
            Console.WriteLine("done! Server is listening on port 7262");

            while (true)
            {
                try
                {
                    Client client = new Client(_listener.AcceptTcpClient());
                    _users.Add(client);
                    BroadcastConnection(client);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error accepting client: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Хеширование пароля с использованием PBKDF2 и SHA256
        /// </summary>
        public static string HashPassword(string password)
        {
            using var rng = RandomNumberGenerator.Create();
            var salt = new byte[SaltSize];
            rng.GetBytes(salt);

            using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256);
            var hash = pbkdf2.GetBytes(KeySize);

            return $"{Iterations}:{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
        }

        /// <summary>
        /// Проверка пароля против сохранённого хеша
        /// </summary>
        public static bool VerifyPassword(string password, string storedHash)
        {
            var parts = storedHash.Split(':');
            if (parts.Length != 3)
                return false;

            var iterations = int.Parse(parts[0]);
            var salt = Convert.FromBase64String(parts[1]);
            var storedHashValue = Convert.FromBase64String(parts[2]);

            using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256);
            var hash = pbkdf2.GetBytes(KeySize);

            return CryptographicOperations.FixedTimeEquals(storedHashValue, hash);
        }

        /// <summary>
        /// Генерация уникального идентификатора пользователя (UID)
        /// </summary>
        public static string GenerateUid()
        {
            using var rng = RandomNumberGenerator.Create();
            var bytes = new byte[16];
            rng.GetBytes(bytes);
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }

        static void BroadcastConnection(Client usr)
        {
            foreach (var user in _users)
            {
                var broadcastPacket = new PacketBuilder();
                broadcastPacket.WriteOpCode(1);
                broadcastPacket.WriteMessage<User>(usr.user);
                user.ClientSocket.Client.Send(broadcastPacket.GetPacketBytes());
            }
        }

        public static void BroadcastMessage(Message message)
        {
            var targetChat = Chats.FirstOrDefault(x => x.Id == message.ChatId);
            if (targetChat != null)
            {
                targetChat.Messages ??= new List<Message>();
                targetChat.Messages.Add(message);
            }
            
            foreach (var user in _users)
            {
                var msgPacket = new PacketBuilder();
                msgPacket.WriteOpCode(5);
                msgPacket.WriteMessage<Message>(message);
                user.ClientSocket.Client.Send(msgPacket.GetPacketBytes());
            }
        }

        public static void BroadcastDisconnect(string uid)
        {
            var disconnUser = _users.Where(x => x.user.Uid == uid).FirstOrDefault();
            if (disconnUser != null)
            {
                _users.Remove(disconnUser);
                
                foreach (var user in _users)
                {
                    var broadcastPacket = new PacketBuilder();
                    broadcastPacket.WriteOpCode(10);
                    broadcastPacket.WriteMessage(disconnUser.user);
                    user.ClientSocket.Client.Send(broadcastPacket.GetPacketBytes());
                }
                
                // Обновляем статус пользователя в списке зарегистрированных
                if (_registeredUsers.ContainsKey(uid))
                {
                    _registeredUsers[uid].IsOnline = false;
                }
                
                BroadcastMessage(new Message(Interlocked.Increment(ref Program.idmsgs).ToString(), 
                    $"{disconnUser.user.Username} disconnected", 
                    new User("System", "system"), 
                    DateTime.Now, 
                    _chats[0].Id));
            }
        }
        
        /// <summary>
        /// Регистрация нового пользователя
        /// </summary>
        public static bool RegisterUser(string username, string passwordHash, out User newUser)
        {
            newUser = null;
            
            // Проверяем, нет ли уже пользователя с таким именем
            if (_registeredUsers.Values.Any(u => u.Username == username))
            {
                return false;
            }
            
            var uid = GenerateUid();
            newUser = new User(username, uid, passwordHash);
            newUser.IsOnline = true;
            _registeredUsers.Add(uid, newUser);
            
            return true;
        }
        
        /// <summary>
        /// Аутентификация пользователя по имени и паролю
        /// </summary>
        public static bool AuthenticateUser(string username, string password, out User authenticatedUser)
        {
            authenticatedUser = null;
            
            var user = _registeredUsers.Values.FirstOrDefault(u => u.Username == username);
            if (user == null)
            {
                return false;
            }
            
            if (!VerifyPassword(password, user.PasswordHash))
            {
                return false;
            }
            
            authenticatedUser = user;
            user.IsOnline = true;
            
            return true;
        }
    }
}
