// ??t trong Assets/_Project/Scripts/VFX/
using UnityEngine;

public class ExplosionVFX : MonoBehaviour
{
	public Light flashLight;
	public Transform scorch;
	public LayerMask groundMask;          // ?? tr?ng s? t? l?y layer "Ground"
	public float lightDuration = 0.35f;
	public float lifeTime = 6f;
	public float shakeStrength = 0.35f;
	public float shakeDuration = 0.25f;

	float startIntensity;
	float time;

	void Start()
	{
		if (groundMask == 0) groundMask = LayerMask.GetMask("Ground");
		if (flashLight) startIntensity = flashLight.intensity;

		// Ch? ?? v?t cháy khi n? sát m?t ??t
		if (scorch)
		{
			if (Physics.Raycast(transform.position + Vector3.up, Vector3.down, out var hit, 3f,
					groundMask, QueryTriggerInteraction.Ignore))
				scorch.position = hit.point + Vector3.up * 0.05f;
			else
				scorch.gameObject.SetActive(false);
		}

		if (CameraShake.Instance != null && Camera.main != null)
		{
			// N? càng xa camera thì rung càng nh?
			float distance = Vector3.Distance(transform.position, Camera.main.transform.position);
			float power = shakeStrength * Mathf.Clamp01(1f - (distance - 15f) / 40f);
			if (power > 0f) CameraShake.Instance.Shake(shakeDuration, power);
		}
		Destroy(gameObject, lifeTime);
	}

	void Update()
	{
		if (!flashLight) return;
		time += Time.deltaTime;
		float k = 1 - Mathf.Clamp01(time / lightDuration);
		flashLight.intensity = startIntensity * k * k;
		flashLight.enabled = k > 0;
	}
}