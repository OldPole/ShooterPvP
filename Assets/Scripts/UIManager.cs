using TMPro;
using UnityEngine;

public class UIManager : MonoBehaviour
{
	public static UIManager Instance;

	public HealthBar healthBar;

	public TextMeshProUGUI armory;

	private void Awake()
	{
		Instance = this;
	}

	public void SetHealthMax(int MaxValue)
	{
		healthBar.SetMaxHealth(MaxValue);
	}

	public void SetHealth(int currentValue)
	{
		healthBar.SetHealth(currentValue);
	}

	public void SetArmorMax(int MaxValue)
	{
		healthBar.SetMaxArmor(MaxValue);
	}

	public void SetArmor(int currentValue)
	{
		healthBar.SetArmor(currentValue);
	}
}
