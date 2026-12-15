using System;
using System.Collections;
using TMPro;
using Unity.Netcode;
using UnityEngine;

public class MainGameManager : NetworkBehaviour
{
	[Header("UI")]
	[SerializeField]
	private GameObject winCanvas;

	[SerializeField]
	private GameObject loseCanvas;

	[SerializeField]
	private TextMeshProUGUI timerText;

	private NetworkVariable<int> player0Flags = new NetworkVariable<int>(0);

	private NetworkVariable<int> player1Flags = new NetworkVariable<int>(0);

	private NetworkVariable<float> timeLeft = new NetworkVariable<float>(60f);

	private NetworkVariable<bool> timerRunning = new NetworkVariable<bool>(value: false);

	private NetworkVariable<bool> gameOver = new NetworkVariable<bool>(value: false);

	public static MainGameManager Instance { get; private set; }

	public bool IsTimerRunning => timerRunning.Value;

	private void Awake()
	{
		if (Instance != null)
		{
			UnityEngine.Object.Destroy(base.gameObject);
		}
		else
		{
			Instance = this;
		}
	}

	public override void OnNetworkSpawn()
	{
		NetworkVariable<float> networkVariable = timeLeft;
		networkVariable.OnValueChanged = (NetworkVariable<float>.OnValueChangedDelegate)Delegate.Combine(networkVariable.OnValueChanged, (NetworkVariable<float>.OnValueChangedDelegate)((float prev, float curr) =>
		{
			if (timerText != null)
			{
				timerText.text = Mathf.CeilToInt(curr).ToString();
			}
		}));
	}

	public void AddFlag(ulong clientId)
	{
		if (base.IsServer && !gameOver.Value)
		{
			int playerIndex = GetPlayerIndex(clientId);
			if (playerIndex == 0)
			{
				player0Flags.Value++;
			}
			else
			{
				player1Flags.Value++;
			}
			int num = ((playerIndex == 0) ? player0Flags.Value : player1Flags.Value);
			Debug.Log($"Player {playerIndex} now has {num} flags");
			if (num >= 3 && !timerRunning.Value)
			{
				StartCountdown();
			}
		}
	}

	[ServerRpc(RequireOwnership = false)]
	public void OnPlayerDiedServerRpc(ulong clientId)
	{
		if (!gameOver.Value)
		{
			int playerIndex = GetPlayerIndex(clientId);
			if (playerIndex != 0)
			{
				_ = player1Flags.Value;
			}
			else
			{
				_ = player0Flags.Value;
			}
			int winnerIndex = ((playerIndex == 0) ? 1 : 0);
			EndGame(winnerIndex);
		}
	}

	private void StartCountdown()
	{
		timeLeft.Value = 60f;
		timerRunning.Value = true;
		StartCoroutine(CountdownCoroutine());
	}

	private IEnumerator CountdownCoroutine()
	{
		while (timeLeft.Value > 0f && !gameOver.Value)
		{
			yield return new WaitForSeconds(1f);
			timeLeft.Value--;
		}
		if (!gameOver.Value)
		{
			if (player0Flags.Value >= 3)
			{
				EndGame(0);
			}
			else if (player1Flags.Value >= 3)
			{
				EndGame(1);
			}
		}
	}

	private void EndGame(int winnerIndex)
	{
		if (base.IsServer && !gameOver.Value)
		{
			timerRunning.Value = false;
			gameOver.Value = true;
			ShowResultClientRpc(winnerIndex);
		}
	}

	[ClientRpc]
	private void ShowResultClientRpc(int winnerIndex)
	{
		bool flag = GetPlayerIndex(NetworkManager.Singleton.LocalClientId) == winnerIndex;
		winCanvas.SetActive(flag);
		loseCanvas.SetActive(!flag);
	}

	private int GetPlayerIndex(ulong clientId)
	{
		int num = 0;
		foreach (ulong connectedClientsId in NetworkManager.Singleton.ConnectedClientsIds)
		{
			if (connectedClientsId == clientId)
			{
				return num;
			}
			num++;
		}
		return 0;
	}

	public void ResetGame()
	{
		if (base.IsServer)
		{
			player0Flags.Value = 0;
			player1Flags.Value = 0;
			timeLeft.Value = 60f;
			timerRunning.Value = false;
			gameOver.Value = false;
			StopAllCoroutines();
		}
	}

	public int GetPlayerFlags(ulong clientId)
	{
		if (GetPlayerIndex(clientId) != 0)
		{
			return player1Flags.Value;
		}
		return player0Flags.Value;
	}
}
