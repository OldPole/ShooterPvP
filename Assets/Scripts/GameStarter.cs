using Unity.Netcode;

public class GameStarter : NetworkBehaviour
{
	public static GameStarter Instance { get; private set; }

	private void Awake()
	{
		Instance = this;
	}

	[ClientRpc]
	public void GameStartClientRpc()
	{
		if (!base.IsHost)
		{
			NetworkUI.Instance.StartGame();
		}
	}
}
