using SessionScape.Main.Protocol.Messages;

namespace SessionScape.Server.Simulation
{
    public static class SaveDataValidator
    {
        private const int MaxStatValue = 99;

        public static bool TryValidate(LoginRequest request, out string rejectReason)
        {
            if (string.IsNullOrWhiteSpace(request.PlayerName))
            {
                rejectReason = "Missing player name.";
                return false;
            }

            if (request.PlayerName.Length > 32)
            {
                rejectReason = "Player name is too long.";
                return false;
            }

            // The name becomes a file name, so only allow safe characters.
            if (!request.PlayerName.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-' or ' '))
            {
                rejectReason = "Player name may only contain letters, numbers, spaces, '_' and '-'.";
                return false;
            }

            if (string.IsNullOrEmpty(request.Password) || request.Password.Length > 128)
            {
                rejectReason = "Password must be 1-128 characters.";
                return false;
            }

            rejectReason = string.Empty;
            return true;
        }
    }
}
