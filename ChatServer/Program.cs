using System.Net;
using System.Net.Sockets;
using ChatServer.Models;
using ChatServer.Net.IO;

namespace ChatServer
{
    class Program
    {
        static List<Client> _users;
        static List<Chat> _chats;
        static public List<Chat> Chats
        {
            get => _chats;
        }
        static public int idchats = 20000000;
        static public int idmsgs = 0;
        static TcpListener _listener;
        static void Main(string[] args)
        {
            _users = new List<Client>();
            _chats = new List<Chat>();
            _chats.Add(new Chat(Interlocked.Increment(ref idchats).ToString(), new List<Message>(), new List<User>(), "main"));
            Console.WriteLine("Setting up...");
            _listener = new TcpListener(IPAddress.Parse("127.0.0.1"), 7262);
            _listener.Start();
            Console.WriteLine("done!");

            while (0 == 0)
            {
                Client client = new Client(_listener.AcceptTcpClient());
                PacketBuilder connPacket = new PacketBuilder();
                _users.Add(client);
                BroadcastConnection(client);
            }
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
            Chats.Where(x => x.Id == message.ChatId).First().Messages.Add(message);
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
            _users.Remove(disconnUser);
            foreach (var user in _users)
            {
                var broadcastPacket = new PacketBuilder();
                broadcastPacket.WriteOpCode(10);
                broadcastPacket.WriteMessage(uid);
                user.ClientSocket.Client.Send(broadcastPacket.GetPacketBytes());
            }
            BroadcastMessage(new Message(Interlocked.Increment(ref idmsgs).ToString(), "disconnected!", disconnUser.user, DateTime.Now, _chats[0].Id));
        }
    }
}
