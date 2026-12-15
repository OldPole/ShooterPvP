using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.SceneManagement;

public class RelayManager : MonoBehaviour
{
	[Tooltip("Use loopback instead of Unity Relay when testing two players on this PC.")]
	[SerializeField] private bool localTest;

	private bool LocalTest => localTest || Array.Exists(Environment.GetCommandLineArgs(), arg => arg == "-localMatch");
	private Task<bool> initialization;

	private bool StartLocal(bool host)
	{
		var manager = NetworkManager.Singleton;
		if (manager == null || manager.IsListening) return false;
		var transport = manager.GetComponent<UnityTransport>();
		transport.SetConnectionData("127.0.0.1", 49471, "127.0.0.1");
		return host ? manager.StartHost() : manager.StartClient();
	}

	private bool _isHost;

	private string _lastJoinCode;

	private int _lastMaxPlayers = 2;

	private bool _isReconnecting;

	public static RelayManager Instance { get; private set; }

	public event Action<string> OnNewJoinCodeGenerated;

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			UnityEngine.Object.Destroy(base.gameObject);
			return;
		}
		Instance = this;
		UnityEngine.Object.DontDestroyOnLoad(base.gameObject);
	}

	private void Start()
	{
		if (!LocalTest) initialization = InitializeUnityServices();
	}

	private async Task<bool> EnsureReady()
	{
		if (initialization == null || (initialization.IsCompleted &&
			(UnityServices.State != ServicesInitializationState.Initialized || !AuthenticationService.Instance.IsSignedIn)))
			initialization = InitializeUnityServices();
		return await initialization;
	}

	private void OnEnable()
	{
		if (NetworkManager.Singleton != null)
		{
			NetworkManager.Singleton.OnTransportFailure += OnTransportFailure;
		}
	}

	private void OnDisable()
	{
		if (NetworkManager.Singleton != null)
		{
			NetworkManager.Singleton.OnTransportFailure -= OnTransportFailure;
		}
	}

	private void OnTransportFailure()
	{
		if (!_isReconnecting && !LocalTest)
		{
			Debug.LogWarning("[Relay] Transport failure — restarting session...");
			NetworkManager.Singleton.Shutdown();
			StartCoroutine(ReconnectAfterShutdown());
		}
	}

	private IEnumerator ReconnectAfterShutdown()
	{
		_isReconnecting = true;
		yield return new WaitUntil(() => !NetworkManager.Singleton.IsListening);
		yield return new WaitForSeconds(1.5f);
		NetworkManager.Singleton.OnTransportFailure -= OnTransportFailure;
		NetworkManager.Singleton.OnTransportFailure += OnTransportFailure;
		if (_isHost)
		{
			Debug.Log("[Relay] Recreating host allocation...");
			_ = StartHostWithRelay(_lastMaxPlayers);
		}
		else if (!string.IsNullOrEmpty(_lastJoinCode))
		{
			Debug.Log("[Relay] Attempting client reconnect...");
			_ = StartClientWithRelay(_lastJoinCode);
		}
		else
		{
			Debug.LogWarning("[Relay] No join code cached — cannot auto-reconnect client.");
		}
		_isReconnecting = false;
	}

	private async Task<bool> InitializeUnityServices()
	{
		try
		{
			await UnityServices.InitializeAsync();
			if (!AuthenticationService.Instance.IsSignedIn)
			{
				await AuthenticationService.Instance.SignInAnonymouslyAsync();
				Debug.Log("[Relay] Signed in.");
			}
			return true;
		}
		catch (Exception ex)
		{
			Debug.LogError("Init failed: " + ex.Message);
			return false;
		}
	}

	public async Task<string> StartHostWithRelay(int maxPlayers = 2)
	{
		try
		{
			_isHost = true;
			_lastMaxPlayers = maxPlayers;
			if (LocalTest) return StartLocal(true) ? "LOCAL" : null;
			if (!await EnsureReady()) return null;
			if (NetworkManager.Singleton.IsListening)
			{
				NetworkManager.Singleton.Shutdown();
			}
			Allocation allocation = await RelayService.Instance.CreateAllocationAsync(maxPlayers);
			string text = (_lastJoinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId));
			if (SetupTransport(allocation.ServerEndpoints, allocation.AllocationIdBytes, allocation.ConnectionData, allocation.ConnectionData, allocation.Key) == null)
			{
				return null;
			}
			if (!NetworkManager.Singleton.StartHost()) return null;
			Debug.Log("[Relay] Hosting!");
			OnNewJoinCodeGenerated?.Invoke(text);
			return text;
		}
		catch (Exception ex)
		{
			Debug.LogError("Host failed: " + ex.Message);
			return null;
		}
	}

	public async Task<bool> StartClientWithRelay(string joinCode)
	{
		try
		{
			_isHost = false;
			_lastJoinCode = joinCode;
			if (LocalTest) return joinCode == "LOCAL" && StartLocal(false);
			if (!await EnsureReady()) return false;
			if (NetworkManager.Singleton.IsListening)
			{
				NetworkManager.Singleton.Shutdown();
			}
			JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(joinCode);
			if (SetupTransport(joinAllocation.ServerEndpoints, joinAllocation.AllocationIdBytes, joinAllocation.ConnectionData, joinAllocation.HostConnectionData, joinAllocation.Key) == null)
			{
				return false;
			}
			if (!NetworkManager.Singleton.StartClient()) return false;
			Debug.Log("[Relay] Joined!");
			return true;
		}
		catch (Exception ex)
		{
			Debug.LogError("Join failed: " + ex.Message);
			return false;
		}
	}

	private UnityTransport SetupTransport(List<RelayServerEndpoint> endpoints, byte[] allocationIdBytes, byte[] connectionData, byte[] hostConnectionData, byte[] key)
	{
		RelayServerEndpoint relayServerEndpoint = endpoints.Find((RelayServerEndpoint e) => e.ConnectionType == "dtls") ?? endpoints.Find((RelayServerEndpoint e) => e.ConnectionType == "wss") ?? endpoints.Find((RelayServerEndpoint e) => e.ConnectionType == "udp");
		if (relayServerEndpoint == null)
		{
			Debug.LogError("[Relay] No valid endpoint found.");
			return null;
		}
		Debug.Log($"[Relay] Using: {relayServerEndpoint.ConnectionType} {relayServerEndpoint.Host}:{relayServerEndpoint.Port}");
		UnityTransport component = NetworkManager.Singleton.GetComponent<UnityTransport>();
		component.UseWebSockets = relayServerEndpoint.ConnectionType == "wss";
		component.SetRelayServerData(new RelayServerData(relayServerEndpoint.Host, (ushort)relayServerEndpoint.Port, allocationIdBytes, connectionData, hostConnectionData, key, relayServerEndpoint.Secure));
		return component;
	}

	public void Disconnect()
	{
		_lastJoinCode = null;
		_isHost = false;
		if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
		{
			NetworkManager.Singleton.Shutdown();
			StartCoroutine(ReloadSceneAfterShutdown());
		}
	}

	private IEnumerator ReloadSceneAfterShutdown()
	{
		yield return new WaitUntil(() => !NetworkManager.Singleton.IsListening);
		yield return new WaitForSeconds(0.2f);
		SceneManager.LoadScene(SceneManager.GetActiveScene().name);
	}
}
