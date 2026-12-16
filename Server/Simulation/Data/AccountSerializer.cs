using Newtonsoft.Json;

namespace SessionScape.Server.Simulation
{
    public static class AccountSerializer
    {
        public static byte[] Serialize(PlayerAccount account)
        {
            account.NormalizeProgress();
            return System.Text.Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(account));
        }

        public static PlayerAccount Deserialize(byte[] data)
        {
            var account = JsonConvert.DeserializeObject<PlayerAccount>(System.Text.Encoding.UTF8.GetString(data))
                ?? throw new InvalidDataException("Account save is empty or invalid.");
            account.NormalizeProgress();
            return account;
        }
    }
}