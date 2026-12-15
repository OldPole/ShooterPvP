using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MiniMap : MonoBehaviour
{
	private class MinimapIcon
	{
		public Transform world;

		public Image dot;

		public bool isFlag;

		public bool isLocalPlayer;

		public float revealTimer;

		public CharacterMovement character;
	}

	[Header("Minimap UI")]
	[SerializeField]
	private RawImage minimapImage;

	[SerializeField]
	private float mapWorldSize = 50f;

	[SerializeField]
	private float mapUISize = 150f;

	[Header("Icon Colors")]
	[SerializeField]
	private Color selfColor = Color.green;

	[SerializeField]
	private Color enemyColor = Color.red;

	[SerializeField]
	private Color flagColor = Color.yellow;

	[SerializeField]
	private Color enemyWithFlags = Color.magenta;

	[Header("Icon Sizes")]
	[SerializeField]
	private float playerIconSize = 12f;

	[SerializeField]
	private float flagIconSize = 8f;

	private Transform localPlayer;

	private List<MinimapIcon> icons = new List<MinimapIcon>();

	public static MiniMap Instance { get; private set; }

	private void Awake()
	{
		if (Instance != null)
		{
			Object.Destroy(base.gameObject);
		}
		else
		{
			Instance = this;
		}
	}

	private void Update()
	{
		if (localPlayer == null)
		{
			return;
		}
		foreach (MinimapIcon icon in icons)
		{
			if (icon.world == null)
			{
				icon.dot.gameObject.SetActive(value: false);
				continue;
			}
			if (icon.isFlag)
			{
				icon.dot.gameObject.SetActive(value: true);
				PositionDot(icon.dot.rectTransform, icon.world.position);
				continue;
			}
			if (icon.isLocalPlayer)
			{
				icon.dot.gameObject.SetActive(value: true);
				PositionDot(icon.dot.rectTransform, icon.world.position);
				continue;
			}
			if (icon.revealTimer > 0f)
			{
				icon.revealTimer -= Time.deltaTime;
			}
			bool flag = ShouldShowEnemy(icon.character) || icon.revealTimer > 0f;
			icon.dot.gameObject.SetActive(flag);
			if (flag)
			{
				int num = ((MainGameManager.Instance != null) ? MainGameManager.Instance.GetPlayerFlags(icon.character.OwnerClientId) : 0);
				icon.dot.color = ((num >= 3) ? enemyWithFlags : enemyColor);
				PositionDot(icon.dot.rectTransform, icon.world.position);
			}
		}
	}

	private bool ShouldShowEnemy(CharacterMovement character)
	{
		if (character == null || MainGameManager.Instance == null)
		{
			return false;
		}
		if (MainGameManager.Instance.GetPlayerFlags(character.OwnerClientId) >= 3)
		{
			return MainGameManager.Instance.IsTimerRunning;
		}
		return false;
	}

	public void RegisterLocalPlayer(Transform t)
	{
		localPlayer = t;
		MinimapIcon item = CreateIcon(t, playerIconSize, selfColor, isFlag: false, isLocalPlayer: true, null);
		icons.Add(item);
	}

	public void RegisterEnemyPlayer(Transform t, CharacterMovement character)
	{
		MinimapIcon item = CreateIcon(t, playerIconSize, enemyColor, isFlag: false, isLocalPlayer: false, character);
		icons.Add(item);
	}

	public void RegisterFlag(Transform t)
	{
		MinimapIcon item = CreateIcon(t, flagIconSize, flagColor, isFlag: true, isLocalPlayer: false, null);
		icons.Add(item);
	}

	public void UnregisterFlag(Transform t)
	{
		MinimapIcon minimapIcon = icons.Find((MinimapIcon i) => i.world == t);
		if (minimapIcon != null)
		{
			if (minimapIcon.dot != null)
			{
				Object.Destroy(minimapIcon.dot.gameObject);
			}
			icons.Remove(minimapIcon);
		}
	}

	private MinimapIcon CreateIcon(Transform world, float size, Color color, bool isFlag, bool isLocalPlayer, CharacterMovement character)
	{
		GameObject obj = new GameObject("MinimapDot");
		obj.transform.SetParent(minimapImage.transform, worldPositionStays: false);
		Image image = obj.AddComponent<Image>();
		image.color = color;
		obj.GetComponent<RectTransform>().sizeDelta = new Vector2(size, size);
		return new MinimapIcon
		{
			world = world,
			dot = image,
			isFlag = isFlag,
			isLocalPlayer = isLocalPlayer,
			character = character
		};
	}

	private void PositionDot(RectTransform dot, Vector3 worldPos)
	{
		Vector3 vector = worldPos - localPlayer.position;
		float value = 0.5f + vector.x / mapWorldSize;
		float value2 = 0.5f + vector.z / mapWorldSize;
		value = Mathf.Clamp01(value);
		value2 = Mathf.Clamp01(value2);
		dot.anchoredPosition = new Vector2((value - 0.5f) * mapUISize, (value2 - 0.5f) * mapUISize);
	}

	public void RevealEnemyTemporarily(Transform t, float duration)
	{
		MinimapIcon minimapIcon = icons.Find((MinimapIcon i) => i.world == t);
		if (minimapIcon != null)
		{
			minimapIcon.revealTimer = duration;
		}
	}
}
