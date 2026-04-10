using System.Net.Sockets;
using ChatServer.Models;
using ChatServer.Net.IO;

namespace ChatServer
{
    class Client
    {
        public User user { get; set; }
        public TcpClient ClientSocket { get; set; }

        PacketReader _packetReader;
        PacketBuilder _packetBuilder;

        public Client(TcpClient client)
        {
            user = new User();
            ClientSocket = client;
            _packetReader = new PacketReader(ClientSocket.GetStream());
            _packetBuilder = new PacketBuilder();
            
            var opcode = _packetReader.ReadOpCode();
            
            switch (opcode)
            {
                case 0: // Подключение с данными пользователя
                    var userData = _packetReader.ReadMessage<User>();
                    user.Username = userData.Username;
                    user.Uid = userData.Uid ?? Guid.NewGuid().ToString();
                    user.PasswordHash = userData.PasswordHash;
                    
                    Console.WriteLine($"[{DateTime.Now}]: Client connected with username: {user.Username}");
                    
                    // Отправляем подтверждение подключения с данными пользователя и чатом
                    _packetBuilder.WriteOpCode(8);
                    _packetBuilder.WriteMessage<User>(user);
                    _packetBuilder.WriteMessage<Chat>(Program.Chats[0]);
                    ClientSocket.Client.Send(_packetBuilder.GetPacketBytes());
                    break;
                    
                default:
                    Console.WriteLine($"[{DateTime.Now}]: Unknown opcode {opcode} on connect");
                    break;
            }

            Task.Run(() => Process());
        }

        void Process()
        {
            while (true)
            {
                try
                {
                    var opcode = _packetReader.ReadOpCode();
                    switch (opcode)
                    {
                        case 5: // Сообщение
                            var msg = _packetReader.ReadMessage<Message>();
                            Console.WriteLine($"[{DateTime.Now}] {{{msg.ChatId}}} {user.Username}: {msg.Content}");
                            
                            // Устанавливаем отправителя, если он не указан
                            if (msg.Sender == null || string.IsNullOrEmpty(msg.Sender.Uid))
                            {
                                msg.Sender = user;
                            }
                            
                            Program.BroadcastMessage(new Message(
                                Interlocked.Increment(ref Program.idmsgs).ToString(), 
                                msg.Content, 
                                msg.Sender, 
                                DateTime.Now, 
                                msg.ChatId));
                            break;
                            
                        default:
                            Console.WriteLine($"Unknown opcode: {opcode}");
                            break;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[{user.Uid}]: {user.Username} disconnected. Reason: {ex.Message}");
                    Program.BroadcastDisconnect(user.Uid);
                    ClientSocket.Close();
                    break;
                }
            }
        }
    }
}
