using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
	public Slider slider;

	public Gradient gradient;

	public Image fill;

	public TextMeshProUGUI armory;

	public void SetMaxHealth(int MaxValue)
	{
		slider.maxValue = MaxValue;
		slider.value = MaxValue;
		fill.color = gradient.Evaluate(1f);
	}

	public void SetHealth(int value)
	{
		slider.value = value;
		fill.color = gradient.Evaluate(slider.normalizedValue);
	}

	public void SetMaxArmor(int value)
	{
		armory.text = value.ToString();
	}

	public void SetArmor(int value)
	{
		armory.text = value.ToString();
	}
}
