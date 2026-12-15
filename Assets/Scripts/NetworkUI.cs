using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class NetworkUI : MonoBehaviour
{
	[Header("Panels")]
	[SerializeField]
	private GameObject menuPanel;

	[SerializeField]
	private GameObject lobbyPanel;

	[SerializeField]
	private GameObject JoinPanel;

	[Header("Menu Buttons")]
	[SerializeField]
	private Button hostButton;

	[SerializeField]
	private Button joinButton;

	[Header("Join Panel")]
	[SerializeField]
	private TMP_InputField joinCodeInput;

	[SerializeField]
	private Button confirmJoinButton;

	[SerializeField]
	private Button backButton;

	[Header("Lobby Info")]
	[SerializeField]
	private TMP_Text joinCodeDisplay;

	[SerializeField]
	private TMP_Text statusText;

	[SerializeField]
	private Button disconnectButton;

	[Header("AfterGameCanvas")]
	[SerializeField]
	private Button disconnectWin;

	[SerializeField]
	private Button disconnectLose;

	[SerializeField]
	private GameObject winCanvas;

	[SerializeField]
	private GameObject loseCanvas;

	[Header("Tutorial")]
	[SerializeField]
	private Button BackButtonTutorial;

	[SerializeField]
	private Button Tutorial;

	[SerializeField]
	private GameObject tutorialCanvas;

	[Header("Game Settings")]
	[SerializeField]
	private int requiredPlayers = 2;

	public static NetworkUI Instance { get; private set; }

	private void Awake()
	{
		Instance = this;
	}

	private void Start()
	{
		hostButton.onClick.AddListener(OnHostClicked);
		joinButton.onClick.AddListener(OnJoinClicked);
		confirmJoinButton.onClick.AddListener(OnConfirmJoin);
		backButton.onClick.AddListener(OnBack);
		disconnectButton.onClick.AddListener(OnDisconnect);
		disconnectWin.onClick.AddListener(OnDisconnect);
		disconnectLose.onClick.AddListener(OnDisconnect);
		BackButtonTutorial.onClick.AddListener(OnBack);
		Tutorial.onClick.AddListener(ShowTutorial);
		NetworkManager.Singleton.OnTransportFailure += OnTransportFailure;
		NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
		NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
		ShowMenu();
	}

	private void OnDestroy()
	{
		if (NetworkManager.Singleton != null)
		{
			NetworkManager.Singleton.OnTransportFailure -= OnTransportFailure;
			NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
			NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
		}
	}

	private void OnTransportFailure()
	{
		Debug.LogWarning("Transport failure — returning to menu.");
		SetStatus("Connection failed. Check your network and try again.");
		ShowMenu();
	}

	private void OnClientConnected(ulong clientId)
	{
		if (NetworkManager.Singleton.IsHost)
		{
			int count = NetworkManager.Singleton.ConnectedClients.Count;
			if (count >= requiredPlayers)
			{
				SetStatus("All players connected!");
				StartGame();
			}
			else
			{
				SetStatus($"Players: {count} / {requiredPlayers} — waiting...");
			}
		}
		else
		{
			SetStatus("Connected! Waiting for host to start...");
		}
	}

	private void OnClientDisconnected(ulong clientId)
	{
		if (NetworkManager.Singleton.IsHost)
		{
			int count = NetworkManager.Singleton.ConnectedClients.Count;
			SetStatus($"Players: {count} / {requiredPlayers} — waiting...");
		}
		else
		{
			SetStatus("Disconnected from host.");
			ShowMenu();
		}
	}

	public void StartGame()
	{
		lobbyPanel.SetActive(value: false);
		menuPanel.SetActive(value: false);
		JoinPanel.SetActive(value: false);
		tutorialCanvas.SetActive(value: false);
		if (NetworkManager.Singleton.IsHost)
		{
			GameStarter.Instance.GameStartClientRpc();
		}
	}

	private async void OnHostClicked()
	{
		SetButtonsInteractable(interactable: false);
		SetStatus("Creating lobby...");
		Tutorial.interactable = false;
		string text = await RelayManager.Instance.StartHostWithRelay(requiredPlayers);
		if (text != null)
		{
			ShowLobby();
			joinCodeDisplay.text = "Join Code:\n" + text;
			SetStatus($"Players: 1 / {requiredPlayers} — waiting...");
		}
		else
		{
			SetStatus("Failed to create lobby. Check your connection.");
			Tutorial.interactable = true;
			SetButtonsInteractable(interactable: true);
		}
	}

	private void OnJoinClicked()
	{
		menuPanel.SetActive(value: false);
		JoinPanel.SetActive(value: true);
		joinCodeInput.text = "";
		joinCodeInput.gameObject.SetActive(value: true);
		confirmJoinButton.gameObject.SetActive(value: true);
		backButton.gameObject.SetActive(value: true);
		SetStatus("Enter the join code from your host.");
	}

	private async void OnConfirmJoin()
	{
		string text = joinCodeInput.text.Trim().ToUpper();
		if (!string.IsNullOrEmpty(text))
		{
			SetButtonsInteractable(interactable: false);
			SetStatus("Joining...");
			if (await RelayManager.Instance.StartClientWithRelay(text))
			{
				ShowLobby();
				joinCodeDisplay.text = "";
				SetStatus("Connected! Waiting for host to start...");
			}
			else
			{
				SetStatus("Failed to join. Check the code and try again.");
				SetButtonsInteractable(interactable: true);
			}
		}
	}

	private void OnBack()
	{
		ShowMenu();
	}

	public void OnDisconnect()
	{
		if (MainGameManager.Instance != null && NetworkManager.Singleton.IsServer)
		{
			MainGameManager.Instance.ResetGame();
		}
		RelayManager.Instance.Disconnect();
		ShowMenu();
		SetStatus("");
	}

	private void ShowTutorial()
	{
		tutorialCanvas.SetActive(true);
		menuPanel.SetActive(value: false);
		lobbyPanel.SetActive(value: false);
		JoinPanel.SetActive(value: false);
		hostButton.gameObject.SetActive(value: false);
		joinButton.gameObject.SetActive(value: false);
		joinCodeInput.gameObject.SetActive(value: false);
		confirmJoinButton.gameObject.SetActive(value: false);
		backButton.gameObject.SetActive(value: false);
		winCanvas.SetActive(value: false);
		loseCanvas.SetActive(value: false);
	}

	private void ShowMenu()
	{
		tutorialCanvas.SetActive(false);
		Tutorial.interactable = true;
		menuPanel.SetActive(value: true);
		lobbyPanel.SetActive(value: false);
		JoinPanel.SetActive(value: false);
		hostButton.gameObject.SetActive(value: true);
		joinButton.gameObject.SetActive(value: true);
		joinCodeInput.gameObject.SetActive(value: false);
		confirmJoinButton.gameObject.SetActive(value: false);
		backButton.gameObject.SetActive(value: false);
		winCanvas.SetActive(value: false);
		loseCanvas.SetActive(value: false);
		SetButtonsInteractable(interactable: true);
	}

	private void ShowLobby()
	{
		menuPanel.SetActive(value: false);
		lobbyPanel.SetActive(value: true);
		JoinPanel.SetActive(value: false);
		joinCodeInput.gameObject.SetActive(value: false);
		confirmJoinButton.gameObject.SetActive(value: false);
		backButton.gameObject.SetActive(value: false);
	}

	private void SetButtonsInteractable(bool interactable)
	{
		hostButton.interactable = interactable;
		joinButton.interactable = interactable;
		confirmJoinButton.interactable = interactable;
	}

	private void SetStatus(string msg)
	{
		statusText.text = msg;
	}
}
