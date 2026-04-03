using System.ComponentModel;
using System.Text.Json.Serialization;

namespace ChatServer.Models
{
    public class User
    {
        private string _username;
        private string _uid;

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

        public User()
        {
            Username = "";
            Uid = default;
        }

        public User(string username, string uid)
        {
            Username = username;
            Uid = uid;
        }
    }
}