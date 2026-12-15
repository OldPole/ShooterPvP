using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

public class Shooting : NetworkBehaviour
{
	private class Bullet
	{
		public Vector3 origin;

		public Vector3 direction;

		public float distanceTravelled;

		public LineRenderer line;

		public Vector3 lastHeadPos;
	}

	public float fireRate = 0.2f;

	private float nextFireTime;

	public ParticleSystem system;

	public Light ShootLight;

	public float flickerSpeed = 0.05f;

	public float minShootDuration = 0.1f;

	public int armory = 30;

	private Vector3 fwd;

	[SerializeField]
	private GameObject HitEffect;

	public bool isDead;

	[SerializeField]
	private LineRenderer lineRenderer;

	[SerializeField]
	private LayerMask playerMask;

	[Header("Bullet Tracer")]
	[SerializeField]
	private float bulletSpeed = 40f;

	[SerializeField]
	private float bulletLength = 1.5f;

	[SerializeField]
	private float bulletMaxRange = 30f;

	[SerializeField]
	private float headWidth = 0.05f;

	[SerializeField]
	private float tailWidth = 0.01f;

	[Header("Audio")]
	[SerializeField]
	private AudioClip shootSound;

	[SerializeField]
	private float shootVolume = 1f;

	private List<Bullet> activeBullets = new List<Bullet>();

	private void Start()
	{
		ShootLight.enabled = false;
		ParticleSystem.MainModule main = system.main;
		main.loop = true;
		UIManager.Instance.SetArmorMax(armory);
	}

	private void Update()
	{
		fwd = base.transform.TransformDirection(Vector3.forward);
		if (!isDead)
		{
			UpdateBullets();
		}
		if (base.IsOwner)
		{
			if (!isDead)
			{
				Shoot();
			}
			if (Input.GetMouseButtonUp(0))
			{
				CancelInvoke("StopShooting");
				Invoke("StopShooting", minShootDuration);
			}
			UIManager.Instance.SetArmor(armory);
			DrawAimingLine();
		}
	}

	private void Shoot()
	{
		if (armory <= 0)
		{
			return;
		}
		if (Input.GetMouseButtonDown(0))
		{
			CancelInvoke("StopShooting");
			system.Play();
			InvokeRepeating("FlickerLight", 0f, flickerSpeed);
		}
		if (!Input.GetMouseButton(0))
		{
			return;
		}
		if (!system.isPlaying)
		{
			system.Play();
		}
		if (!(Time.time >= nextFireTime))
		{
			return;
		}
		nextFireTime = Time.time + fireRate;
		armory--;
		if (armory <= 0)
		{
			StopShooting();
			Debug.Log("Out of ammo!");
		}
		if (Physics.Raycast(base.transform.position, fwd, out var hitInfo))
		{
			SpawnBulletServerRpc(base.transform.position, fwd, didHit: true, hitInfo.point, hitInfo.normal);
			ZombieWalk component = hitInfo.collider.GetComponent<ZombieWalk>();
			if (component != null)
			{
				component.TakeDamageServerRpc(20);
			}
			if (((1 << hitInfo.collider.gameObject.layer) & (int)playerMask) != 0)
			{
				CharacterMovement component2 = hitInfo.collider.GetComponent<CharacterMovement>();
				if (component2 != null && component2 != GetComponentInParent<CharacterMovement>())
				{
					component2.TakeDamageServerRpc(20);
				}
			}
		}
		else
		{
			SpawnBulletServerRpc(base.transform.position, fwd, didHit: false, Vector3.zero, Vector3.zero);
		}
		Debug.Log($"Ammo remaining: {armory}");
	}

	private void DrawAimingLine()
	{
		if (!(lineRenderer == null))
		{
			Vector3 position = base.transform.position;
			lineRenderer.SetPosition(0, position);
			if (Physics.Raycast(base.transform.position, fwd * 10f, out var _))
			{
				Vector3 position2 = base.transform.position + fwd * 10f;
				lineRenderer.SetPosition(0, position);
				lineRenderer.SetPosition(1, position2);
			}
		}
	}

	[ServerRpc]
	private void SpawnBulletServerRpc(Vector3 origin, Vector3 direction, bool didHit, Vector3 hitPoint, Vector3 hitNormal)
	{
		SpawnBulletClientRpc(origin, direction, didHit, hitPoint, hitNormal);
		PlayShootSoundClientRpc(origin);
		MinimapRegistrar componentInParent = GetComponentInParent<MinimapRegistrar>();
		if (componentInParent != null)
		{
			componentInParent.RevealOnMinimapClientRpc();
		}
		else
		{
			Debug.LogWarning("MinimapRegistrar not found on player!");
		}
	}

