using UnityEngine;
using UnityEngine.UI;

namespace CoreBrawl
{
    public sealed class ModeSelectionScreen : MonoBehaviour
    {
        public const string NoNetworkMessage = "네트워크가 준비되지 않았습니다. Bootstrap 씬에서 실행하세요";
        const string LanIdleMessage = "같은 로컬 네트워크에서 함께 플레이하세요";

        public Text status;
        public GameObject lanPage;
        public Text lanStatus;
        public Sprite joinDialogButtonSprite;
        LanJoinDialog joinDialog;
        // A disconnect returns to the LAN page, so its reason must be shown there, not only on the mode page.
        string lanNotice;
        public bool IsJoinDialogOpen => joinDialog != null && joinDialog.gameObject.activeSelf;
        public bool IsLanVisible => lanPage != null && lanPage.activeSelf;

        void OnEnable()
        {
            var connection = ConnectionManager.Instance;
            if (connection == null) return;
            connection.StateChanged += OnConnectionChanged;
            string notice = connection.TakeNotice();
            if (notice != null) status.text = lanNotice = notice;
        }

        void OnDisable()
        {
            if (ConnectionManager.Instance != null) ConnectionManager.Instance.StateChanged -= OnConnectionChanged;
        }

        void OnConnectionChanged(ConnectionState state, string reason)
        {
            string text = reason ?? Describe(state);
            if (state == ConnectionState.Connected) CloseJoinDialog();
            lanStatus.text = state == ConnectionState.Hosting && reason != null ? DescribeHost() : text;
            if (IsJoinDialogOpen) joinDialog.ShowMessage(text);
        }

        static string Describe(ConnectionState state)
        {
            switch (state)
            {
                case ConnectionState.StartingHost: return "방을 만드는 중입니다";
                case ConnectionState.Hosting: return DescribeHost();
                case ConnectionState.Connecting: return "접속 중입니다 · 최대 10초 걸립니다";
                case ConnectionState.Connected: return "방에 접속했습니다 · 게임을 불러오는 중입니다";
                case ConnectionState.ShuttingDown: return "연결을 정리하는 중입니다";
                default: return LanIdleMessage;
            }
        }

        static string DescribeHost()
        {
            var addresses = ConnectionManager.Instance.LocalAddresses;
            string addressText = addresses.Count > 0
                ? "호스트 IP  " + string.Join(" / ", addresses)
                : "이 PC의 IPv4 주소를 확인하세요";
            return "방 생성 완료\n" + addressText + "\n캐릭터 선택 로비로 이동합니다";
        }

        public void SelectTraining()
        {
            if (ConnectionManager.Instance != null && ConnectionManager.Instance.State != ConnectionState.Offline)
            { status.text = "LAN 방에서 나온 뒤 트레이닝을 시작하세요"; return; }
            TrainingRoom.Open(this);
        }
        public void SelectMultiplayer()
        {
            if (lanPage == null) return;
            foreach (Transform child in transform) child.gameObject.SetActive(child.gameObject == lanPage);
            // The poster scene keeps the label off; it sits on blank paper left of JOIN GAME.
            lanStatus.gameObject.SetActive(true);
            lanStatus.text = lanNotice ?? LanIdleMessage;
            lanNotice = null;
        }
        public void ReturnToModes()
        {
            CloseJoinDialog();
            if (ConnectionManager.Instance != null) ConnectionManager.Instance.Leave();
            foreach (Transform child in transform) child.gameObject.SetActive(child.gameObject != lanPage);
        }
        public void CreateRoom()
        {
            if (ConnectionManager.Instance != null) ConnectionManager.Instance.CreateRoom();
            else lanStatus.text = NoNetworkMessage;
        }
        public void JoinRoom()
        {
            if (IsJoinDialogOpen) return;
            if (joinDialog == null)
            {
                joinDialog = LanJoinDialog.Create(lanPage.transform, status.font);
            }
            joinDialog.Open();
        }
        public void CloseJoinDialog() { if (joinDialog != null) joinDialog.Close(); }
    }
}
