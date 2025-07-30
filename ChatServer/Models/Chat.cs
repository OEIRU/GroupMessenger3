using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace ChatServer.Models
{
    public class Chat
    {
        private string? _id;
        private List<Message>? _messages;
        private List<User> _users;
        private string _name;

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
            }
        }

        [JsonPropertyName("messages")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<Message> Messages
        {
            get => _messages;
            set
            {
                _messages = value;
            }
        }

        [JsonPropertyName("users")]
        public List<User> Users
        {
            get => _users;
            set
            {
                _users = value;
            }
        }

        [JsonPropertyName("name")]
        public string Name
        {
            get => _name;
            set
            {
                _name = value;
            }
        }
        // Constructor for creating chats (before being sent to server for validation)
        public Chat()
        {
        }

        // Constructor for existing chats (when user added)
        public Chat(string id, List<Message> messages, List<User> users, string name)
        {
            Id = id;
            Messages = messages;
            Users = users;
            Name = name;
        }
    }
}