	[ClientRpc]
	private void SpawnBulletClientRpc(Vector3 origin, Vector3 direction, bool didHit, Vector3 hitPoint, Vector3 hitNormal)
	{
		SpawnBulletLocal(origin, direction);
		if (didHit)
		{
			SpawnHitEffectLocal(hitPoint, hitNormal);
		}
	}

	[ClientRpc]
	private void PlayShootSoundClientRpc(Vector3 position)
	{
		if (shootSound != null)
		{
			AudioSource.PlayClipAtPoint(shootSound, position, shootVolume);
		}
	}

	private void SpawnBulletLocal(Vector3 origin, Vector3 direction)
	{
		LineRenderer lineRenderer = new GameObject("BulletTracer").AddComponent<LineRenderer>();
		lineRenderer.positionCount = 2;
		lineRenderer.material = new Material(Shader.Find("Particles/Standard Unlit"));
		lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
		lineRenderer.receiveShadows = false;
		AnimationCurve animationCurve = new AnimationCurve();
		animationCurve.AddKey(0f, tailWidth);
		animationCurve.AddKey(1f, headWidth);
		lineRenderer.widthCurve = animationCurve;
		Gradient gradient = new Gradient();
		gradient.colorKeys = new GradientColorKey[3]
		{
			new GradientColorKey(new Color(1f, 0.9f, 0.3f), 0f),
			new GradientColorKey(new Color(1f, 0.6f, 0f), 0.5f),
			new GradientColorKey(new Color(1f, 0.85f, 0.1f), 1f)
		};
		gradient.alphaKeys = new GradientAlphaKey[3]
		{
			new GradientAlphaKey(0f, 0f),
			new GradientAlphaKey(0.5f, 0.4f),
			new GradientAlphaKey(1f, 1f)
		};
		lineRenderer.colorGradient = gradient;
		Bullet item = new Bullet
		{
			origin = origin,
			direction = direction.normalized,
			distanceTravelled = 0f,
			line = lineRenderer,
			lastHeadPos = origin
		};
		activeBullets.Add(item);
	}

	private void SpawnHitEffectLocal(Vector3 hitPoint, Vector3 hitNormal)
	{
		GameObject obj = Object.Instantiate(HitEffect, hitPoint + hitNormal * 0.05f, Quaternion.LookRotation(hitNormal));
		ParticleSystem component = obj.GetComponent<ParticleSystem>();
		component.Play();
		Object.Destroy(obj, component.main.duration + component.main.startLifetime.constantMax);
	}

	private void UpdateBullets()
	{
		for (int num = activeBullets.Count - 1; num >= 0; num--)
		{
			Bullet bullet = activeBullets[num];
			bullet.distanceTravelled += bulletSpeed * Time.deltaTime;
			float distanceTravelled = bullet.distanceTravelled;
			float num2 = Mathf.Max(0f, distanceTravelled - bulletLength);
			Vector3 vector = bullet.origin + bullet.direction * distanceTravelled;
			Vector3 position = bullet.origin + bullet.direction * num2;
			Vector3 vector2 = vector - bullet.lastHeadPos;
			if (Physics.Raycast(bullet.lastHeadPos, vector2.normalized, out var hitInfo, vector2.magnitude))
			{
				Vector3 position2 = hitInfo.point - bullet.direction * Mathf.Min(bulletLength, Vector3.Distance(bullet.origin, hitInfo.point));
				bullet.line.SetPosition(0, position2);
				bullet.line.SetPosition(1, hitInfo.point);
				Object.Destroy(bullet.line.gameObject);
				activeBullets.RemoveAt(num);
			}
			else
			{
				bullet.lastHeadPos = vector;
				bullet.line.SetPosition(0, position);
				bullet.line.SetPosition(1, vector);
				if (num2 >= bulletMaxRange)
				{
					Object.Destroy(bullet.line.gameObject);
					activeBullets.RemoveAt(num);
				}
				else
				{
					float alpha = 1f - Mathf.Clamp01((distanceTravelled - bulletMaxRange * 0.7f) / (bulletMaxRange * 0.3f));
					SetTracerAlpha(bullet.line, alpha);
				}
			}
		}
	}

	private void SetTracerAlpha(LineRenderer lr, float alpha)
	{
		Gradient colorGradient = lr.colorGradient;
		GradientAlphaKey[] alphaKeys = colorGradient.alphaKeys;
		for (int i = 0; i < alphaKeys.Length; i++)
		{
			alphaKeys[i] = new GradientAlphaKey(alphaKeys[i].alpha * alpha, alphaKeys[i].time);
		}
		Gradient gradient = new Gradient();
		gradient.colorKeys = colorGradient.colorKeys;
		gradient.alphaKeys = alphaKeys;
		lr.colorGradient = gradient;
	}

	private void FlickerLight()
	{
		ShootLight.enabled = !ShootLight.enabled;
	}

	private void StopShooting()
	{
		system.Stop();
		ShootLight.enabled = false;
		CancelInvoke("FlickerLight");
	}
}
