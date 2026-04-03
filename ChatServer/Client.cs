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
            user.Uid = Guid.NewGuid().ToString();
            _packetReader = new PacketReader(ClientSocket.GetStream());
            _packetBuilder = new PacketBuilder();
            var opcode = _packetReader.ReadOpCode();
            user.Username = _packetReader.ReadMessage<User>().Username;
            _packetBuilder.WriteOpCode(8);
            _packetBuilder.WriteMessage<User>(user);
            _packetBuilder.WriteMessage<Chat>(Program.Chats[0]);
            ClientSocket.Client.Send(_packetBuilder.GetPacketBytes());
            Console.WriteLine($"[{DateTime.Now}]: Client has connected with the username: {user.Username}");

            Task.Run(() => Process());
        }

        void Process()
        {
            while (0 == 0)
            {
                try
                {
                    var opcode = _packetReader.ReadOpCode();
                    switch (opcode)
                    {
                        case 5:
                            var msg = _packetReader.ReadMessage<Message>();
                            Console.WriteLine($"[{DateTime.Now}] {{{msg.ChatId}}} {user.Username}: {msg.Content}");
                            Program.BroadcastMessage(new Message(Interlocked.Increment(ref Program.idmsgs).ToString(), msg.Content, msg.Sender, DateTime.Now, msg.ChatId));
                            break;
                        default:
                            break;
                    }
                }
                catch (Exception)
                {
                    Console.WriteLine($"[{user.Uid.ToString()}]: {user.Username} disconnected.");
                    Program.BroadcastDisconnect(user.Uid.ToString());
                    ClientSocket.Close();
                    break;
                }
            }
        }
    }
}
