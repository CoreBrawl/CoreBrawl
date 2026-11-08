namespace CoreBrawl
{
    public static class ConnectionRules
    {
        // A match needs two players and holds four, in free-for-all or teams.
        public const int MinPlayers = 2, MaxPlayers = 4;
        public const string RoomFull = "ROOM_FULL";
        public const string MatchInProgress = "MATCH_IN_PROGRESS";
        public const string VersionMismatch = "VERSION_MISMATCH";

        // Returns a rejection code, or null when the connection may join.
        public static string Evaluate(string hostVersion, string clientVersion, int playerCount, bool matchInProgress)
        {
            if (hostVersion != clientVersion) return VersionMismatch;
            if (matchInProgress) return MatchInProgress;
            return playerCount >= MaxPlayers ? RoomFull : null;
        }

        public static string Describe(string disconnectReason, bool wasConnected)
        {
            switch (disconnectReason)
            {
                case RoomFull: return "방이 가득 찼습니다";
                case MatchInProgress: return "이미 게임이 진행 중입니다";
                case VersionMismatch: return "게임 버전이 달라 접속할 수 없습니다. 같은 빌드로 실행하세요";
            }
            return wasConnected
                ? "방장과 연결이 끊겼습니다"
                : "접속할 수 없습니다. 방장 IP, 같은 네트워크 여부, UDP 7777 허용을 확인하세요";
        }
    }
}
